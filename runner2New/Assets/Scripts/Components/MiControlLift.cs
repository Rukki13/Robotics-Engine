using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class MiControlLift : MiControl
{
    [SerializeField] private DeviceMode _deviceMode;

    public enum DeviceMode { Current, Position }

    public float updateInterval = 0.1f;
    public int targetCurrent;
    private Thread actionThread;

    private void Awake()
    {
        actionThread = new Thread(ActionThread);
        actionThread.Start();
    }


    public bool debugasdf = false;

    private void OnApplicationQuit()
    {
        actionThread?.Abort();
    }

    private void ActionThread()
    {
        Init();

        while (true)
        {
            try
            {
                UpdateStatus();
                if (status.HasFlag(Status.STAT_StopOrHalt))
                {
                    Debug.Log("Status ResetError");
                    ResetError();
                }

                switch (_deviceMode)
                {
                    case DeviceMode.Current:
                        SetTargetCurrent(targetCurrent);
                        break;
                    case DeviceMode.Position:

                        break;
                    default:
                        throw new NotImplementedException();
                }

                if (debugasdf)
                {
                    debugasdf = false;


                }

            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            Thread.Sleep((int)(updateInterval * 1000));
        }
    }


    public void Init()
    {
        while (!canBus.ready)
        {
            Thread.Sleep(100);
        }

        Debug.Log("Initialize Lifter");

        while (true)
        {
            try
            {
                bool success = true;

                switch (_deviceMode)
                {
                    case DeviceMode.Current:
                        success &= canBus.WriteSdo(nodeId, DEV_Enable, false);
                        success &= canBus.WriteSdo(nodeId, DEV_Mode, DEVMode.MODE_Current);
                        success &= canBus.WriteSdo(nodeId, CURR_DesiredValue_Source, CurrentSource.Param_Curr_DesiredValue);
                        success &= canBus.WriteSdo(nodeId, DEV_Enable, true);

                        SetAccelerationForCurrent(100, 1000);
                        break;
                    case DeviceMode.Position:
                        success &= canBus.WriteSdo(nodeId, DEV_Enable, false);
                        success &= canBus.WriteSdo(nodeId, DEV_Mode, DEVMode.MODE_Pos);
                        //success &= canBus.WriteSdo(nodeId, VEL_DesiredValue_Source, VelocitySource.Param_Vel_DesiredValue);
                        success &= canBus.WriteSdo(nodeId, DEV_Enable, true);

                        SetAcceleration(100, 1000);
                        break;
                    default:
                        throw new NotImplementedException();
                }

                break;
            }
            catch (Exception e)
            {
                Thread.Sleep(100);
                Debug.LogException(e);
            }
        }
        Debug.Log("Lifter Initialized");

    }


    public void ResetError()
    {
        canBus.WriteSdo(nodeId, DEV_Enable, false);
        canBus.WriteSdo(nodeId, DEV_Mode, DEVMode.MODE_Current);
        canBus.WriteSdo(nodeId, CURR_DesiredValue_Source, CurrentSource.Param_Curr_DesiredValue);
        canBus.WriteSdo(nodeId, DEV_Enable, true);
    }


    public void SetAccelerationForCurrent(int deltaI_mA, int deltaT_ms) {
        canBus.WriteSdo(nodeId, CURR_Acc_dI, deltaI_mA);
        canBus.WriteSdo(nodeId, CURR_Acc_dT, deltaT_ms);
        canBus.WriteSdo(nodeId, CURR_Dec_dI, deltaI_mA);
        canBus.WriteSdo(nodeId, CURR_Dec_dT, deltaT_ms);
    }

    public void SetTargetRpm(int rpm) {
        canBus.WriteSdo(nodeId, VEL_DesiredValue, rpm);
    }

    public void SetTargetCurrent(int mA) {
        canBus.WriteSdo(nodeId, CURR_DesiredValue, mA);
    }

    public void ConfigurePositiveLimitSwitch(LimitSwitchInput limitSwitchInput) {
        canBus.WriteSdo(nodeId, DEV_DinLimitPos, limitSwitchInput);
    }

    public void ConfigureNegativeLimitSwitch(LimitSwitchInput limitSwitchInput) {
        canBus.WriteSdo(nodeId, DEV_DinLimitNeg, limitSwitchInput);
    }
    public class HomingHandle {
        public bool done;
        public bool error;
        public HomingHandle() {
            done = false;
            error = false;
        }
    }
   

    public void SetPositionLimitMin(int min) {
        canBus.WriteSdo(nodeId, POS_PositionLimitMin, min);
    }

    public void SetPositionLimitMax(int max) {
        canBus.WriteSdo(nodeId, POS_PositionLimitMax, max);
    }

    public int GetPositionLimitMin() {
        return canBus.ReadSdo(nodeId, POS_PositionLimitMin);
    }

    public int GetPositionLimitMax() {
        return canBus.ReadSdo(nodeId, POS_PositionLimitMax);
    }

    public int GetCurrentPosition() {
        return canBus.ReadSdo(nodeId, POS_ActualPosition);
    }

    public bool IsHomed() {
        Status status = canBus.ReadSdo(nodeId, DEV_Status);
        return (status & Status.STAT_HomingDone) == Status.STAT_HomingDone;
    }

    public bool AbsoluteMove(int count) {
        return canBus.WriteSdo(nodeId, POS_Mova, count);
    }

    public void RelativeMove(int count) {
        canBus.WriteSdo(nodeId, POS_Movr, count);
    }
}
