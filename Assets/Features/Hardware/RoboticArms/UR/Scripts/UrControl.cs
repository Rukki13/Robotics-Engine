using Renci.SshNet;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using TruOS.Features.Hardware.UniversalRobots.TruExtensions;
using TruOS.Features.Utilities.Logging;
using UnityEngine;
using TruOS.Features.Hardware.Executables;

namespace TruOS.Features.Hardware.UniversalRobots
{
    public class UrControl
    {
        public readonly IPAddress ip;

        public enum ToolVoltage { V0, V12, V24 }

        private readonly RtdeClient rtdeClient;
        private readonly DashboardClient dashboardClient;
        public DashboardClient DashboardClient => dashboardClient;
        private readonly UrVariableConnection urVariableConnection;

        private Task connectionTask = null;
        private CancellationTokenSource connectionCancel = null;
        private CancellationTokenSource programListCancel = null;
        private CancellationTokenSource urMessageCancel = null;

        private Task protectiveTask = null;
        private CancellationTokenSource protectiveCancel = null;
        private CancellationTokenSource startTaskCancel = null;
        private readonly TimeSpan protectiveWait = TimeSpan.FromMilliseconds(100);

        private CancellationTokenSource poseCancel = null;

        private readonly IPEndPoint urScriptEndpoint;
        private readonly int urScriptPort = 30001;
        private Socket connection = null;

        public readonly double tcpVelocityLimit = 1;
        public readonly double zeroThreshold = 0.01;
        private readonly TimeSpan zeroWait = TimeSpan.FromMilliseconds(10);

        private readonly TimeSpan programListUpdateWait = TimeSpan.FromSeconds(30);

        private readonly bool rtde;
        private readonly bool dashboard;
        private readonly bool variables;
        private readonly bool protective;

        public bool PopUpisOn { get; private set; } = false;
        public string PopUpMessage { get; private set; } = "";

        private const string UR_PROGRAMS_FOLDER_NAME = "URPrograms";
        private readonly string urProgramsPath;

        public List<RobotProgram> URPrograms { get; private set; } = new();

        private static readonly object sshConnectionLock = new();
        private bool requestToPauseProgram = false;
        private bool stop = false;

        private bool requestToClosePopUp = false;
        private bool ContinueAfterClosePopUp = false;

        private bool ProgramIsRunning { get { return RobotStatusBits.isProgramRunning; } }
        private readonly UrVars? urVariables = null;

        private bool stopped = false;

        private const string LOADED_PROGRAM_PREFIX = "Loaded program: /programs/";

        public UrControl(IPAddress urIp, bool rtde, bool dashboard, bool variables, bool protective,
            RtdeClient.RtdeInputVariable[] rtdeInputVariables = null,
            RtdeClient.RtdeRequestableData[] outputRegisters = null)
        {
            this.rtde = rtde;
            this.dashboard = dashboard;
            this.variables = variables;
            this.protective = protective;
            ip = urIp;

            urProgramsPath = Path.Combine(Application.persistentDataPath, UR_PROGRAMS_FOLDER_NAME, ip.ToString().Replace('.', '_'));

            if (rtde)
            {
                RtdeClient.RtdeRequestableData[] standardOutputs = new[]
                {
                    RtdeClient.RtdeRequestableData.actual_TCP_pose,
                    RtdeClient.RtdeRequestableData.actual_q,
                    RtdeClient.RtdeRequestableData.actual_TCP_speed,
                    RtdeClient.RtdeRequestableData.actual_qd,
                    RtdeClient.RtdeRequestableData.actual_TCP_force,
                    RtdeClient.RtdeRequestableData.robot_mode,
                    RtdeClient.RtdeRequestableData.safety_mode,
                    RtdeClient.RtdeRequestableData.safety_status,
                    RtdeClient.RtdeRequestableData.runtime_state,
                    RtdeClient.RtdeRequestableData.robot_status_bits,
                    RtdeClient.RtdeRequestableData.safety_status_bits,
                    RtdeClient.RtdeRequestableData.tcp_force_scalar,
                    RtdeClient.RtdeRequestableData.elbow_position,
                    RtdeClient.RtdeRequestableData.elbow_velocity,
                    RtdeClient.RtdeRequestableData.actual_digital_output_bits,
                    RtdeClient.RtdeRequestableData.actual_digital_input_bits,
                };

                RtdeClient.RtdeRequestableData[] allOutputs = outputRegisters != null
                    ? standardOutputs.Concat(outputRegisters).ToArray()
                    : standardOutputs;

                rtdeClient = new RtdeClient(ip, allOutputs, rtdeInputVariables);
            }

            if (dashboard)
            {
                dashboardClient = new DashboardClient(ip);
            }

            if (variables)
            {
                urVariableConnection = UrVariableConnection.Get();
                urVariableConnection.AddRobotIp(ip);
                urVariables = new UrVars(urVariableConnection, ip);
            }

            urScriptEndpoint = new IPEndPoint(ip, urScriptPort);

            Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        }

        public void Start()
        {
            startTaskCancel = new CancellationTokenSource();
            CancellationToken token = startTaskCancel.Token;

            var startTask = Task.Run(() =>
            {
                if (rtde) { rtdeClient.StartClient(); }
                if (dashboard) { dashboardClient.StartClient(); }
                if (variables) { urVariableConnection.OpenConnection(); }

                MakeConnection().Wait();

                PopupMessageCheck();
                if (dashboard)
                {
                    Debug.Log($"Polyscope Version (dashboard, {ip}): {dashboardClient.SendMessage("PolyscopeVersion")}");
                }

                StartProtectiveTask();
                FetchProgramList();
            }, token);
        }

        public void Stop()
        {
            StopURProgram();
            StopUr();
            stopped = true;

            try
            {
                poseCancel?.Cancel();
                poseCancel?.Dispose();
                poseCancel = null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                programListCancel?.Cancel();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                StopConnecting();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                urVariableConnection?.CloseConnection();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                rtdeClient?.StopClient();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                dashboardClient?.StopClient();
                if (dashboardClient is IDisposable disposable)
                    disposable.Dispose();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                startTaskCancel?.Cancel();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }

            try
            {
                StopProtectiveTask();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Problem when stopping UrControl for {ip}: {ex}");
            }
        }

        public void Dispose()
        {
            Stop();
            dashboardClient?.Dispose();
            GC.SuppressFinalize(this);
        }

        public bool IsRtdeConnected()
        {
            return rtdeClient.connected;
        }

        public void WriteInputRegister(RtdeClient.RtdeInputVariable variable, int value)
        {
            rtdeClient?.SetInputInt(variable, value);
            rtdeClient?.SendInputPacket();
        }

        public void WriteInputDouble(RtdeClient.RtdeInputVariable variable, double value)
        {
            rtdeClient?.SetInputDouble(variable, value);
            rtdeClient?.SendInputPacket();
        }

        public void SendPositionWithCommand(double x, double y, double z, double rx, double ry, double rz, int command)
        {
            if (rtdeClient == null) return;
            rtdeClient.SetInputDouble(RtdeClient.RtdeInputVariable.input_double_register_0, x);
            rtdeClient.SetInputDouble(RtdeClient.RtdeInputVariable.input_double_register_1, y);
            rtdeClient.SetInputDouble(RtdeClient.RtdeInputVariable.input_double_register_2, z);
            rtdeClient.SetInputDouble(RtdeClient.RtdeInputVariable.input_double_register_3, rx);
            rtdeClient.SetInputDouble(RtdeClient.RtdeInputVariable.input_double_register_4, ry);
            rtdeClient.SetInputDouble(RtdeClient.RtdeInputVariable.input_double_register_5, rz);
            rtdeClient.SetInputInt(RtdeClient.RtdeInputVariable.input_int_register_0, command);
            rtdeClient.SendInputPacket();
            Debug.Log($"UrControl ({ip}): SendPositionWithCommand pos=({x:F4},{y:F4},{z:F4}) rot=({rx:F4},{ry:F4},{rz:F4}) cmd={command}");
        }

        public void SendPositionWithCommand(double x, double y, double z, double rz, int command)
            => SendPositionWithCommand(x, y, z, rz, 0, 0, command);

        public int AcknowledgementRegister
        {
            get
            {
                if (rtdeClient?.Int32Data == null) return -1;
                if (!rtdeClient.requestToTypeAndIndexMap.TryGetValue(
                        RtdeClient.RtdeRequestableData.output_int_register_0, out var loc))
                    return -1;
                return rtdeClient.Int32Data[loc.index];
            }
        }

        public int ReadOutputInt(RtdeClient.RtdeRequestableData register)
        {
            if (rtdeClient?.Int32Data == null) return int.MinValue;
            if (!rtdeClient.requestToTypeAndIndexMap.TryGetValue(register, out var loc))
                return int.MinValue;
            return rtdeClient.Int32Data[loc.index];
        }

        public void PrintData()
        {
            Debug.Log($"" +
            $"IP: {ip} -- " +
            $"TcpPose: {DoubleArraySegementToString(TcpPose)} -- " +
            $"JointState: {DoubleArraySegementToString(JointState)} -- " +
            $"TcpSpeed: {DoubleArraySegementToString(TcpSpeed)} -- " +
            $"JointSpeed: {DoubleArraySegementToString(JointSpeed)} -- " +
            $"JointForce: {DoubleArraySegementToString(JointForce)} -- " +
            $"ElbowPosition: {DoubleArraySegementToString(ElbowPosition)} -- " +
            $"ElbowVelocity: {DoubleArraySegementToString(ElbowVelocity)} -- " +
            $"RobotMode: {RobotMode} -- " +
            $"SafetyMode: {SafetyMode} -- " +
            $"SafetyStatus: {SafetyStatus} -- " +
            $"RuntimeState: {RuntimeState} -- " +
            $"RobotStatusBits: {RobotStatusBits} -- " +
            $"SafetyStatusBits: {SafetyStatusBits} -- " +
            $"TcpForceScalar: {TcpForceScalar}" +
            $"");
        }

        private string DoubleArraySegementToString(ArraySegment<double> arrSeg, string formatString = "F3")
        {
            string result = string.Empty;
            for (int i = 0; i < arrSeg.Count; i++)
            {
                result += $"{arrSeg.SegmentElement(i).ToString(formatString)} ";
            }

            return result.TrimEnd();
        }

        private void StartProtectiveTask()
        {
            if (stopped)
            {
                return;
            }

            if (!rtde)
            {
                Debug.LogError($"UR Control ({ip}): Cannot run protective task without rtde");
            }

            if (!protective) { return; }
            //StopProtectiveTask();

            protectiveCancel = new CancellationTokenSource();
            CancellationToken token = protectiveCancel.Token;

            protectiveTask = Task.Run(() =>
            {
                Debug.Log($"UR Control ({ip}): Starting protective task");
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        if (SafetyStatusBits.isProtectiveStopped || SafetyStatusBits.isSafeguardStopped)
                        {
                            Task.Delay(TimeSpan.FromSeconds(5.1)).Wait(token);
                            ResetProtectiveStop();
                        }

                        Task.Delay(protectiveWait).Wait(token);
                    }
                    catch (Exception ex)
                    {
                        if (ex.GetType() != typeof(OperationCanceledException))
                        {
                            Debug.LogError($"UR Control ({ip}): Protective task problem: {ex.Message} ({ex.GetType()})");
                        }
                    }
                }
                Debug.Log($"UR Control ({ip}): Stopped protective task");
            }, token);
        }

        private void StopProtectiveTask()
        {
            if (!protective) { return; }
            if (protectiveCancel != null)
            {
                protectiveCancel.Cancel();
            }

            if (protectiveTask != null)
            {
                bool success = protectiveTask.Wait(TimeSpan.FromMilliseconds(protectiveWait.TotalMilliseconds * 1.5));
                if (!success)
                {
                    Debug.LogError($"UR Control ({ip}): Protective task did not finish.");
                }
                protectiveTask = null;
            }

            if (protectiveCancel != null)
            {
                protectiveCancel.Dispose();
                protectiveCancel = null;
            }
        }

        // Move to goal with specific velocity and acceleration
        public void MoveTcpInJointCoord(double j1, double j2, double j3, double j4, double j5, double j6, double acceleration, double velocity)
        {
            if (velocity < tcpVelocityLimit)
            {
                if (SanityCheckJoints(j1, j2, j3, j4, j5, j6))
                {
                    // Note that if the 't' parameter of the movel command is not 0, the UR will ignore the 'a' and 'v' parameters, even if they are set.
                    SendCommandToUr($"movel([{j1:F4}, {j2:F4}, {j3:F4}, {j4:F4}, {j5:F4}, {j6:F4}], a={acceleration:F4}, v={velocity:F4}, t=0, r=0)", "UnityMoveL_AV");
                }
            }
            else
            {
                Debug.Log($"UR Control ({ip}): Velocity too high!");
            }
        }

        // Move to goal in a specified time
        public void MoveTcpInJointCoord(double j1, double j2, double j3, double j4, double j5, double j6, double time)
        {
            if (SanityCheckJoints(j1, j2, j3, j4, j5, j6))
            {
                // Note that if the 't' parameter of the movel command is not 0, the UR will ignore the 'a' and 'v' parameters, even if they are set.
                SendCommandToUr($"movel([{j1:F4}, {j2:F4}, {j3:F4}, {j4:F4}, {j5:F4}, {j6:F4}], t={time:F4}, r=0)", "UnityMoveL_T");
            }
        }

        // CAREFUL: Input in meters!
        // Move to goal with specific velocity and acceleration
        /// <summary>
        /// Move the robot's TCP to the specified position (in meters) and rotation (in radians) in the robot's TCP coordinate system, with specific acceleration and velocity.
        /// Note that the UR will ignore the acceleration and velocity parameters if the time parameter is not 0.
        /// </summary>
        public void MoveL_BaseSpace(double goalX, double goalY, double goalZ, double goalRx, double goalRy, double goalRz, double acceleration, double velocity)
        {
            if (velocity < tcpVelocityLimit)
            {
                if (SanityCheckTcp(goalX, goalY, goalZ, goalRx, goalRy, goalRz))
                {
                    // Note that if the 't' parameter of the movel command is not 0, the UR will ignore the 'a' and 'v' parameters, even if they are set.
                    SendCommandToUr($"movel(p[{goalX:F4}, {goalY:F4}, {goalZ:F4}, {goalRx:F4}, {goalRy:F4}, {goalRz:F4}], a={acceleration:F4}, v={velocity:F4}, t=0, r=0)", "UnityMoveL_AV");
                }
                else
                {
                    Debug.LogError($"UR Control ({ip}) Bad Goal p[{goalX:F4}, {goalY:F4}, {goalZ:F4}, {goalRx:F4}, {goalRy:F4}, {goalRz:F4}]");
                }
            }
            else
            {
                Debug.Log($"UR Control ({ip}): Velocity too high! Maximum: {tcpVelocityLimit * 1000}mm/s -- Got: {velocity * 1000}mm/s");
            }
        }

        // CAREFUL: Input in meters!
        // Move to goal in a specified time
        public void MoveTcpInTcpCoord(double goalX, double goalY, double goalZ, double goalRx, double goalRy, double goalRz, double time)
        {
            if (SanityCheckTcp(goalX, goalY, goalZ, goalRx, goalRy, goalRz))
            {
                // Note that if the 't' parameter of the movel command is not 0, the UR will ignore the 'a' and 'v' parameters, even if they are set.
                SendCommandToUr($"movel(p[{goalX:F4}, {goalY:F4}, {goalZ:F4}, {goalRx:F4}, {goalRy:F4}, {goalRz:F4}], t={time:F4}, r=0)", "UnityMoveL_T");
            }
        }

        public bool SanityCheckTcp(double goalX, double goalY, double goalZ, double goalRx, double goalRy, double goalRz)
        {
            if (
                goalX < -2.0 || goalX > 2.0 ||
                goalY < -2.0 || goalY > 2.0 ||
                goalZ < -2.0 || goalZ > 2.0 ||
                goalRx < -2 * Math.PI || goalRx > 2 * Math.PI ||
                goalRy < -2 * Math.PI || goalRy > 2 * Math.PI ||
                goalRz < -2 * Math.PI || goalRz > 2 * Math.PI
                )
            {
                Debug.LogError($"UR Control ({ip}): Bad TCP goal: {goalX:F2}m, {goalY:F2}m, {goalZ:F2}m, " +
                    $"{goalRx * (180 / Math.PI):F2}�, " +
                    $"{goalRy * (180 / Math.PI):F2}�, " +
                    $"{goalRz * (180 / Math.PI):F2}�" +
                    $"");
                return false;
            }
            return true;
        }

        public bool SanityCheckJoints(double j1, double j2, double j3, double j4, double j5, double j6)
        {
            Debug.Log($"Sanity checking joints: {j1}, {j2}, {j3}, {j4}, {j5}, {j6}");
            if (
                j1 < -2 * Math.PI || j1 > 2 * Math.PI ||
                j2 < -2 * Math.PI || j2 > 2 * Math.PI ||
                j3 < -2 * Math.PI || j3 > 2 * Math.PI ||
                j4 < -2 * Math.PI || j4 > 2 * Math.PI ||
                j5 < -2 * Math.PI || j5 > 2 * Math.PI ||
                j6 < -2 * Math.PI || j6 > 2 * Math.PI
                )
            {
                Debug.LogError($"UR Control ({ip}): Bad joint goal: " +
                    $"{j1 * (180 / Math.PI):F2}�, " +
                    $"{j2 * (180 / Math.PI):F2}�, " +
                    $"{j3 * (180 / Math.PI):F2}�, " +
                    $"{j4 * (180 / Math.PI):F2}�, " +
                    $"{j5 * (180 / Math.PI):F2}�, " +
                    $"{j6 * (180 / Math.PI):F2}�" +
                    $"");
                return false;
            }
            return true;
        }

        public void StopUr()
        {
            SendCommandToUr($"stopj(2)", "UnityStop");
        }

        public void SetConfigurableDigitalOut(int index, bool value)
        {
            if (!ProgramIsRunning)
            {
                if (index < 0 || index > 7)
                {
                    Debug.LogError($"UR Control ({ip}): Configurable digital out index must be between 0 and 7. (Got: {index})");
                    return;
                }

                SendCommandToUr($"set_configurable_digital_out({index}, {(value ? "True" : "False")})", "UnitySetConfDigitalOut");
            }
            else
            {
                Debug.Log($"UR Control ({ip}): Digital Outputs (standard, configurable or tool) cannot be changed while a program is running.");
            }
        }

        public void SetDigitalOut(int index, bool value)
        {
            if (!ProgramIsRunning)
            {
                if (index < 0 || index > 7)
                {
                    Debug.LogError($"UR Control ({ip}): Digital out index must be between 0 and 7. (Got: {index})");
                    return;
                }

                SendCommandToUr($"set_standard_digital_out({index}, {(value ? "True" : "False")})", "UnitySetDigitalOut");
            }
            else
            {
                Debug.Log($"UR Control ({ip}): Digital Outputs (standard, configurable or tool) cannot be changed while a program is running.");
            }
        }

        public void SetToolDigitalOut(int index, bool value)
        {
            if (!ProgramIsRunning)
            {
                if (index < 0 || index > 1)
                {
                    Debug.LogError($"UR Control ({ip}): Tool digital out index must be between 0 and 1. (Got: {index})");
                    return;
                }

                SendCommandToUr($"set_tool_digital_out({index}, {(value ? "True" : "False")})", "UnitySetDigitalOut");
            }
            else
            {
                Debug.Log($"UR Control ({ip}): Digital Outputs (standard, configurable or tool) cannot be changed while a program is running.");
            }
        }

        public void SetToolDigitalOut(int[] indexes, bool value)
        {
            if (!ProgramIsRunning)
            {
                List<string> commands = new();
                for (int i = 0; i < indexes.Length; i++)
                {
                    if (indexes[i] < 0 || indexes[i] > 1)
                    {
                        Debug.Log($"UR Control ({ip}): Tool digital out index must be between 0 and 1. (Got: {indexes[i]})");
                        return;
                    }
                    else
                    {
                        commands.Add($"set_tool_digital_out({indexes[i]}, {(value ? "True" : "False")})");
                    }
                }

                if (commands.Count > 0)
                {
                    SendCommandToUr(commands.ToArray(), "UnitySetDigitalOut");
                }
            }
            else
            {
                Debug.Log($"UR Control ({ip}): Digital Outputs (standard, configurable or tool) cannot be changed while a program is running.");
            }
        }

        public bool ResetProtectiveStop()
        {
            string answer = dashboardClient.SendMessage("unlock protective stop");

            // Constants from old DashboardClient (now inline)
            const string expectedGood = "Protective stop releasing";
            const string expectedBad = "Cannot unlock protective stop until 5s after occurrence. Always inspect cause of protective stop before unlocking";

            if (answer.Contains(expectedGood))
            {
                Debug.Log($"UR Control ({ip}): Dashboard answer to unlock protective stop: \"{answer}\"");
                return true;
            }
            else if (answer.Contains(expectedBad))
            {
                Debug.LogWarning($"UR Control ({ip}): Dashboard answer to unlock protective stop: \"{answer}\"");
                return false;
            }
            else
            {
                Debug.LogError($"UR Control ({ip}): Unexpected answer to Unlock Protective Stop command: \"{answer}\"");
                return false;
            }
        }

        public string GetLoadedProgram()
        {
            string answer = dashboardClient.SendMessage("get loaded program");

            if (answer == "No program loaded")
            {
                return string.Empty;
            }
            else
            {
                if (answer.StartsWith(LOADED_PROGRAM_PREFIX))
                {
                    answer = answer.Remove(0, LOADED_PROGRAM_PREFIX.Length);
                }
                return answer;
            }
        }

        // returns false if speed was not zero after maxWait
        public bool IsURMoving()
        {
            double speedSq =
                Math.Abs(JointSpeed.SegmentElement(0)) +
                Math.Abs(JointSpeed.SegmentElement(1)) +
                Math.Abs(JointSpeed.SegmentElement(2)) +
                Math.Abs(JointSpeed.SegmentElement(3)) +
                Math.Abs(JointSpeed.SegmentElement(4)) +
                Math.Abs(JointSpeed.SegmentElement(5));
            return speedSq >= zeroThreshold;
        }

        public Task<bool> WaitForJointSpeedZero(TimeSpan maxWait, CancellationToken cancellationToken)
        {
            return Task.Run(async () =>
            {
                double speedSq =
                Math.Abs(JointSpeed.SegmentElement(0)) +
                Math.Abs(JointSpeed.SegmentElement(1)) +
                Math.Abs(JointSpeed.SegmentElement(2)) +
                Math.Abs(JointSpeed.SegmentElement(3)) +
                Math.Abs(JointSpeed.SegmentElement(4)) +
                Math.Abs(JointSpeed.SegmentElement(5));

                DateTime start = DateTime.Now;
                while ((speedSq > zeroThreshold) && (DateTime.Now - start) < maxWait)
                {
                    await Task.Delay(zeroWait, cancellationToken);
                    speedSq =
                    Math.Abs(JointSpeed.SegmentElement(0)) +
                    Math.Abs(JointSpeed.SegmentElement(1)) +
                    Math.Abs(JointSpeed.SegmentElement(2)) +
                    Math.Abs(JointSpeed.SegmentElement(3)) +
                    Math.Abs(JointSpeed.SegmentElement(4)) +
                    Math.Abs(JointSpeed.SegmentElement(5));
                }

                Debug.Log($"UR Control ({ip}): UR done: {DateTime.Now.Ticks / 1000000000.0:F6}");
                if (!(speedSq > zeroThreshold))
                {
                    return true;
                }
                else
                {
                    Debug.Log($"UR Control ({ip}): Joint speed did not reach zero after {maxWait.TotalSeconds}s");
                    return false;
                }
            });
        }

        public void WaitForProgramDone()
        {
            RuntimeState = Runtime_State.Undefined;
            while (RuntimeState == Runtime_State.Undefined)
            {
                Thread.Sleep(1);
            }
            RuntimeState = Runtime_State.Undefined;
            while (RuntimeState == Runtime_State.Undefined)
            {
                Thread.Sleep(1);
            }
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 100 && RuntimeState != Runtime_State.Playing)
            {
                Thread.Sleep(1);
                // if (ProgramController.WaitPause(() => PauseURProgram()))
                // {
                //     throw new Exception("TODO continue movement");
                // }
            }
            while (RuntimeState != Runtime_State.Stopped)
            {
                Thread.Sleep(1);
            }
        }

        // returns false if goal was not reached after maxWait
        public Task<bool> WaitForTcpGoalReached(double goalX, double goalY, double goalZ, double goalRx, double goalRy, double goalRz, TimeSpan maxWait)
        {
            return Task.Run(async () =>
            {
                double distanceSq =
                Math.Abs(goalX - TcpPose.SegmentElement(0)) +
                Math.Abs(goalY - TcpPose.SegmentElement(1)) +
                Math.Abs(goalZ - TcpPose.SegmentElement(2)) +
                Math.Abs(goalRx - TcpPose.SegmentElement(3)) +
                Math.Abs(goalRy - TcpPose.SegmentElement(4)) +
                Math.Abs(goalRz - TcpPose.SegmentElement(5));

                DateTime start = DateTime.Now;
                while ((distanceSq > zeroThreshold) && (DateTime.Now - start) < maxWait)
                {
                    await Task.Delay(zeroWait);
                    distanceSq =
                    Math.Abs(goalX - TcpPose.SegmentElement(0)) +
                    Math.Abs(goalY - TcpPose.SegmentElement(1)) +
                    Math.Abs(goalZ - TcpPose.SegmentElement(2)) +
                    Math.Abs(goalRx - TcpPose.SegmentElement(3)) +
                    Math.Abs(goalRy - TcpPose.SegmentElement(4)) +
                    Math.Abs(goalRz - TcpPose.SegmentElement(5));
                }

                Debug.Log($"UR Control ({ip}): UR done: {DateTime.Now.Ticks / 1000000000.0:F6}");
                if (!(distanceSq > zeroThreshold))
                {
                    return true;
                }
                else
                {
                    Debug.Log($"UR Control ({ip}): TCP did not reach goal after {maxWait.TotalSeconds}s");
                    return false;
                }
            });
        }

        // returns false if goal was not reached after maxWait
        public Task<bool> WaitForJointGoalReached(double j1, double j2, double j3, double j4, double j5, double j6, TimeSpan maxWait)
        {
            return Task.Run(async () =>
            {
                double distanceSq =
                Math.Abs(j1 - JointState.SegmentElement(0)) +
                Math.Abs(j2 - JointState.SegmentElement(1)) +
                Math.Abs(j3 - JointState.SegmentElement(2)) +
                Math.Abs(j4 - JointState.SegmentElement(3)) +
                Math.Abs(j5 - JointState.SegmentElement(4)) +
                Math.Abs(j6 - JointState.SegmentElement(5));

                DateTime start = DateTime.Now;
                while ((distanceSq > zeroThreshold) && (DateTime.Now - start) < maxWait)
                {
                    await Task.Delay(zeroWait);
                    distanceSq =
                    Math.Abs(j1 - JointState.SegmentElement(0)) +
                    Math.Abs(j2 - JointState.SegmentElement(1)) +
                    Math.Abs(j3 - JointState.SegmentElement(2)) +
                    Math.Abs(j4 - JointState.SegmentElement(3)) +
                    Math.Abs(j5 - JointState.SegmentElement(4)) +
                    Math.Abs(j6 - JointState.SegmentElement(5));

                    //Debug.Log($"{distanceSq:F4}");
                }

                Debug.Log($"UR Control ({ip}): UR done: {DateTime.Now.Ticks / 1000000000.0:F6}");
                if (!(distanceSq > zeroThreshold))
                {
                    return true;
                }
                else
                {
                    Debug.Log($"UR Control ({ip}): Joints did not reach goal after {maxWait.TotalSeconds}s");
                    return false;
                }
            });
        }

        public void StartFreedrive(TimeSpan duration)
        {
            SendCommandToUr($"freedrive_mode()\n sleep({duration.TotalSeconds:F4})", $"UnityFreedriveTime");
        }

        public void StartFreedrive()
        {
            // Dumb solution, but works. Unless someone really wants to use freedrive longer than 2 minutes.
            StartFreedrive(TimeSpan.FromSeconds(120.0));
        }

        public void StopFreedrive()
        {
            SendCommandToUr($"end_freedrive_mode()", "UnityStopFreedrive");
        }

        public void SetToolVoltage(ToolVoltage voltage)
        {
            switch (voltage)
            {
                case ToolVoltage.V0:
                    SendCommandToUr($"set_tool_voltage(0)", "UnityToolVoltage0");
                    break;
                case ToolVoltage.V12:
                    SendCommandToUr($"set_tool_voltage(12)", "UnityToolVoltage12");
                    break;
                case ToolVoltage.V24:
                    SendCommandToUr($"set_tool_voltage(24)", "UnityToolVoltage24");
                    break;
            }
        }

        // Careful with the program name. Only use letters and no spaces! (Not sure about the rules, but those seem safe)
        private void SendCommandToUr(string urCommand, string programName = "UnityCommand")
        {
            if (connection != null)
                SendCommandsToUr(new string[] { urCommand }, programName);
        }

        private void SendCommandsToUr(string[] urCommands, string programName = "UnityCommand")
        {
            StringBuilder sb = new StringBuilder($"def {programName}():\n");
            foreach (string urCommand in urCommands)
            {
                sb.Append($" {urCommand}\n");
            }
            sb.Append($"end\n");

            SendToUr(sb.ToString());
        }

        public void FetchProgramList()
        {
            programListCancel = new CancellationTokenSource();
            MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Starting program list task");
            GetProgramList();
        }

        private void GetProgramList()
        {
            if (stopped)
            {
                MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Not starting program list task because UR Control is stopped.");
                return;
            }

            List<string> t_URPrograms = new();

            CancellationToken token = programListCancel.Token;
            Task poseTask = Task.Run(() =>
            {
                MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Starting program list task");
                DirectoryInfo directory = null;

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        directory = DownloadPrograms();

                        if (directory != null)
                        {
                            FileInfo[] files = directory.GetFiles("*.urp", SearchOption.AllDirectories);
                            MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Found {files.Length} programs on UR");
                            URPrograms.Clear();
                            foreach (FileInfo f in files)
                            {
                                URPrograms.Add(new(f.Name));
                                MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Found program: {f.Name}");
                            }

                            try
                            {
                                Task.Delay(programListUpdateWait, token).Wait();
                            }
                            catch (TaskCanceledException) { }
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (ex is AggregateException ax)
                    {
                        foreach (Exception inEx in ax.Flatten().InnerExceptions)
                        {
                            if (inEx is not TaskCanceledException)
                            {
                                MyLogger<UrControl>.StaticLogError($"UR Control ({ip}): Program list task error: {ex}");
                            }
                        }
                    }
                    else
                    {
                        MyLogger<UrControl>.StaticLogError($"UR Control ({ip}): Program list task error: {ex}");
                    }
                }

                MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Stopped program list task");
            }, token);
        }

        public string[] GetProgram(string programName)
        {
            string progName = Path.GetFileNameWithoutExtension(programName);

            MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Getting program \"{progName}\" from {ip}");

            try
            {
                // Only download the programs if GetProgramList has not done it already
                DirectoryInfo directory;
                if (Directory.Exists(urProgramsPath))
                {
                    directory = new DirectoryInfo(urProgramsPath);
                }
                else
                {
                    directory = DownloadPrograms();
                }

                if (directory != null)
                {
                    var files = directory.GetFiles("*.script", SearchOption.AllDirectories);

                    foreach (FileInfo file in files)
                    {
                        if (Path.GetFileNameWithoutExtension(file.FullName) == progName)
                        {
                            return File.ReadAllLines(file.FullName);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                MyLogger<UrControl>.StaticLogError($"UR Control ({ip}): Error GetProgram: " + e);
            }

            return Array.Empty<string>();
        }

        private DirectoryInfo DownloadPrograms()
        {
            try
            {
                if (Directory.Exists(urProgramsPath))
                {
                    Directory.Delete(urProgramsPath, true);
                }
                DirectoryInfo directory = Directory.CreateDirectory(urProgramsPath);

                lock (sshConnectionLock)
                {
                    // This does not work with URSim without some configuration changes:
                    // (Please, never do this for anything else than URSim; This is very unsafe!)
                    //
                    //   sudo apt install openssh-server
                    // In /etc/ssh/sshd_config set:
                    //    - PermitRootLogin yes
                    //    - PasswordAuthentication yes
                    //   sudo systemctl restart ssh
                    //
                    // Then:
                    //   sudo -i
                    //   passwd 
                    //      -> set to "easybot"
                    //   exit
                    //
                    // Test by trying to ssh with root to the URSim IP.
                    //
                    // Also needed, do as root:
                    //    ln -s /home/ur/ursim/ursim-5.11.0.108249/programs /programs
                    //    
                    //      (the folder "ursim-5.11.0.108249" will have a different name, according to
                    //      the Polyscope version. Just use the folder in /home/ur/ursim/ that
                    //      starts with "ursim-5")
                    //
                    // For the actual robot, this should just work without any of this.

                    MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Downloading programs from UR via SCP to {directory.FullName}");
                    ScpClient scpclient = new(ip.ToString(), "root", "easybot");
                    scpclient.Connect();
                    scpclient.Download("/programs/", directory);
                    scpclient.Disconnect();
                    MyLogger<UrControl>.StaticLog($"UR Control ({ip}): Finished downloading programs from UR");

                    return directory;
                }
            }
            catch (Exception e)
            {
                MyLogger<UrControl>.StaticLogError($"UR Control ({ip}): Error GetProgramList: " + e);
                return null;
            }
        }

        public void PauseProgram(bool pause)
        {
            requestToPauseProgram = pause;
        }

        public Task RunUrProgram(string programName, Action<bool, string> result = null)
        {
            Debug.Log($"UR Control ({ip}): Request to run UR program {programName}");
            bool ok = false;
            bool error = false;
            requestToPauseProgram = false;
            string errorMessage = "";
            stop = false;

            if (poseCancel != null)
            {
                poseCancel.Cancel();
                poseCancel.Dispose();
            }
            poseCancel = new();
            CancellationToken token = poseCancel.Token;

            Task poseTask = Task.Run(() =>
            {
                ok = LoadProgramInUR(programName);
                if (ok && !token.IsCancellationRequested)
                {
                    ok = IsInRemote();
                    if (ok && !token.IsCancellationRequested)
                    {
                        ok = IsUrStatusNormal(out string c_s);
                        if (!ok && c_s.Contains("PROTECTIVE_STOP"))
                        {
                            ok = UnlockProtectiveStop();
                        }

                        if (c_s.Contains("SAFEGUARD_STOP"))
                        {
                            Debug.Log($"UR is in Safe Guard, we will wait unitl it back to normal");
                            while (true)
                            {
                                ok = IsUrStatusNormal(out c_s);
                                if (ok)
                                {
                                    break;
                                }

                                Thread.Sleep(400);
                            }
                        }

                        if (ok && !token.IsCancellationRequested)
                        {
                            ok = PlayLoadedProgram();
                            if (!ok)
                            {
                                errorMessage = $"UR could not play the program {programName}";
                                error = true;
                            }
                        }
                        else
                        {
                            errorMessage = $"UR is not in NORMAL mode, current mode: {c_s}, please check UR.";
                            error = true;
                        }
                    }
                    else
                    {
                        errorMessage = $"UR is not in Remote mode, please switch to Remote mode.";
                        error = true;
                    }
                }
                else
                {
                    errorMessage = $"{programName} could not be loaded in UR";
                    error = true;
                }

                if (ok && !token.IsCancellationRequested)
                {
                    Thread.Sleep(1000);
                    string current_state = "";
                    bool t_popupMode = false;
                    while (!token.IsCancellationRequested)
                    {
                        if (IsUrStatusNormal(out current_state))
                        {
                            if (!t_popupMode)
                            {
                                if (error)
                                {
                                    PlayLoadedProgram();
                                }

                                error = false;
                                if (requestToPauseProgram)
                                {
                                    PauseURProgram();
                                    while (requestToPauseProgram)
                                    {
                                        Thread.Sleep(100);
                                    }
                                    PlayLoadedProgram();
                                    Thread.Sleep(500);
                                }

                                if (!IsProgramRunning())
                                {
                                    Debug.Log("Program is not running anymore.");
                                    break;
                                }
                            }

                            if (PopUpisOn)
                            {
                                t_popupMode = true;
                                PopUpisOn = false;
                            }

                            if (requestToClosePopUp)
                            {
                                ClosePopUp();
                                requestToClosePopUp = false;
                                t_popupMode = false;
                                if (ContinueAfterClosePopUp)
                                {
                                    PlayLoadedProgram();
                                }
                                else
                                {
                                    error = true;
                                    errorMessage = "User closed the UR Popup and stopped the UR.";
                                    break;
                                }

                            }
                        }
                        else
                        {
                            // TODO: pop up??
                            error = true;
                            Debug.Log($"UR is not in the NORMAL state. Current state is: {current_state}. " +
                                $"We will wait unitl it back to normal.");
                            //break;
                        }

                        if (stop || token.IsCancellationRequested)
                        {
                            break;
                        }

                        Thread.Sleep(500);
                    }
                }

                result?.Invoke(!error, errorMessage);

                poseCancel?.Cancel();
                poseCancel?.Dispose();
                poseCancel = null;
            }, token);

            return poseTask;
        }

        public bool LoadProgramInUR(string urProgramName)
        {
            try
            {
                string response = dashboardClient.SendMessage("Load " + urProgramName);
                if (response.ToLower().Contains($"loading program:"))
                {
                    return true;
                }
                else
                {
                    Debug.LogError($"UR Control ({ip}): Loading UR program failed. UR answered: {response}");
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in LoadingProgramInUR:" + e);
                return false;
            }
        }

        public bool PlayLoadedProgram()
        {
            try
            {
                string response = dashboardClient.SendMessage("Play");
                if (response.ToLower().Contains("starting program"))
                {
                    return true;
                }
                else
                {
                    Debug.LogError($"UR Control ({ip}): Could not Play UR program. UR answered: {response}");
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in PlayLoadedProgram:" + e);
                return false;
            }

        }

        public bool IsProgramRunning()
        {
            try
            {
                string result = dashboardClient.SendMessage("Running");
                return !result.ToLower().Contains("false");
            }
            catch (Exception e)
            {
                // when we dont know the program is running or not, we return true to avoid bad stuff
                Debug.LogError($"UR Control ({ip}): Error in CheckProgramRuninnig:" + e);
                return true;
            }
        }

        public bool PauseURProgram()
        {
            try
            {
                string result = dashboardClient.SendMessage("pause");
                return result.ToLower().Contains("pausing program");
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in PauseURProgram: " + e);
                return false;
            }
        }

        public bool StopURProgram()
        {
            try
            {
                stop = true;

                string result = dashboardClient.SendMessage("stop");
                return result.ToLower().Contains("stopped");
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in StopURProgram: " + e);
                return false;
            }
        }

        public bool IsUrStatusNormal(out string currentState)
        {
            try
            {
                string result = dashboardClient.SendMessage("safetystatus");
                currentState = result;
                if (result.Contains("NORMAL"))
                {
                    return true;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in CheckURStatus: " + e);
                currentState = "";
            }

            Debug.Log($"UR Control ({ip}): CheckURStatus: " + currentState);
            return false;
        }

        public bool IsInRemote()
        {
            try
            {
                string result = dashboardClient.SendMessage("is in remote control");
                return result.ToLower().Contains("true");
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in IsInRemote: " + e);
                return false;
            }
        }

        public void RequestToClosePopUp(bool continueProgram)
        {
            ContinueAfterClosePopUp = continueProgram;
            requestToClosePopUp = true;
        }

        public bool ClosePopUp()
        {
            try
            {
                string result = dashboardClient.SendMessage("close popup");
                Debug.Log($"UR Control ({ip}): ClosePopUp result:" + result);
                return result.ToLower().Contains("true");
            }
            catch (Exception e)
            {
                Debug.LogError("Error in isInRemote: " + e);
                return false;
            }
        }

        public string GetProgramState()
        {
            try
            {
                string result = dashboardClient.SendMessage("programState");
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in GetProgramState: " + e);
                return string.Empty;
            }
        }

        public bool UnlockProtectiveStop()
        {
            try
            {
                string result = dashboardClient.SendMessage("unlock protective stop");
                return result.ToLower().Contains("protective stop releasing");
            }
            catch (Exception e)
            {
                Debug.LogError($"UR Control ({ip}): Error in UnlockProtectiveStop: " + e);
                return false;
            }
        }

        public URDigitalInputs GetDigitalInput()
        {
            URDigitalInputs inputs = new();

            Array.Copy(DigitalInput, 0, inputs.standard, 0, 8);
            Array.Copy(DigitalInput, 8, inputs.configurable, 0, 8);
            Array.Copy(DigitalInput, 16, inputs.tool, 0, 2);

            return inputs;
        }

        public void StopMoving()
        {
            //SendCommandToUr($"stopj(2)");
            StopUr();
        }

        private UrWaypoint GetStartPoint(string[] urProgram)
        {
            // This function assumes that the starting waypoint in a UR program is always the first two
            // subsequent lines that conform to the following pattern:
            //
            //  global <Waypoint Name>_p=p[<Waypoint TCP Pose>]
            //  global <Waypoint Name>_q=[<Waypoint Joints>]
            //
            // If the program does not contain any subsequent lines like these, it is assumed that the
            // program does not contain any waypoints at all (for example, a program that only has
            // TruLifter nodes).

            for (int l = 0; l < urProgram.Length - 1; l++)
            {
                // We always look at a pair of lines
                string line = urProgram[l].Trim();
                string nextLine = urProgram[l + 1].Trim();

                // First we construct a regular expression that checks if a line has the form we need.
                string nameGroup = "name";
                string[] numberGroups = { "n1", "n2", "n3", "n4", "n5", "n6" };
                string floatRegex = @"-?[0-9]*(?:\.[0-9]*)";

                StringBuilder regexString = new StringBuilder(string.Empty);

                // Using the term "(?'NAME'regexp) means that if a part of the string conforms to the
                // regular expression "regexp", we can later access that part with the group name "NAME"

                // First we check if the line starts with "global", followed by a space, followed by a
                // string of arbitrary length (at least 1), followed by "=", followed by
                // either 0 or 1 times "p", followed by "[". If we find the string of arbitrary length,
                // we can later access it with the group name given by the variable nameGroup
                regexString.Append(@"^global (?'");
                regexString.Append(nameGroup);
                regexString.Append(@"'\w+)=p?\[");
                // Then we check 6 times if the line contains a float number (given by the regular
                // expression defined in the variable floatRegex), followed by ", " (except the
                // last line). If we find the  float numbers, we can later access them with the
                // group names given by the array numberGroups.
                regexString.Append($"(?'{numberGroups[0]}'{floatRegex}), ");
                regexString.Append($"(?'{numberGroups[1]}'{floatRegex}), ");
                regexString.Append($"(?'{numberGroups[2]}'{floatRegex}), ");
                regexString.Append($"(?'{numberGroups[3]}'{floatRegex}), ");
                regexString.Append($"(?'{numberGroups[4]}'{floatRegex}), ");
                regexString.Append($"(?'{numberGroups[5]}'{floatRegex})");
                // Finally, we check if the string ends with "]". Anything that comes after this is ignored.
                regexString.Append(@"\]");

                Regex regex = new(regexString.ToString());

                Match match = regex.Match(line.Trim());
                Match matchNextLine = regex.Match(nextLine.Trim());

                // Check if both lines conform to the general structure we need.
                if (match.Success && matchNextLine.Success)
                {
                    string[] numberStrings = new string[numberGroups.Length];
                    string[] numberStringsNextLine = new string[numberGroups.Length];
                    string parsedName;
                    string parsedNameNextLine;

                    try
                    {
                        // Check if we can access the groups we need, using the group names defined
                        // in nameGroup and numberGroups.
                        for (int num = 0; num < numberGroups.Length; num++)
                        {
                            numberStrings[num] = match.Groups[numberGroups[num]].Value;
                            numberStringsNextLine[num] = matchNextLine.Groups[numberGroups[num]].Value;
                        }

                        parsedName = match.Groups[nameGroup].Value;
                        parsedNameNextLine = matchNextLine.Groups[nameGroup].Value;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"UR Control ({ip}): Parsing error (regex): {ex}");
                        continue;
                    }

                    // Check if the two potential names we found end with _p and _q, respectively
                    if (!(parsedName.EndsWith("_p") && parsedNameNextLine.EndsWith("_q")))
                    {
                        continue;
                    }

                    parsedName = parsedName.Remove(parsedName.Length - 2);
                    parsedNameNextLine = parsedNameNextLine.Remove(parsedNameNextLine.Length - 2);

                    // Check if the two potential names are actually the same, apart from _p and _q.
                    if (parsedName != parsedNameNextLine)
                    {
                        continue;
                    }
                    // At this point, we have found the starting waypoint's name.

                    float[] numbers = new float[6];
                    float[] numbersNextLine = new float[6];

                    // Finally, we process the two times six potential numbers we found by trying
                    // to parse them as floats.
                    bool numberParseBad = false;
                    for (int num = 0; num < numberStrings.Length; num++)
                    {
                        try
                        {
                            numbers[num] = float.Parse(numberStrings[num], System.Globalization.CultureInfo.InvariantCulture);
                            numbersNextLine[num] = float.Parse(numberStringsNextLine[num], System.Globalization.CultureInfo.InvariantCulture);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"UR Control ({ip}): Parsing error (float): {ex}");
                            numberParseBad = true;
                            break;
                        }
                    }

                    if (numberParseBad)
                    {
                        continue;
                    }
                    // At this point, we know that the two times six potential numbers are floats and are done.

                    return new UrWaypoint(parsedName, numbers, numbersNextLine);
                }
            }

            // We only reach this part if no two subsequent lines in the UR program conform to the structure given above.
            Debug.LogError($"UR Control ({ip}): No waypoints found in UR program {urProgram[0]}");
            return new UrWaypoint(string.Empty, Array.Empty<float>(), Array.Empty<float>());
        }

        public UrWaypoint getProgramStartPosition(string programName)
        {
            string[] program = GetProgram(programName);
            UrWaypoint start = GetStartPoint(program);
            return start;
        }

        public void GoToStartPoint(string programName, float acceleration = 1.4f, float velocity = 1.0f)
        {
            UrWaypoint start = getProgramStartPosition(programName);
            Debug.Log($"UR Control ({ip}): Go to {start}");
            MakeConnection().Wait();
            SendCommandToUr(
                $"movej(get_inverse_kin(" +
                $"{PoseToString(start.pose[0], start.pose[1], start.pose[2], start.pose[3], start.pose[4], start.pose[5])}, qnear=" +
                $"{JointsToString(start.joints[0], start.joints[1], start.joints[2], start.joints[3], start.joints[4], start.joints[5])}" +
                $"), a={acceleration:F6}, v={velocity:F6})");
        }

        public bool CurrentNearStartPosition(string programName)
        {
            UrWaypoint start = getProgramStartPosition(programName);
            double diff = 0;
            for (int i = 0; i < JointState.Count; i++)
            {
                diff += Math.Abs(JointState[i] - start.joints[i]);
            }
            if (diff > 1)
                return false;
            else
                return true;
        }

        public void StartTcpDirectionMove(Vector3 direction, float speed)
        {
            Vector3 dir = direction.normalized * speed;

            SendCommandsToUr(
                new string[] {
                $"while True:",
                $"  speedl([{dir.x},{dir.y},{dir.z},0,0,0], 1.0, 0.004)",
                $"end",
                });
        }

        // For multiple commands
        // Careful with the program name. Only use letters and no spaces! (Not sure about the rules, but those seem safe)
        private void SendCommandToUr(string[] urCommands, string programName = "UnityCommand")
        {
            StringBuilder stringBuilder = new StringBuilder();

            stringBuilder.AppendLine($"def {programName}():");
            foreach (string urCommand in urCommands)
            {
                stringBuilder.AppendLine($"  {urCommand}");
            }
            stringBuilder.AppendLine($"end");

            SendToUr(stringBuilder.ToString());
        }

        private void SendToUr(string message)
        {
            byte[] messageBytes = Encoding.UTF8.GetBytes(message);

            Debug.Log($"UR Control ({ip}): Sending: {message}");
            bool sent = false;
            //byte[] reponse = new byte[2048];

            while (!sent && connectionCancel != null && !connectionCancel.Token.IsCancellationRequested)
            {
                try
                {
                    Debug.Log($"UR Control ({ip}): Sending message to UR");
                    connection.Send(messageBytes);
                    sent = true;
                    Debug.Log($"UR Control ({ip}): Message sent to UR successfully");
                }
                catch (SocketException sockEx)
                {
                    Debug.Log($"UR Control ({ip}): Socket error: {sockEx}");
                    MakeConnection().Wait();
                }
                catch (Exception ex)
                {
                    Debug.Log($"UR Control ({ip}): Error: {ex}");
                }
            }
        }

        private void StopConnecting()
        {
            connectionCancel?.Cancel();

            if (connectionTask != null)
            {
                bool success = connectionTask.Wait(TimeSpan.FromMilliseconds(1000));
                if (!success)
                {
                    Debug.LogError($"UR Control ({ip}): Connection task did not finish.");
                }
                connectionTask = null;
            }

            if (connectionCancel != null)
            {
                connectionCancel.Dispose();
                connectionCancel = null;
            }

            if (urMessageCancel != null)
            {
                Debug.Log($"UR Control ({ip}): urMessageCancel");
                urMessageCancel.Cancel();
                urMessageCancel.Dispose();
                urMessageCancel = null;
            }
        }


        public bool isConnected = false;
        private Task MakeConnection()
        {
            isConnected = false;

            //if (connectionCancel != null)
            //{
            //    StopConnecting();
            //}

            if (connection != null && !connection.Connected)
            {
                StopConnecting();
            }

            connectionCancel = new CancellationTokenSource();
            CancellationToken token = connectionCancel.Token;

            connectionTask = Task.Run(() =>
            {
                Socket newConnection = new Socket(urScriptEndpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                newConnection.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
                newConnection.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, 1);
                newConnection.SendTimeout = 1000;
                newConnection.ReceiveTimeout = 1000;

                Debug.Log($"UR Control ({ip}): Trying to connect to {urScriptEndpoint}");
                Task connectTask = Task.Run(() => { newConnection.Connect(urScriptEndpoint); }, token);

                while (!connectTask.IsCompleted)
                {
                    if (token.IsCancellationRequested)
                    {
                        try { newConnection.Close(); } catch { }
                        return;
                    }
                    Task.Delay(TimeSpan.FromMilliseconds(100)).Wait();
                }

                if (connectTask.Exception != null)
                {
                    string exString = $"UR Control ({ip}): Connection Error: ";

                    foreach (Exception ex in connectTask.Exception.Flatten().InnerExceptions)
                    {
                        exString += ex.Message + " --- ";
                    }

                    Debug.LogError(exString);
                    try { newConnection.Close(); } catch { }
                }
                else
                {
                    connection = newConnection;
                    Debug.Log($"UR Control ({ip}): Connected to {urScriptEndpoint}");

                    isConnected = true;
                }
            }, token);

            return connectionTask;
        }

        private void PopupMessageCheck()
        {
            if (stopped)
                return;
            urMessageCancel = new CancellationTokenSource();
            CancellationToken token = urMessageCancel.Token;

            byte[] msg;
            int index = 0;
            int ind = 0;
            int sizemessagePart = 0;
            URRequestValueMessage valueMessage;

            var messagetask = Task.Run(() =>
            {
                while (!token.IsCancellationRequested)
                {
                    if (connection != null)
                    {
                        try
                        {
                            msg = new byte[4096];
                            index = connection.Receive(msg);
                            ind = 0;
                            while (true)
                            {
                                if (ind + 5 < index)
                                {
                                    Array.Reverse(msg, ind, 4);
                                    sizemessagePart = BitConverter.ToInt32(msg, ind);
                                    Array.Reverse(msg, ind, 4);

                                    //byte messageType = msg[ind + 4];
                                    if (msg[ind + 4] == 20)
                                    {
                                        //byte robotMessageType = msg[ind + 14];
                                        if (msg[ind + 14] == 9)
                                        {
                                            valueMessage = new URRequestValueMessage();
                                            valueMessage.UpdateMessage(msg, ind);
                                            valueMessage.CheckPopUp();
                                            PopUpisOn = valueMessage.isURPop ? valueMessage.isURPop : PopUpisOn;
                                            PopUpMessage = valueMessage.isURPop ? valueMessage.MessagePopUp : PopUpMessage;
                                        }
                                    }

                                    ind += sizemessagePart;
                                }
                                else
                                {
                                    break;
                                }
                            }
                        }
                        catch (SocketException)
                        {
                            Debug.Log($"UR Control ({ip}): MessageFromUR Connection is not established");
                            MakeConnection().Wait();
                        }
                        catch (Exception e)
                        {
                            Debug.Log($"UR Control ({ip}): MessageFromUR there is an error to convert message: " + e);
                        }
                    }

                    Thread.Sleep(100);
                }
            }, token);

        }

        public ArraySegment<double> TcpPose
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_TCP_pose].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 6);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0, 0, 0, 0 });
                }
            }
        }

        public ArraySegment<double> JointState
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_q].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 6);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0, 0, 0, 0 });
                }
            }
        }

        public bool[] DigitalOutput
        {
            get
            {
                if (rtdeClient.Uint64Data != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_digital_output_bits].index;
                    ulong aLong = rtdeClient.Uint64Data[index];

                    int[] intArray = new int[2];
                    intArray[0] = (int)aLong;
                    intArray[1] = (int)(aLong >> 32);

                    BitArray bitArray = new BitArray(intArray);

                    bool[] bools = new bool[64];
                    bitArray.CopyTo(bools, 0);
                    return bools;
                }
                else
                {
                    return new bool[64];
                }
            }
        }

        public bool[] DigitalInput
        {
            get
            {
                if (rtdeClient.Uint64Data != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_digital_input_bits].index;
                    ulong aLong = rtdeClient.Uint64Data[index];

                    int[] intArray = new int[2];
                    intArray[0] = (int)aLong;
                    intArray[1] = (int)(aLong >> 32);

                    BitArray bitArray = new BitArray(intArray);

                    bool[] bools = new bool[64];
                    bitArray.CopyTo(bools, 0);
                    return bools;
                }
                else
                {
                    return new bool[64];
                }
            }
        }

        public ArraySegment<double> TcpSpeed
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_TCP_speed].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 6);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0, 0, 0, 0 });
                }
            }
        }

        public ArraySegment<double> JointSpeed
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_qd].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 6);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0, 0, 0, 0 });
                }
            }
        }

        public ArraySegment<double> JointForce
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.actual_TCP_force].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 6);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0, 0, 0, 0 });
                }
            }
        }

        public ArraySegment<double> ElbowPosition
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.elbow_position].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 3);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0 });
                }
            }
        }

        public ArraySegment<double> ElbowVelocity
        {
            get
            {
                if (rtdeClient.DoubleData != null)
                {
                    int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.elbow_velocity].index;
                    return new ArraySegment<double>(rtdeClient.DoubleData, index, 3);
                }
                else
                {
                    return new ArraySegment<double>(new double[] { 0, 0, 0 });
                }
            }
        }

        public int RobotMode
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.robot_mode].index;
                return rtdeClient.Int32Data[index];
            }
        }

        public int SafetyMode
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.safety_mode].index;
                return rtdeClient.Int32Data[index];
            }
        }

        public int SafetyStatus
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.safety_mode].index;
                return rtdeClient.Int32Data[index];
            }
        }

        public enum Runtime_State : uint
        {
            Undefined = 69,
            Stopping = 0,
            Stopped = 1,
            Playing = 2,
            Pausing = 3,
            Paused = 4,
            Resuming = 5,
        }

        public Runtime_State RuntimeState
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.runtime_state].index;


                return (Runtime_State)rtdeClient.Uint32Data[index];
            }
            set
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.runtime_state].index;


                rtdeClient.Uint32Data[index] = (uint)value;
            }
        }

        // Bits 0-3:  Is power on | Is program running | Is teach button pressed | Is power button pressed
        public RobotStatus RobotStatusBits
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.runtime_state].index;
                return new RobotStatus(rtdeClient.Uint32Data[index]);
            }
        }

        // Bits 0 - 10: Is normal mode | Is reduced mode | Is protective stopped | Is recovery mode | Is safeguard stopped | Is system emergency stopped | Is robot emergency stopped | Is emergency stopped | Is violation | Is fault | Is stopped due to safety
        public SafetyStatus SafetyStatusBits
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.safety_status_bits].index;
                return new SafetyStatus(rtdeClient.Uint32Data[index]);
            }
        }

        public double TcpForceScalar
        {
            get
            {
                int index = rtdeClient.requestToTypeAndIndexMap[RtdeClient.RtdeRequestableData.tcp_force_scalar].index;
                return rtdeClient.DoubleData[index];
            }
        }

        public UrVars UrVariables
        {
            get
            {
                if (urVariables == null)
                {
                    // UR Variables are only avaible when activated in the constructor!
                    throw new NullReferenceException($"UR Control ({ip}): UR Variables not avaiable.");
                }
                else
                {
                    return urVariables.Value;
                }
            }
        }

        public static string PoseToString(float p0, float p1, float p2, float p3, float p4, float p5, string fStr = "F6")
        {
            return $"p[{p0.ToString(fStr)}, {p1.ToString(fStr)}, {p2.ToString(fStr)}, {p3.ToString(fStr)}, {p4.ToString(fStr)}, {p5.ToString(fStr)}]";
        }

        public static string JointsToString(float q0, float q1, float q2, float q3, float q4, float q5, string fStr = "F6")
        {
            return $"[{q0.ToString(fStr)}, {q1.ToString(fStr)}, {q2.ToString(fStr)}, {q3.ToString(fStr)}, {q4.ToString(fStr)}, {q5.ToString(fStr)}]";
        }

        public readonly struct UrVars
        {
            public readonly bool Connected => connection.Connected;
            private readonly UrVariableConnection connection;
            private readonly IPAddress robotIp;

            public UrVars(UrVariableConnection connection, IPAddress robotIp)
            {
                this.connection = connection;
                this.robotIp = robotIp;
            }

            public readonly bool IntsAvailable => connection.IntsAvailable(robotIp);
            public readonly bool StringsAvailable => connection.StringsAvailable(robotIp);
            public readonly bool BoolsAvailable => connection.BoolsAvailable(robotIp);
            public readonly bool FloatsAvailable => connection.FloatsAvailable(robotIp);

            public readonly int UrIntCnt => connection.UrIntCnt(robotIp);
            public readonly int UrStringCnt => connection.UrStringCnt(robotIp);
            public readonly int UrBoolCnt => connection.UrBoolCnt(robotIp);
            public readonly int UrFloatCnt => connection.UrFloatCnt(robotIp);

            public readonly int GetUrInt(int index)
            {
                return connection.GetUrInt(robotIp, index);
            }

            public readonly string GetUrString(int index)
            {
                return connection.GetUrString(robotIp, index);
            }

            public readonly bool GetUrBool(int index)
            {
                return connection.GetUrBool(robotIp, index);
            }

            public readonly float GetUrFloat(int index)
            {
                return connection.GetUrFloat(robotIp, index);
            }

            public readonly void SetUrInt(int index, int value)
            {
                connection.SetUrInt(robotIp, index, value);
            }

            public readonly void SetUrString(int index, string value)
            {
                connection.SetUrString(robotIp, index, value);
            }

            public readonly void SetUrBool(int index, bool value)
            {
                connection.SetUrBool(robotIp, index, value);
            }

            public readonly void SetUrFloat(int index, float value)
            {
                connection.SetUrFloat(robotIp, index, value);
            }
        }

        public readonly struct UrWaypoint
        {
            public readonly string name;
            public readonly float[] pose;
            public readonly float[] joints;

            public UrWaypoint(string name, float[] pose, float[] joints)
            {
                this.name = name;
                this.pose = pose;
                this.joints = joints;
            }

            public override string ToString()
            {
                return $"Waypoint " +
                    $"\"{name}\" -- " +
                    $"TCP: p[{string.Join(", ", pose)}] -- " +
                    $"Joints: [{string.Join(", ", joints)}]" +
                    $"";
            }
        }

        public class URDigitalInputs
        {
            public bool[] standard = new bool[8];
            public bool[] configurable = new bool[8];
            public bool[] tool = new bool[2];
        }

        public class URRequestValueMessage
        {
            public int messageSize = 0;
            public byte messageType = 0;
            public long timestamp = 0;
            public byte source = 0;
            public byte robotMessageType = 0;
            public int requestID = 0;
            public int requestedType = 0;
            public string requestTextMessage = "";

            public bool isURPop;
            public int TypePopUp;
            public string MessagePopUp;

            public override string ToString()
            {
                string msg = $"URRequestValueMessage\n" +
                    $"messageSize: {messageSize}\n" +
                    $"messageType: {messageType}\n" +
                    $"timestamp: {timestamp}\n" +
                    $"source: {source}\n" +
                    $"robotMessageType: {robotMessageType}\n" +
                    $"requestID: {requestID}\n" +
                    $"requestedType: {requestedType}\n" +
                    $"requestTextMessage: {requestTextMessage}\n" +
                    $"isURPop: {isURPop}\n" +
                    $"TypePopUp: {TypePopUp}\n" +
                    $"MessagePopUp: {MessagePopUp}"
                    ;

                return msg;
            }

            public URRequestValueMessage()
            {
                messageSize = 0;
                messageType = 0;
                timestamp = 0;
                source = 0;
                robotMessageType = 0;
                requestID = 0;
                requestedType = 0;
                requestTextMessage = "";
            }

            public void UpdateMessage(byte[] msg, int startIndex)
            {
                int ind = startIndex;
                Array.Reverse(msg, ind, 4);
                messageSize = BitConverter.ToInt32(msg, ind);
                ind += 4;

                messageType = msg[ind];
                ind++;

                Array.Reverse(msg, ind, 8);
                timestamp = BitConverter.ToInt64(msg, ind);
                ind += 8;

                source = msg[ind];
                ind++;

                robotMessageType = msg[ind];
                ind++;

                Array.Reverse(msg, ind, 4);
                requestID = BitConverter.ToInt32(msg, ind);
                ind += 4;

                Array.Reverse(msg, ind, 4);
                requestedType = BitConverter.ToInt32(msg, ind);
                ind += 4;

                // I dont know what is first four bytes for char array
                Debug.Log($"{msg[ind]} {msg[ind + 1]} {msg[ind + 2]} {msg[ind + 3]}");
                ind += 4;

                requestTextMessage = Encoding.UTF8.GetString(msg, ind, startIndex + messageSize - ind);
            }

            public void CheckPopUp()
            {
                if (requestedType == 8)
                {
                    isURPop = true;

                    // Message
                    if (requestTextMessage.ToLower().StartsWith("m"))
                    {
                        TypePopUp = 0;
                        MessagePopUp = requestTextMessage.Remove(0, 7);
                    }
                    // warning
                    else if (requestTextMessage.ToLower().StartsWith("w"))
                    {
                        TypePopUp = 1;
                        MessagePopUp = requestTextMessage.Remove(0, 7);
                    }
                    // Error
                    else if (requestTextMessage.ToLower().StartsWith("e"))
                    {
                        TypePopUp = 2;
                        MessagePopUp = requestTextMessage.Remove(0, 5);
                    }
                }
                else
                {
                    isURPop = false;
                }
            }
        }
    }
}

