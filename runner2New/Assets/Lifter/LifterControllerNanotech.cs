using System.Collections;
using System.Threading;
using UnityEngine;

namespace Nanotec
{
    public class LifterControllerNanotech : LifterController
    {
        public NanoTecMotorConmands nanotechMotor;
        public float scale;
        public Vector2 minMax;
        public bool DEBUG_reference;
        public bool DEBUG_gotoPosition;
        public float DEBUG_targetPosition;

        public bool DEBUG_VelocityMove;
        public float DEBUG_targetVelocity;

        public float currentPosition;

        private void Start()
        {
#if UNITY_EDITOR
#else
        nanotechMotor.StartReference();
#endif
        }

        Thread t;
        Thread t2;
        Thread t3;
        Thread velocityMoveThread;
        private void Update()
        {
            if (DEBUG_reference)
            {
                DEBUG_reference = false;
                t?.Abort();
                t = new Thread(Debugasdf);
                t.Start();
            }
            if (DEBUG_gotoPosition)
            {
                DEBUG_gotoPosition = false;
                t2?.Abort();
                t2 = new Thread(MoveToPositionDebug);
                t2.Start();
            }
            if (DEBUG_StartVelocity)
            {
                DEBUG_StartVelocity = false;
                t3?.Abort();
                t3 = new Thread(KJOHjb);
                t3.Start();
            }


            if (DEBUG_VelocityMove && velocityMoveThread == null)
            {
                velocityMoveThread = new Thread(VelocityMoveThread);
                velocityMoveThread.Start();
            }


        }

        public bool DEBUG_StartVelocity;
        public float DEBUG_Velocity;
        public void VelocityMoveThread()
        {
            try
            {
                nanotechMotor.InitialStateMachine();
                nanotechMotor.SetOperationalMode(OperationalMode.ProfileVelocity);
                while (DEBUG_VelocityMove)
                {
                    nanotechMotor.SetTargetVelocity((int)(DEBUG_targetVelocity * scale));
                }
                nanotechMotor.SetTargetVelocity(0);
            }
            catch
            {
                nanotechMotor.SetTargetVelocity(0);
            }
            velocityMoveThread = null;
        }


        public void Debugasdf()
        {
            Debug.Log(nanotechMotor.MotorReady());
            nanotechMotor.InitialStateMachine();
            nanotechMotor.StartReference();
        }

        public void KJOHjb()
        {
            Debug.Log(nanotechMotor.GetCurrentPosition());


        }

        public void MoveToPositionDebug()
        {
            float goal = DEBUG_targetPosition;
            currentPosition = nanotechMotor.GetCurrentPosition();
            Debug.Log("Referenced:" + nanotechMotor.IsReferenced());

            if (!nanotechMotor.IsReferenced())
            {
                while (!nanotechMotor.IsReferenced())
                {
                    Debug.Log("Referencing..");
                }
                nanotechMotor.StartReference();
            }
            Debug.Log("CurrentPosition " + currentPosition);
            nanotechMotor.SetProfileVelocity((uint)(DEBUG_targetVelocity * scale));
            goal = Mathf.Clamp(goal, minMax.x, minMax.y);
            nanotechMotor.StartPositionMove((int)(goal * scale));
            while (!nanotechMotor.IsPositionMoveFinished())
            {
                currentPosition = nanotechMotor.GetCurrentPosition();
                Debug.Log("CurrentPosition " + currentPosition);

            }
            currentPosition = nanotechMotor.GetCurrentPosition();
            Debug.Log("PositionMove finished " + currentPosition);

        }


        public override IEnumerator MoveToPosition(float goal)
        {
            nanotechMotor.SetProfileVelocity((uint)(DEBUG_targetVelocity * scale));
            goal = Mathf.Clamp(goal, minMax.x, minMax.y);
            nanotechMotor.StartPositionMove((int)(goal * scale), true);
            Debug.Log("CheckPositionMove");
            yield return new WaitForSeconds(0.5f);
            Debug.Log("CheckPositionMove");
            while (!nanotechMotor.IsPositionMoveFinished())
            {
                yield return new WaitForSeconds(0.5f);
            }
            Debug.Log("CheckPositionMove Finised");
        }



        private void OnApplicationQuit()
        {
            t?.Abort();
            t3?.Abort();
            t2?.Abort();
            velocityMoveThread?.Abort();
        }
    }
}