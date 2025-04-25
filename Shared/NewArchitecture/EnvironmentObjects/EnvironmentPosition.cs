using UnityEngine;

[EnvironmentObjectCreateMenuAttr("General/Position")]
public class EnvironmentPosition : EnvironmentObject {
    public EnvironmentPosition() {
        floored = true;
    }
    public void Update() {
        //transform.position = position;
        //transform.rotation = Quaternion.Euler(rotation);
    }
}