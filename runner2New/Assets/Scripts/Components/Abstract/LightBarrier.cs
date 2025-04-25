using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class LightBarrier : MonoBehaviour
{
    public enum ActivationType {
        normalyOpen,
        normalyClosed
    }
    public ActivationType activationType;
    public abstract bool active { get; }

}
