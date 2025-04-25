using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IOdometryReceiver 
{
    void SetOdometry(Vector2 pos, float rot, Vector2 linearVel, float angularVel);
}
