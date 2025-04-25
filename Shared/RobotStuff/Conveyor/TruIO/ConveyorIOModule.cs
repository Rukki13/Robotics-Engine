using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;
using UnityEngine;
using System.Linq;

public class ConveyorIOModule : ConveyorModule
{

#if ROBOT
    public IOPinInterface ios;

    public int pinInFrontObstacle = 7;
    public int pinInMidObstacle = 6;
    public int pinInBackObstacle = 5;

    public int pinOutBarrier = 5;
    public bool barrierDefaultState = false;

    public int pinOutFrontConveyorEnable = 0;
    public int pinOutFrontConveyorDirection = 1;
    public bool frontConveyorDefaultDirection = true;

    public int pinOutBackConveyorEnable = 2;
    public int pinOutBackConveyorDirection = 3;
    public bool backConveyorDefaultDirection = true;

    

    protected void Start() {
        base.Start();
    }

    protected void Update() {
        
    }
    public bool frontObstacleDefaultState = false;
    public bool midOtbsacleDefaultState = false;
    public bool backOtbsacleDefaultState = false;

    public bool frontObstacle { get { return frontObstacleDefaultState ? !ios.pinsIn[pinInFrontObstacle] : ios.pinsIn[pinInFrontObstacle]; } }
    public bool midObstacle { get { return midOtbsacleDefaultState ? !ios.pinsIn[pinInMidObstacle] : ios.pinsIn[pinInMidObstacle]; } }
    public bool backObstacle { get { return backOtbsacleDefaultState ? !ios.pinsIn[pinInBackObstacle] : ios.pinsIn[pinInBackObstacle]; } }

    public enum ConveyorSpeed {
        Out,
        Zero,
        In,
    }

    public bool barrier { set { if (pinOutBarrier != -1) { ios.pinsOut[pinOutBarrier] = barrierDefaultState == value; } } }

    public ConveyorSpeed frontConveyor { set { 
            switch (value) {
                case ConveyorSpeed.Out:
                    ios.pinsOut[pinOutFrontConveyorEnable] = true;
                    ios.pinsOut[pinOutFrontConveyorDirection] = frontConveyorDefaultDirection;
                    break;
                case ConveyorSpeed.Zero:
                    ios.pinsOut[pinOutFrontConveyorEnable] = false;
                    break;
                case ConveyorSpeed.In:
                    ios.pinsOut[pinOutFrontConveyorEnable] = true;
                    ios.pinsOut[pinOutFrontConveyorDirection] = !frontConveyorDefaultDirection;
                    break;
            }
        } 
    }
    public ConveyorSpeed backConveyor {
        set {
            switch (value) {
                case ConveyorSpeed.Out:
                    ios.pinsOut[pinOutBackConveyorEnable] = true;
                    ios.pinsOut[pinOutBackConveyorDirection] = backConveyorDefaultDirection;
                    break;
                case ConveyorSpeed.Zero:
                    ios.pinsOut[pinOutBackConveyorEnable] = false;
                    break;
                case ConveyorSpeed.In:
                    ios.pinsOut[pinOutBackConveyorEnable] = true;
                    ios.pinsOut[pinOutBackConveyorDirection] = !backConveyorDefaultDirection;
                    break;
            }
        }
        get {
            if (ios.pinsOut[pinOutBackConveyorEnable]) {
                return ConveyorSpeed.Zero;
            } else {
                if(ios.pinsOut[pinOutBackConveyorDirection] == backConveyorDefaultDirection) {
                    return ConveyorSpeed.Out;
                } else {
                    return ConveyorSpeed.In;
                }
            }
        }
    }


    public override IEnumerator BarrierUp(Mission context = null) {
        barrier = true;
        yield return new WaitForSecondsRealtime(2);
        
    }

    public override IEnumerator BarrierDown(Mission context = null) {
        barrier = false;
        yield return new WaitForSecondsRealtime(2);
    }
    public override IEnumerator HandshakeIn(Mission context = null) {

        AgvInterface.main.AddWarningLightTrigger(this);
        frontConveyor = ConveyorSpeed.In;
        backConveyor = ConveyorSpeed.In;
        
        
        while (!backObstacle) {
            yield return new WaitForEndOfFrame();
        }
        backConveyor = ConveyorSpeed.Zero;
      

        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 250) {
            if (frontObstacle) {
                sw.Restart();
            }
           
            yield return new WaitForEndOfFrame();
        }
        
        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;
        AgvInterface.main.RemoveWarningLightTrigger(this);

        /*
         * AgvInterface.main.AddWarningLightTrigger(this);
        frontConveyor = ConveyorSpeed.In;
        backConveyor = ConveyorSpeed.In;


        while (!backObstacle) {
            yield return null;
        }
        backConveyor = ConveyorSpeed.Zero;

        var sw = System.Diagnostics.Stopwatch.StartNew();


        while (sw.ElapsedMilliseconds < 15000) {
            if (midObstacle) {
                break;
            }
            yield return new WaitForEndOfFrame();
        }

        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;
        AgvInterface.main.RemoveWarningLightTrigger(this);

        */

        //AgvInterface.main.AddWarningLightTrigger(this);
        //frontConveyor = ConveyorSpeed.In;
        //backConveyor = ConveyorSpeed.In;
        //
        //
        //while (!frontObstacle) {
        //    if (backObstacle) {
        //        backConveyor = ConveyorSpeed.Zero;
        //    }
        //    yield return new WaitForEndOfFrame();
        //}
        //var sw = System.Diagnostics.Stopwatch.StartNew();
        //while (sw.ElapsedMilliseconds < 150) {
        //    if (frontObstacle) {
        //        sw.Restart();
        //    }
        //    if (backObstacle) {
        //        backConveyor = ConveyorSpeed.Zero;
        //    }
        //    if(sw.ElapsedMilliseconds > 1000 * 60) {
        //        var backConvBackup = backConveyor;
        //        frontConveyor = ConveyorSpeed.Zero;
        //        backConveyor = ConveyorSpeed.Zero;
        //        yield return context.WaitForErrorResolve("Timeout in Handshake in");
        //        sw.Restart();
        //        frontConveyor = ConveyorSpeed.In;
        //        backConveyor = backConvBackup;
        //    }
        //    
        //    yield return new WaitForEndOfFrame();
        //    
        //}
        //
        //frontConveyor = ConveyorSpeed.Zero;
        //backConveyor = ConveyorSpeed.Zero;
        //AgvInterface.main.RemoveWarningLightTrigger(this);

    }




    public override IEnumerator HandshakeOut(Mission context = null) {
        AgvInterface.main.AddWarningLightTrigger(this);
        frontConveyor = ConveyorSpeed.Out;
        backConveyor = ConveyorSpeed.Out;
       
        while (!frontObstacle) {
            yield return new WaitForEndOfFrame();
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 2000) {
            if (frontObstacle) {
                sw.Restart();
            }
            if (sw.ElapsedMilliseconds > 1000 * 60) {
                frontConveyor = ConveyorSpeed.Zero;
                backConveyor = ConveyorSpeed.Zero;
                yield return context.WaitForErrorResolve("Timeout in Handshake out");
                sw.Restart();
                frontConveyor = ConveyorSpeed.Out;
                backConveyor = ConveyorSpeed.Out;
            }
            yield return new WaitForEndOfFrame();
        }
        
        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;
        AgvInterface.main.RemoveWarningLightTrigger(this);

    }

    public override void OnStop() {
        base.OnStop();
        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;
        barrier = false;
        AgvInterface.main.RemoveWarningLightTrigger(this);

    }
#endif
}
