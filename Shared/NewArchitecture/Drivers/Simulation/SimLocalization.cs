using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static RobotEnvironment;

public class SimLocalization : Driver, ILocalizationDriver {
    [Configurable]
    public LocalizationComponent localizationDevice;
    [Configurable]
    public string localizationTransformId;
    public Transform localizationTransform;
    [Configurable]
    public SimLidar simLidarFront;
    [Configurable]
    public SimLidar simLidarBack;
    public Vector2 mappingOrigin;
    public void StartMapping(EnvironmentMap map) {
        StartCoroutine(MappingRoutine(map));
    }

    bool stopMapping;
    public Vector3 lastMappingPos;
    public float mappingDistanceInterval = 0.1f;
    List<Vector2> mappingPoints;

    public Texture2D recordedMap;
    IEnumerator MappingRoutine(EnvironmentMap map) {
        mappingOrigin =  localizationTransform.parent.position.AsVector2();
        mappingPoints = new List<Vector2>();
        lastMappingPos = Vector3.one * 1000000;
        stopMapping = false;
        while (!stopMapping) {
            if((lastMappingPos - localizationTransform.position).magnitude > mappingDistanceInterval) {
                lastMappingPos = localizationTransform.position;
                mappingPoints.AddRange(simLidarFront.worldHits.Select(val => val.AsVector2()).ToList());
                mappingPoints.AddRange(simLidarBack.worldHits.Select(val => val.AsVector2()).ToList());

            }
            yield return null;
        }
        for (int i = 0; i < mappingPoints.Count; i++) {
            mappingPoints[i] = mappingPoints[i];
        }

        Rect mapRect = Rect.MinMaxRect(mappingPoints.Select(val => val.x).Min(), mappingPoints.Select(val => val.y).Min(),
                                       mappingPoints.Select(val => val.x).Max(), mappingPoints.Select(val => val.y).Max());

        recordedMap = new Texture2D(Mathf.RoundToInt(mapRect.width / 0.05f ) + 1, Mathf.RoundToInt(mapRect.height / 0.05f) + 1);
        recordedMap.filterMode = FilterMode.Point;
        recordedMap.anisoLevel = 1;
        recordedMap.SetPixels(new Color[recordedMap.width * recordedMap.height].Select(val => Color.black).ToArray());
        for (int i = 0; i < mappingPoints.Count; i++) {
            Vector2Int point = new Vector2Int(Mathf.FloorToInt((mappingPoints[i].x - mapRect.xMin) / 0.05f), Mathf.FloorToInt((mappingPoints[i].y - mapRect.yMin) / 0.05f));
            recordedMap.SetPixel(point.x, point.y, Color.white);
        }
        recordedMap.Apply();



        map.mapOrigin = mappingOrigin - mapRect.position;
        map.mapTexture = recordedMap;
        map.size = mapRect.size;
        map.Initialize();

        EnvironmentManager.main.activeEnvironment.Commit(new EnvironmentCommit(new List<RobotObject>() { map.GetComponent<RobotTransform>(), map }, new List<string>(), OwnerShipManager.OwnershipId), delegate (EnvironmentCommit commit, bool success) {
            Debug.Log("DEBUG commit " + (success ? "success" : "fail"));
        });
    }

    public void StopMapping() {
        stopMapping = true;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public override void Initialize() {
        base.Initialize();
        localizationTransform = GameObject.Find(localizationTransformId).transform;
        operationState = OperationState.Ready;
    }

    // Update is called once per frame
    protected override void Update()
    {
#if ROBOT
        if (operationState != OperationState.Ready) { return; }

        localizationDevice.position = localizationTransform.localPosition;
        localizationDevice.rotation = localizationTransform.localRotation;



#endif
    }

    public void SetSeedPosition(Transformation transformation) {
        localizationTransform.localPosition = transformation.translation;
        localizationTransform.localRotation = Quaternion.Euler(transformation.rotation);
    }

    void ILocalizationDriver.ImportCurrentMap(EnvironmentMap map)
    {
        throw new System.NotImplementedException();
    }

    void ILocalizationDriver.StartMapping(EnvironmentMap map)
    {
        throw new System.NotImplementedException();
    }

    void ILocalizationDriver.StopMapping()
    {
        throw new System.NotImplementedException();
    }

    void ILocalizationDriver.SetSeedPosition(Transformation seedTransformation)
    {
        throw new System.NotImplementedException();
    }
}
