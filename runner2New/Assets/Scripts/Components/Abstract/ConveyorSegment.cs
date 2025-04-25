using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class ConveyorSegment : MonoBehaviour
{
    public enum ConveyorState { Stop, Forward, Backward };    
    public ConveyorState state;

}
