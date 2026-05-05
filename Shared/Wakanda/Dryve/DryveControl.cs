using System;
using System.Collections.Generic;
using System.Threading;
using Dryve.Lowlevel;
using TruOS.Shared;
using UnityEngine;

namespace Dryve
{
    public partial class DryveControl : Driver, ILinearAxisDriver, IDIODriver
    {
        [Configurable]
        public LinearAxisDevice axisDevice;

        public enum SettingAction { LoadFromDryve, OverwriteOnDryve }
        [Configurable]
        public DryveSettings settings = new();

        [Header("Status")]
        public StatusWord status;
        public State state;
        public Mode mode;
        public HomingState homingState;
        public bool referenced;
        public AbsolutPositioningState absolutePositioningState;
        public ErrorRegister errorRegister;
        public ErrorCode errorCode;
        public List<ErrorCode> errorCodeHistory = new();

        [SerializeField]
        private bool quickStop;
        [SerializeField]
        private bool faultReset;

        private bool initialized;

        [Header("Movement")]
        public float currentPosition;
        public float currentVelocity;

        protected DryveConnection dryveLowLevel;
        Thread workerThread;

        [Header("Details")]
        public bool updateDetails = true;
        public string controllerTemperature;
        public string motorCurrent;

        private readonly System.Diagnostics.Stopwatch detailsUpdateStopwatch = new();

        public bool QuickStopActive { get { return quickStop; } }
        public bool HasFault { get { return state == State.Fault || state == State.FaultReactionActive; } }

        [SerializeField]
        private ThreadSaveRequestQueue requestQueue = new();//Using list because Queue<> is not visible in inspector


        object jogCmdLock = new();

        JogCommand? jogCmd;

        ManualMoveRequestHandle manualMoveHandle;
        JogCommand ILinearAxisDriver.velocityJog { set { if (value.velocity != 0) { if (manualMoveHandle == null || manualMoveHandle.isDone) { manualMoveHandle = ManualMove(value.velocity); } } else { manualMoveHandle.Abort(); manualMoveHandle = null; } } }// lock (jogCmdLock) { jogCmd = value; }  } }// ;
        JogCommand ILinearAxisDriver.positionJog { set { lock (jogCmdLock) { jogCmd = value; } } }

        bool[] IDIODriver.inputs { get { return _inputs; } }

        public bool[] _outputs = new bool[5];
        public bool[] _inputs = new bool[10];
        bool[] IDIODriver.outputs { get { return _outputs; } }

        bool jogging;

        private readonly TimeSpan faultResetWaitingTime = TimeSpan.FromSeconds(1);

        protected override void Update()
        {

            if (ownership == Ownership.Local)
            {
                if (settings.autoConnect && (workerThread == null || !workerThread.IsAlive))
                {
                    Run();
                }
            }
        }

        protected override void OnApplicationQuit()
        {
            workerThread?.Abort();
            Thread stopThread = new(OnStop);
            stopThread.Start();
        }

        void ILinearAxisDriver.GotoPosition(float targetPosition)
        {
            var handle = GoToPosition(targetPosition);
            while (!handle.isDone)
            {
                Thread.Sleep(1);
            }

            //try {
            //    ExecuteStateCommand(StateCommand.Halt);
            //
            //    //startingPosition = dryveLowLevel.Get(Commands.positionActualValue);
            //
            //    ChangeMode(Mode.ProfilePosition);
            //
            //    dryveLowLevel.Set(Commands.profileVelocity, settings.positioningVelocity);
            //    dryveLowLevel.Set(Commands.profileAcceleration, settings.positioningAccelleration);
            //    dryveLowLevel.Set(Commands.profileDeceleration, settings.positioningDeceleration);
            //
            //    dryveLowLevel.Set(Commands.targetPosition, targetPosition);
            //
            //
            //    dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
            //    dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.Start);
            //    UpdateStatus();
            //    if (absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached) || !absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint)) {
            //        Debug.Log("Here has problem, absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached): "
            //            + absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached)
            //            + "absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint): " + absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint));
            //    }
            //    dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
            //
            //
            //
            //    while (!absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached)) {
            //        Thread.Sleep(1);
            //    }
            //} finally {
            //    ExecuteStateCommand(StateCommand.Halt);
            //}
        }

        void ILinearAxisDriver.GotoPositionRelative(float targetPosition) {
            var handle = GoToRelative(targetPosition);
            while (!handle.isDone) {
                Thread.Sleep(1);
            }
        }
        void ILinearAxisDriver.Homing() {

            Homing(true);
        }

        public void QuickStop()
        {
            quickStop = true;
        }

        public void ResetQuickStop()
        {
            quickStop = false;
        }

        public void ResetFault()
        {
            faultReset = true;
        }

        public void Run(string ip = null, int port = -1)
        {
            operationState = OperationState.Initializing;
            if (ip != null) { settings.ip = ip; }
            if (port != -1) { settings.port = port; }

            if (workerThread == null || !workerThread.IsAlive)
            {
                requestQueue.Clear();
                initialized = false;
                faultReset = false;
                quickStop = false;

                if (settings.siUnitExponent == SIUnit_Exponent.unset)
                {
                    settings.siUnitExponent = SIUnit_Exponent.m0_000_01;
                    Debug.LogError($"Linear SIUnitFallback {settings.siUnitExponent}");
                }

                //Fallback
                dryveLowLevel?.Shutdown();
                dryveLowLevel = new DryveConnection(settings.ip, settings.port, settings.siUnitExponent);
                workerThread = new Thread(WorkerThread);
                workerThread.Start();
            }
            else
            {
                Debug.LogError("Dryve already Running!");
            }
        }
        public override void StopExecution()
        {
            base.StopExecution();
            //dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.QuickStop, 5);
            AbortAllRequests();
        }
        private void OnStop()
        {
            dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.QuickStop, 5);
            dryveLowLevel.Shutdown();
        }

        public RequestHandle GoToPosition(float targetPosition, float velocity = float.NaN, float acceleration = float.NaN, float deceleration = float.NaN)
        {
            GoToPositionRequest request = new(this, targetPosition,
                                                  Mathf.Clamp(!float.IsNaN(velocity) ? velocity : settings.positioningVelocity, 0, settings.positioningMaxVelocity),
                                                  !float.IsNaN(acceleration) ? acceleration : settings.positioningAccelleration,
                                                  !float.IsNaN(deceleration) ? deceleration : settings.positioningDeceleration);
            requestQueue.Enqueue(request);
            return request.handle;
        }

        public RequestHandle GoToRelative(float targetPosition, float velocity = float.NaN, float acceleration = float.NaN, float deceleration = float.NaN)
        {
            GoToRelativeRequest request = new(this, targetPosition,
                                                  Mathf.Clamp(!float.IsNaN(velocity) ? velocity : settings.positioningVelocity, 0, settings.positioningMaxVelocity),
                                                  !float.IsNaN(acceleration) ? acceleration : settings.positioningAccelleration,
                                                  !float.IsNaN(deceleration) ? deceleration : settings.positioningDeceleration);
            requestQueue.Enqueue(request);
            return request.handle;
        }

        public ManualMoveRequestHandle ManualMove(float velocity = float.NaN, float acceleration = float.NaN, float deceleration = float.NaN)
        {
            ManualMoveRequest request = new(this,
                                                  !float.IsNaN(velocity) ? velocity : settings.positioningVelocity,
                                                  !float.IsNaN(acceleration) ? acceleration : settings.positioningAccelleration,
                                                  !float.IsNaN(deceleration) ? deceleration : settings.positioningDeceleration);
            requestQueue.EnqueueFront(request);
            return request.handle as ManualMoveRequestHandle;
        }

        private void UpdateDetails()
        {
            if (updateDetails)
            {
                if (!detailsUpdateStopwatch.IsRunning)
                {
                    detailsUpdateStopwatch.Start();
                }

                if (detailsUpdateStopwatch.ElapsedMilliseconds > 1000)
                {
                    detailsUpdateStopwatch.Restart();
                    controllerTemperature = dryveLowLevel.Get(Commands.controllerTemperature).ToString("0.0") + "°C";
                    motorCurrent = (dryveLowLevel.Get(Commands.MotorCurrentActualValue) / 100.0f) + "%";
                }
            }
        }

        private void UpdateStatus()
        {
            status = dryveLowLevel.Get(Commands.StatusWord);
            state = status.ToState();
            mode = dryveLowLevel.Get(Commands.ModesOfOperationDisplay);
            referenced = dryveLowLevel.Get(Commands.isReferenced);

            if (dryveLowLevel.precisionSet)
            {
                currentPosition = dryveLowLevel.Get(Commands.positionActualValue);
                currentVelocity = dryveLowLevel.Get(Commands.velocityActualValue);
                axisDevice.position = currentPosition;
            }
            if (mode == Mode.Homing)
            {
                homingState = status.ToHomingState();
            }
            else if (mode == Mode.ProfilePosition)
            {
                absolutePositioningState = status.ToAbsolutPositioningState();
            }
        }

        private void ExecuteStateCommand(StateCommand stateCommand)
        {
            dryveLowLevel.Set(Commands.ControlWord, (ControllWord)stateCommand);
        }

        private void ChangeMode(Mode newMode)
        {
            Debug.Log("Change Mode " + newMode);
            dryveLowLevel.Set(Commands.ModesOfOperation, newMode);
            do
            {
                mode = dryveLowLevel.Get(Commands.ModesOfOperation);
                Thread.Sleep(1);
            } while (mode != newMode);
        }

        public void AbortAllRequests()
        {
            requestQueue.AbortAll();
        }

        private void Initialize()
        {
            Debug.Log("Initializing Dryve...");
            ChangeMode(Mode.None);
            ExecuteStateCommand(StateCommand.Halt);
            switch (settings.generalSettingAction)
            {
                case SettingAction.OverwriteOnDryve:
                    dryveLowLevel.ApplySIUnitPrecision();

                    dryveLowLevel.Set(Commands.FeedConstantFeed, settings.feedConstantFeed);
                    dryveLowLevel.Set(Commands.FeedConstantShaftRevolutions, settings.feedConstantShaftRevolutions);
                    dryveLowLevel.Set(Commands.GearRatioDrivingShaftRevolutions, (uint)settings.gearRatio.y);
                    dryveLowLevel.Set(Commands.GearRatioMotorShaftRevolutions, (uint)settings.gearRatio.x);

                    dryveLowLevel.Set(Commands.PositionRangeLimitMin, settings.minMaxPosition.x);
                    dryveLowLevel.Set(Commands.PositionRangeLimitMax, settings.minMaxPosition.y);
                    dryveLowLevel.Set(Commands.profileMaxVelocity, settings.positioningMaxVelocity);

                    dryveLowLevel.Set(Commands.MaxAcceleration, settings.maxAcceleration);

                    break;
                case SettingAction.LoadFromDryve:
                    settings.siUnitExponent = dryveLowLevel.GetSIUnitPrecision();
                    settings.feedConstantFeed = dryveLowLevel.Get(Commands.FeedConstantFeed);
                    settings.feedConstantShaftRevolutions = dryveLowLevel.Get(Commands.FeedConstantShaftRevolutions);
                    settings.gearRatio.y = (int)dryveLowLevel.Get(Commands.GearRatioDrivingShaftRevolutions);
                    settings.gearRatio.x = (int)dryveLowLevel.Get(Commands.GearRatioMotorShaftRevolutions);
                    //settings.homingMethod = dryveLowLevel.Get(Commands.HomingMethod);

                    settings.minMaxPosition.x = dryveLowLevel.Get(Commands.PositionRangeLimitMin);
                    settings.minMaxPosition.y = dryveLowLevel.Get(Commands.PositionRangeLimitMax);
                    settings.positioningMaxVelocity = dryveLowLevel.Get(Commands.profileMaxVelocity);

                    settings.maxAcceleration = dryveLowLevel.Get(Commands.MaxAcceleration);
                    break;
            }

            int errorHistorySize = dryveLowLevel.Get(Commands.PreDefinedErrorField_ErrorCount);
            errorCodeHistory.Clear();
            for (int i = 0; i < errorHistorySize && i < Commands.PreDefinedErrorField.Length; i++)
            {
                errorCodeHistory.Add(dryveLowLevel.Get(Commands.PreDefinedErrorField[i]));
            }

            //Homing(settings.forceHoming);

            Debug.Log("Initializing Dryve Done.");
            initialized = true;
            operationState = OperationState.Ready;
        }

        public void Homing(bool forceHoming = false)
        {
            referenced = dryveLowLevel.Get(Commands.isReferenced);

            if (!dryveLowLevel.Get(Commands.isReferenced) || forceHoming)
            {
                Debug.Log("Start Homing.");
                ChangeMode(Mode.Homing);
                ExecuteStateCommand(StateCommand.Halt);

                dryveLowLevel.Set(Commands.SwitchSearchVel, settings.homingVelocity);
                dryveLowLevel.Set(Commands.ZeroSearchVel, settings.homingVelocity);
                dryveLowLevel.Set(Commands.HomingAcceleration, settings.homingAcceleration);
                dryveLowLevel.Set(Commands.profileDeceleration, settings.homingAcceleration);
                dryveLowLevel.Set(Commands.HomingMethod, settings.homingMethod);
                dryveLowLevel.Set(Commands.HomingOffset, settings.homingOffset);

                dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
                dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.Start);
                dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);

                homingState = HomingState.NotStarted_or_Interupted;
                while (homingState != HomingState.Success)
                {
                    UpdateStatus();
                    if (homingState == HomingState.Success)
                    {
                        Debug.Log("Homing executed successfully.");
                        return;
                    }

                    if (quickStop || state != State.OperationEnabled ||
                        homingState == HomingState.Error_VelocityGreaterThanZero ||
                        homingState == HomingState.Error_VelocityZero)
                    {
                        Debug.LogError("Homing Failed Retring in 1 second." + state + " " + homingState);
                        Thread.Sleep(1000);
                        throw new Exception("Homing Failed successfully!");
                    }

                    Thread.Sleep(10);
                }

                ChangeMode(Mode.None);
            }
            else
            {
                homingState = HomingState.Success;
                Debug.Log("Homing already executed successfully.");
            }
        }

        private void WorkerThread()
        {
            Debug.Log("Asdf 1");
            Debug.Log("Debug digitalOutputsBitmask " + dryveLowLevel.Get(Commands.digitalOutputsBitmask));
            dryveLowLevel.Set(Commands.digitalOutputsBitmask, ConvertOutputsToBitmask(new bool[] { true, true, true, true, true }));
            Debug.Log("Asdf 2");

            try
            {
                ExecuteStateCommand(StateCommand.Halt);
                ChangeMode(Mode.None);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            bool waitingForFaultReset = false;
            DateTime waitingForFaultResetSince = DateTime.Now;

            while (true)
            {
                try
                {
                    //TODO 6.5.19 Overview of available Objects
                    UpdateStatus();
                    UpdateDetails();

                    if (quickStop && !(state == State.QuickStopActive || state == State.SwitchOnDisabled || state == State.NotReadyToSwitchOn))
                    {
                        ExecuteStateCommand(StateCommand.QuickStop);
                        continue;
                    }

                    //Make sure no errors are shown if no fault
                    if (state != State.Fault)
                    {
                        faultReset = false;
                        errorRegister = ErrorRegister.None;
                        errorCode = ErrorCode.NoError;
                    }

                    //Reset current executing request
                    if (state != State.OperationEnabled)
                    {
                        if (requestQueue.TryPeek(out Request currentRequest))
                        {
                            currentRequest.started = false;
                        }
                    }

                    switch (state)
                    {
                        case State.NotReadyToSwitchOn:
                            //Also if no connection
                            //Automatic To => SwitchOnDisabled
                            Debug.Log("Waiting for the Dryve to Start Successfully");
                            Thread.Sleep(10);
                            break;
                        case State.SwitchOnDisabled:
                            if (!quickStop)
                            {
                                ExecuteStateCommand(StateCommand.Shutdown); // => ReadyToSwitchOn
                            }
                            break;
                        case State.ReadyToSwitchOn:
                            ExecuteStateCommand(StateCommand.SwitchOn);  // => SwitchedOn
                            break;
                        case State.SwitchedOn:
                            ExecuteStateCommand(StateCommand.EnableOperation);  // => OperationEnabled
                            break;
                        case State.OperationEnabled:
                            if (!initialized)
                            {
                                Initialize();
                                jogCmd = null;
                            }
                            JogCommand jogasdf = new();
                            bool jog = false;
                            lock (jogCmdLock)
                            {
                                if (jogCmd != null)
                                {
                                    jog = true;
                                    jogasdf = jogCmd.Value;
                                    jogCmd = null;
                                }
                            }
                            if (jog)
                            {
                                Debug.Log("Jog" + jogasdf.velocity + " " + Mathf.Min(Mathf.Abs(jogasdf.velocity * settings.positioningVelocity), settings.positioningMaxVelocity));
                                ChangeMode(Mode.ProfilePosition);
                                if (jogasdf.velocity == 0)
                                {
                                    ExecuteStateCommand(StateCommand.Halt);
                                    ChangeMode(Mode.None);
                                    jogging = false;
                                }
                                else
                                {
                                    if (!jogging)
                                    {
                                        dryveLowLevel.Set(Commands.profileVelocity, settings.positioningVelocity);
                                        dryveLowLevel.Set(Commands.profileAcceleration, settings.positioningAccelleration);
                                        dryveLowLevel.Set(Commands.profileDeceleration, settings.positioningDeceleration);

                                        dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
                                        dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.Start);

                                        dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
                                    }
                                    float velocity = Mathf.Min(Mathf.Abs(jogasdf.velocity * settings.positioningVelocity), settings.positioningMaxVelocity);

                                    dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.InstantNewParameterAdoption);
                                    dryveLowLevel.Set(Commands.profileVelocity, velocity);
                                    dryveLowLevel.Set(Commands.targetPosition, jogasdf.velocity < 0 ? settings.minMaxPosition.x : settings.minMaxPosition.y);
                                    dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.StartInstantNewParameterAdoption);
                                    dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
                                    jogging = true;
                                }
                            }

                            //Work through requestQueue
                            if (requestQueue.TryPeek(out Request currentRequest))
                            {
                                try
                                {
                                    currentRequest.Execute(this);
                                }
                                catch (Exception e)
                                {
                                    Debug.LogError($"Request Failed because of '{e.Message}'");
                                    Debug.Log("Retry request...");
                                    currentRequest.started = false;
                                    throw;
                                }
                                if (currentRequest.handle.isDone)
                                {
                                    requestQueue.Dequeue();
                                }
                            }
                            else
                            {
                                Thread.Sleep(10);
                            }
                            break;
                        case State.QuickStopActive:
                            if (!quickStop)
                            {
                                ExecuteStateCommand(StateCommand.FaultReset);  // => OperationEnabled
                                ExecuteStateCommand(StateCommand.EnableOperation);  // => OperationEnabled
                            }
                            break;
                        case State.FaultReactionActive:
                            //Automatic To => Fault
                            break;
                        case State.Fault:
                            if (faultReset)
                            {
                                faultReset = false;
                                waitingForFaultReset = false;
                                ExecuteStateCommand(StateCommand.QuickStop);
                                ExecuteStateCommand(StateCommand.FaultReset);  // => OperationEnabled
                                break;
                            }
                            else
                            {
                                // BS: It can happen that we have a fault, but faultReset is never set to true.
                                // This 'if' is a workaround for that.
                                if (waitingForFaultReset)
                                {
                                    if (DateTime.Now - waitingForFaultResetSince > faultResetWaitingTime)
                                    {
                                        Debug.Log($"Fault was not reset after {faultResetWaitingTime.TotalSeconds}s. Trying again.");
                                        faultReset = true;
                                        waitingForFaultReset = false;
                                    }
                                }
                                else
                                {
                                    waitingForFaultReset = true;
                                    waitingForFaultResetSince = DateTime.Now;

                                    Debug.Log("Waiting for the Fault to be Reset");
                                    Thread.Sleep(1);
                                }
                            }

                            //Update error information

                            //errorRegister = dryveLowLevel.Get(Commands.ErrorRegister);  
                            // BS: This throws a SDOCommunicationException with Object_does_not_exist_in_the_object_dictionary. The requested object
                            // is 0x1001.0 which actually does exist. Confusing. Did not look into it further.

                            int errorHistorySize = dryveLowLevel.Get(Commands.PreDefinedErrorField_ErrorCount);
                            if (errorHistorySize > 0)
                            {
                                errorCode = dryveLowLevel.Get(Commands.PreDefinedErrorField[0]);

                                errorCodeHistory.Clear();
                                errorCodeHistory.Add(errorCode);
                                for (int i = 1; i < errorHistorySize && i < Commands.PreDefinedErrorField.Length; i++)
                                {
                                    errorCodeHistory.Add(dryveLowLevel.Get(Commands.PreDefinedErrorField[i]));
                                }
                            }

                            // FIXME: Something around here does not work. There is a fault, but the errorCode variable is
                            // always 0 (No Error). This means that faultReset is never set to true, and the fault is
                            // never reset.
                            // Might be connected to the failing dryveLowLevel.Get(Commands.ErrorRegister) call above.

                            //AutoResetFault
                            if (settings.autoFaultResetErrors.Contains(errorCode))
                            {
                                Debug.Log($"Autoreset Fault: '{errorCode}'");
                                faultReset = true;
                            }

                            break;
                        default:
                            Debug.LogError("Could not properly get the state");
                            Thread.Sleep(10);
                            break;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    Thread.Sleep(100);
                }
            }
        }

        void IDIODriver.SetOutput(int index, bool value)
        {
            _outputs[index] = value;
            Debug.Log("SetOutputs " + ConvertOutputsToBitmask(_outputs));
            dryveLowLevel.Set(Commands.digitalOutputs, ConvertOutputsToBitmask(_outputs));
        }

        public static uint ConvertOutputsToBitmask(bool[] outputs)
        {
            if (outputs == null || outputs.Length != 5)
                throw new ArgumentException("Input must be a bool array of length 5.");

            uint result = 0;
            for (int i = 0; i < 5; i++)
            {
                if (outputs[i])
                {
                    result |= (1u << (16 + i));
                }
            }

            return result;
        }
    }
}