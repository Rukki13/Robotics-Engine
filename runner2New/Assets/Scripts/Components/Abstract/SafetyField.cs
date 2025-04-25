using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public enum SafetyState {
    Wide,
    Narrow,
}
public abstract class SafetyField : MonoBehaviour
{
    public bool triggered;
    public bool warning;

}
