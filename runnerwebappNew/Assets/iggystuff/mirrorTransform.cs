using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class mirrorTransform : MonoBehaviour {

    public string name;
    public Transform target;
    public bool global;
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {
        if (target == null) {
            target = FindObjectsByType<RobotTransform>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).FirstOrDefault(val => val.name == name)?.transform;
            return;
        }
        if (global) {
            transform.position = transform.position;
            transform.rotation = transform.rotation;
        } else {
            transform.localPosition = transform.localPosition;
            transform.localRotation = transform.localRotation;
        }
    }
}
