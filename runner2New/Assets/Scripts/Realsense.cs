using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Realsense : MonoBehaviour {
    public Texture depth;
    public Texture color;
    public Texture _depth { get { return depth; } set { depth = value; } }
    public Texture _color { get { return color; } set { color = value;  } }

}
