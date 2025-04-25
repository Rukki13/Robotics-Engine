using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CommandLink :Attribute {
    public Type type;
    public CommandLink(Type type) {
        this.type = type;
    }
}
public class MissionUI : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
