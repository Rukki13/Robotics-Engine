using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AMRVis : MonoBehaviour
{
    public AgvModuleRealtimeInfo realtimeInfo;
    public Transform footprint;

    

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        footprint.localPosition = realtimeInfo.footprintRect.center.AsVector3() - realtimeInfo.footprintRect.size.AsVector3() * 0.5f + new Vector3(0, footprint.localPosition.y, 0);
        footprint.localScale = realtimeInfo.footprintRect.size.AsVector3() + new Vector3(0, footprint.localScale.y, 0);
    }
}
