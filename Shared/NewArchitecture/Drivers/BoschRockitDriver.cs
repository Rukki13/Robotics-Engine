using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoschRockitDriver : Driver , ILidarDriver {
    
    [field: SerializeField, Configurable] public List<LidarDevice> lidarComponents { get; set; }
    [Configurable]
    public List<LidarDevice> lidarComponents2;

}
