using System.Collections;
using System.Linq;
using UnityEngine;

public class LocalizationComponent : RobotDevice
{
    public ILocalizationDriver localizationDriver { get { return driver as ILocalizationDriver; } }
    [Persistent]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public string mapId;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Vector3 position;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Quaternion rotation;

    [RealtimeControll("Mapping", ValueDisplayType.Slider)]
    [Realtime(Realtime.RealtimeLevel.Always, 0.1f, ask = new string[] {"Stop mapping now?", "Override current map?" })]
    public bool enableMapping;
    private bool isMapping;

    RobotConrigurationRoot root;
    public override void Initialize() {
        base.Initialize();
        var map = FindObjectsByType<EnvironmentMap>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(val => val.id == mapId);
        if(map == null) {
            map = FindObjectOfType<EnvironmentMap>();
        }
        root = GetComponentInParent<RobotConrigurationRoot>();
        root.transform.parent = map.transform;

    }
    public void Update() {

        if (useBlend) {
            blendPosition1 = Vector3.Lerp(blendPosition1, blendPosition, Time.deltaTime * 10);
            blendRotation1 = Quaternion.Lerp(blendRotation1, blendRotation, Time.deltaTime * 10);
            if(float.IsNaN(blendRotation1.x) || float.IsNaN(blendRotation1.y) || float.IsNaN(blendRotation1.z) || float.IsNaN(blendRotation1.w)) {
                Debug.LogError("Rotation is nan");
                blendRotation1 = Quaternion.identity;
                blendRotation = Quaternion.identity; 
            }
            position = blendPosition1;
            rotation = blendRotation1;
        }

        root.transform.localPosition= position;
        root.transform.localRotation = rotation;

        if (enableMapping != isMapping) {
            isMapping = enableMapping;
            if (enableMapping) {
                StartMapping(FindObjectOfType<EnvironmentMap>());
            } else {
                StopMapping();
            }
        }
        if (DEBUG_StartMapping) {
            DEBUG_StartMapping = false;
        }
        if (DEBUG_StopMapping) {
            DEBUG_StopMapping = false;
        }
    }

    public override void OnReltimeUpdate() {
        base.OnReltimeUpdate();
        blendPosition = position;
        blendRotation = rotation;
        useBlend = true;
        
    }
    bool useBlend;
    Vector3 blendPosition;
    Quaternion blendRotation;
    Vector3 blendPosition1;
    Quaternion blendRotation1;

    public void StartMapping(EnvironmentMap map) {
        localizationDriver.StartMapping(map);

    }


    public void StopMapping() {
        localizationDriver.StopMapping();

    }

    public bool DEBUG_StartMapping;
    public bool DEBUG_StopMapping;

}

public interface ILocalizationDriver : IDriver {

    

    public void StartMapping(EnvironmentMap map);

    public void StopMapping();

}
