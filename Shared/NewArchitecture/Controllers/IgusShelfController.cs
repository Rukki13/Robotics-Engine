using System;
using System.Collections.Generic;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class IgusShelfController : RobotController
{

    [Configurable]
    public LinearAxisDevice verticalAxis;
    [Configurable]
    public LinearAxisDevice horizontal1;
    [Configurable]
    public LinearAxisDevice horizontal2;

    public float lastHeight;
    public bool hasBox;

    [Configurable]
    public float extendLength;
    [Configurable]
    public float placeOffset;
    [Configurable]
    public float endPosition;

    [ExportFunction("Reference")]
    public void Reference() {

        Exception e1 = null;
        Exception e2 = null;
        Thread t1 = new Thread(delegate () {
            try {
                horizontal1.Reference();
            } catch (Exception e) {
                Debug.LogException(e);
                e1 = e;
            } finally {
            }
        });
        Thread t2 = new Thread(delegate () {

            try {
                horizontal2.Reference();
            } catch (Exception e) {
                Debug.LogException(e);
                e2 = e;
            } finally {
            }

        });

        t1.Start();
        t2.Start();

        try {
            Exception exception = null;
            while (true) {
                if (!t1.IsAlive && !t2.IsAlive) {
                    break;
                }
                if (e1 != null) {
                    Debug.LogError("Thread1 has exception");
                    exception = e1;
                    break;
                }
                if (e2 != null) {
                    Debug.LogError("Thread2 has exception");
                    exception = e2;
                    break;
                }
                Thread.Sleep(1);
            }
            if (exception != null) {
                throw exception;
            }
        } finally {
            try { t1.Abort(); } catch { }
            try { t2.Abort(); } catch { }
        }

        verticalAxis.Reference();

    }
    [ExportFunction("Pick")]
    public void Pick(float height) {
        if (hasBox) {
            Stow(lastHeight);
        }

        MoveVertical(height + placeOffset);
        MoveHorizontal(extendLength);
        hasBox = true;
        lastHeight = height;
        MoveVertical(height);
        MoveHorizontal(0);
        MoveVertical(endPosition);
    }
    [ExportFunction("Stow")]
    public void Stow(float height) {
        MoveVertical(height);
        MoveHorizontal(extendLength);
        MoveVertical(height + placeOffset);
        MoveHorizontal(0);
        hasBox = false;
    }




    [ExportFunction("MoveVertical")]
    public void MoveVertical(float target) {
        verticalAxis.MoveTo(target);
    }


    [ExportFunction("MoveHorizontal")]
    public void MoveHorizontal(float target) {

        Exception e1 = null;
        Exception e2 = null;
        Thread t1 = new Thread(delegate () {
            try {
                horizontal1.MoveTo(target);
            } catch (Exception e) {
                Debug.LogException(e);
                e1 = e;
            } finally {
            }
        });
        Thread t2 = new Thread(delegate () {

            try {
                horizontal2.MoveTo(target);
            } catch (Exception e) {
                Debug.LogException(e);
                e2 = e;
            } finally {
            }

        });

        t1.Start();
        t2.Start();

        try {
            Exception exception = null;
            while (true) {
                if (!t1.IsAlive && !t2.IsAlive) {
                    break;
                }
                if (e1 != null) {
                    Debug.LogError("Thread1 has exception");
                    exception = e1;
                    break;
                }
                if (e2 != null) {
                    Debug.LogError("Thread2 has exception");
                    exception = e2;
                    break;
                }
                Thread.Sleep(1);
            }
            if (exception != null) {
                throw exception;
            }
        } finally {
            try { t1.Abort(); } catch { }
            try { t2.Abort(); } catch { }
        }
    }





}
