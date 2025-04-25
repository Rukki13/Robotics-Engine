using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class MicontrolLifter : LifterModule {
#if ROBOT
    public MiControlLift controller;

    public float stepsToHeightMultiplier;
    public Vector2 minMaxHeight;
    public override float GetLifterHeight() {
        return 0;
    }

    public override IEnumerator SetLifterHeight(float height, Mission context) {
        while (true) {
            height = Mathf.Clamp(height, minMaxHeight.x, minMaxHeight.y);
            bool done = false;
            bool error = false;
            string errorCode = "";
            var task = Task.Run(() => {
                try {
                    error = true;
                    for (int i = 0; i < 10; i++) {
                        Thread.Sleep(100);

                        bool success = controller.SetDeviceMode(MiControl.DEVMode.MODE_Pos);
                        if (!success) {
                            errorCode = "Cant go into positionMode";
                        }
                        if (!success) {
                            continue;
                        }
                        success &= controller.AbsoluteMove((int)(height * stepsToHeightMultiplier));
                        if (!success) {
                            errorCode = "Cant set targetposition";
                        }
                        if (success) {
                            error = false;
                            break;
                        }
                    }
                    Thread.Sleep(1000);
                    //while (!controller.status.HasFlag(MiControl.Status.STAT_Reached)) {
                    //    Task.Delay(100);
                    //}
                    Debug.Log("STAT_Reached");
                    float pos = -10000000;
                    while (Mathf.Abs(pos - height) > 0.01f) {
                        try {
                            pos = controller.GetCurrentPosition() / stepsToHeightMultiplier;
                        }catch  (Exception e) {
                            Debug.LogException(e);
                        }
                        Thread.Sleep(100);
                    }
                    Debug.Log("Position  reached " + pos + " " + height);

                } catch (Exception ex) {
                    Debug.Log($"Position Error: {ex}");
                    errorCode = ex.Message;
                    error = true;
                }


                done = true;
            });

            while (!done) {
                yield return null;
            }
            if (error) {
                LogEvent("Failed Position move " + height + " " + errorCode);

                yield return context.WaitForErrorResolve("PositionMove failed! errorCode: " + errorCode);
            } else {
                LogEvent("Success Position move " + height);

                yield break;
            }
        }
    }

    
    public override IEnumerator Homing(Mission context) {
        while (true) {
            Debug.Log("Start reference");
            bool done = false;
            bool error = false;
            stop = false;

            var task = Task.Run(() => {
                try {

                    while (!stop) {

                        try {
                            controller.SetDeviceMode(MiControl.DEVMode.MODE_Pos);

                            controller.canBus.WriteSdo(controller.nodeId, MiControl.POS_HomingCmd, (byte)1);
                            break;
                        }catch(Exception e) {
                            Thread.Sleep(100);

                            Debug.LogException(e);
                        }
                    }
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    Thread.Sleep(1000);
                    Debug.Log("Reference " + sw.ElapsedMilliseconds);
                    MiControl.HomingStatus status = (MiControl.HomingStatus)0;
                    while (!stop && (status & MiControl.HomingStatus.HOME_STAT_Done) != MiControl.HomingStatus.HOME_STAT_Done) {
                        try {
                            status = controller.canBus.ReadSdo(controller.nodeId, MiControl.POS_HomingStatus);
                        } catch (Exception e) {
                            Debug.LogException(e);
                        }
                        Thread.Sleep(10);
                    }

                    if (!stop && (status & MiControl.HomingStatus.HOME_STAT_Error) == MiControl.HomingStatus.HOME_STAT_Error) {
                        while (!stop) {
                            try {
                                MiControl.HomingError error = controller.canBus.ReadSdo(controller.nodeId, MiControl.POS_HomingError);
                                break;
                            } catch (Exception e) {
                                Thread.Sleep(100);

                                Debug.LogException(e);
                            }
                        }
                        Debug.LogError($"Homing error: {controller.error}");
                        error = true;
                    }
                } catch (Exception ex) {
                    Debug.Log($"Homing Error: {ex}");
                    error = true;
                    Thread.Sleep(100);

                }
                Debug.Log("Done reference");

                done = true;
            });
            while (!done) {
                yield return null;
            }
            if (error) {
                LogEvent("Failed Homing");
                yield return context.WaitForErrorResolve("Failed to reference!");
                continue;
            } else {
                LogEvent("Success Homing");
                yield break;
            }
        }
        
    }
    bool stop;
    public override void SetLifterSpeed(float speed, Mission context = null) {
        controller.targetCurrent = - (int)(speed * 3000);
    }

    public override void OnStop() {
        base.OnStop();
        stop = true;
    }
#endif
}
