using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class LifterController : MonoBehaviour
{

   public static LifterController main;
   public float target;
   public bool move;
   public bool reference;



   //// Start is called before the first frame update
   //void Start()
   //{
   //    main = this;
   //    MachineConnection.main.ConnectToTruIO();
   //}
   //
   //// Update is called once per frame
   //void Update()
   //{
   //    if (move) {
   //        move = false;
   //        MachineConnection.main.PositionMove(target);
   //    }
   //    if (reference) {
   //        reference = false;
   //        StartCoroutine(MachineConnection.main.Reference());
   //    }
   //}
   //
   //
   //
   public virtual IEnumerator MoveToPosition(float goal) {
        yield return new WaitForEndOfFrame();
       //goal *= 1000000;
       ////goal = Mathf.Clamp(goal, 0, 600000);
       //MachineConnection.main.PositionMove(goal);
       //yield return new WaitForSecondsRealtime(1);
       //
       //while(!RobotIsFree()) {
       //    yield return new WaitForEndOfFrame();
       //}
   
   }
   public virtual bool RobotIsFree() {
        throw new NotImplementedException();
       //if (MachineConnection.main.currentRequestPosition != null) {
       //    if (!MachineConnection.main.currentRequestPosition.isDone) {
       //        if (!MachineConnection.main.currentRequestPosition.aborted) {
       //            return false;
       //        }
       //    }
       //}
       //return true;
   
   }

   

}
