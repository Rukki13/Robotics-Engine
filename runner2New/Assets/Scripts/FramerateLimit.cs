using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FramerateLimit : MonoBehaviour
{ 
    public int targetFrameRate = 200;

    private void Start()
    {
//#if UNITY_SERVER && !UNITY_EDITOR
        Debug.Log($"VSync Count: {0} -- Target framerate: {targetFrameRate}");
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFrameRate;
//#endif
    }

    public void PrintFramerate()
    {
        Debug.Log(1.0f / Time.deltaTime);
    }
}
