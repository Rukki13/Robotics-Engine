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

public class ConveyorCeramtech : ConveyorModule
{

#if ROBOT
    public ConveyorSegment frontConveyor;
    public ConveyorSegment backConveyor;


    public LightBarrier frontObstacle;
    public LightBarrier backObstacle;

    [LogParameter]
    public bool debugfrontObstacle;
    [LogParameter]
    public bool debugbackObstacle;
    [LogParameter]
    public ConveyorSegment.ConveyorState debugfrontConveyorState;
    [LogParameter]
    public ConveyorSegment.ConveyorState debugbackConveyorState;
    protected void Start() {
        base.Start();
    }

    protected void Update() {
        debugfrontObstacle = frontObstacle.active;
        debugbackObstacle = backObstacle.active;
        debugfrontConveyorState = frontConveyor.state;
        debugbackConveyorState = backConveyor.state;
    }
   

    //public bool barrier { set { if (pinOutBarrier != -1) { ios.pinsOut[pinOutBarrier] = barrierDefaultState == value; } } }

    


    public override IEnumerator BarrierUp(Mission context = null) {
        //barrier = true;
        yield return new WaitForSecondsRealtime(2);
        
    }

    public override IEnumerator BarrierDown(Mission context = null) {
        //barrier = false;
        yield return new WaitForSecondsRealtime(2);
    }
    public override IEnumerator HandshakeIn(Mission context = null) {

        AgvInterface.main.AddWarningLightTrigger(this);
        frontConveyor.state = ConveyorSegment.ConveyorState.Forward;
        backConveyor.state = ConveyorSegment.ConveyorState.Forward;

        while (!frontObstacle.active) {
            yield return null;
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var swTotal = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 1000) {
            if (frontObstacle.active) {
                sw.Restart();
            }
            if (backObstacle.active) {
                backConveyor.state = ConveyorSegment.ConveyorState.Stop;
            }

            if (swTotal.ElapsedMilliseconds > 1000 * 30) {
                frontConveyor.state = ConveyorSegment.ConveyorState.Stop;
                backConveyor.state = ConveyorSegment.ConveyorState.Stop;
                yield return context.WaitForErrorResolve("Timeout in Handshake in. Load manual and continue.");
                break;
            }
            yield return null;
        }

        frontConveyor.state = ConveyorSegment.ConveyorState.Stop;
        backConveyor.state = ConveyorSegment.ConveyorState.Stop;
        AgvInterface.main.RemoveWarningLightTrigger(this);
    }




    public override IEnumerator HandshakeOut(Mission context = null) {
        AgvInterface.main.AddWarningLightTrigger(this);
        frontConveyor.state = ConveyorSegment.ConveyorState.Forward;
        backConveyor.state = ConveyorSegment.ConveyorState.Forward;

        while (!backObstacle.active) {
            yield return new WaitForEndOfFrame();
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var swTotal = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 2000) {
            if (backObstacle.active) {
                sw.Restart();
            }
            if (swTotal.ElapsedMilliseconds > 1000 * 30) {
                frontConveyor.state = ConveyorSegment.ConveyorState.Stop;
                backConveyor.state = ConveyorSegment.ConveyorState.Stop;
                yield return context.WaitForErrorResolve("Timeout in Handshake out. Release manual and continue.");
                break;
            }
            yield return null;
        }

        frontConveyor.state = ConveyorSegment.ConveyorState.Stop;
        backConveyor.state = ConveyorSegment.ConveyorState.Stop;
        AgvInterface.main.RemoveWarningLightTrigger(this);

    }

    public override void OnStop() {
        base.OnStop();
        frontConveyor.state = ConveyorSegment.ConveyorState.Stop;
        backConveyor.state = ConveyorSegment.ConveyorState.Stop;
        //barrier = false;
        AgvInterface.main.RemoveWarningLightTrigger(this);

    }
#endif
}
