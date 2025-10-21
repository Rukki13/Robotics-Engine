using System;
using System.Reactive.Joins;
using UnityEngine;

public class LocalizationComponent : RobotDevice
{
    public ILocalizationDriver localizationDriver { get { return driver as ILocalizationDriver; } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Vector3 position;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Quaternion rotation;

    [Persistent]
    public Transformation savedPosition;

    [RealtimeControll("Mapping", ValueDisplayType.Slider)]
    [Realtime(Realtime.RealtimeLevel.Always, 0.1f, ask = new string[] { "Stop mapping now?", "Override current map?" })]
    public bool enableMapping;
    private bool isMapping;

    [RealtimeControll("Import Map", ValueDisplayType.Default)]
    public Action importMap = null;

    [RealtimeControll("Start Import", ValueDisplayType.None)]
    public bool StartImport { set { _startImport = value; } }

    [RealtimeControll("Seed Transformation", ValueDisplayType.None)]
    public Transformation seedTransformation = Transformation.Nan;

    public RobotConrigurationRoot root;

    private bool _importMap = false;
    private bool _startImport = false;

    private bool useBlend;
    private Vector3 blendPosition;
    private Quaternion blendRotation;
    private Vector3 blendPosition1;
    private Quaternion blendRotation1;

    public override void Initialize()
    {
        base.Initialize();
        importMap = () => { _importMap = true; };

        root = GetComponentInParent<RobotConrigurationRoot>();

        var map = root.GetComponentInParent<EnvironmentMap>();
        if (map == null)
        {
            root.robotTransform.SetParent(FindAnyObjectByType<EnvironmentMap>().robotTransform);
        }
        if (localizationDriver == null)
        {
            Debug.LogError("No Localization Driver :(");
            return;
        }
        localizationDriver.SetSeedPosition(savedPosition);

        operationState = OperationState.Ready;
    }

    protected override void Update()
    {
        if (operationState != OperationState.Ready) { return; }
        if (useBlend)
        {
            blendPosition1 = Vector3.Lerp(blendPosition1, blendPosition, Time.deltaTime * 10);
            blendRotation1 = Quaternion.Lerp(blendRotation1, blendRotation, Time.deltaTime * 10);
            if (float.IsNaN(blendRotation1.x) || float.IsNaN(blendRotation1.y) || float.IsNaN(blendRotation1.z) || float.IsNaN(blendRotation1.w))
            {
                Debug.LogError("Rotation is nan");
                blendRotation1 = Quaternion.identity;
                blendRotation = Quaternion.identity;
            }
            position = blendPosition1;
            rotation = blendRotation1;
            root.robotTransform.localPosition = position;
            root.robotTransform.localRotation = rotation;
        }


        savedPosition = new Transformation(position, rotation.eulerAngles);
        if (enableMapping != isMapping)
        {
            isMapping = enableMapping;
            if (enableMapping)
            {
                StartMapping(FindAnyObjectByType<EnvironmentMap>());
            }
            else
            {
                StopMapping();
            }
        }

        // Map import begin
        if (_importMap)
        {
            _importMap = false;
            if (ownership == Ownership.Remote)
            {
                AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<bool>(id, nameof(StartImport), true)));
            }
            else
            {
                _startImport = true;
            }
        }

        if (_startImport)
        {
            _startImport = false;
            ImportMap(FindAnyObjectByType<EnvironmentMap>());
        }
        // Map import done

        if (!seedTransformation.IsNan())
        {
            //seedTransformation.position = root.GetComponentInParent<EnvironmentMap>().transform.InverseTransformPoint(seedTransformation.position);
            //seedTransformation.rotation = root.GetComponentInParent<EnvironmentMap>().transform.InverseTransformDirection(seedTransformation.rotation);
            localizationDriver.SetSeedPosition(seedTransformation);
            seedTransformation = Transformation.Nan;
        }


        if (DEBUG_StartMapping)
        {
            DEBUG_StartMapping = false;
        }
        if (DEBUG_StopMapping)
        {
            DEBUG_StopMapping = false;
        }
    }

    public override void OnReltimeUpdate()
    {
        base.OnReltimeUpdate();
        blendPosition = position;
        blendRotation = rotation;
        useBlend = true;

    }

    public void ImportMap(EnvironmentMap map)
    {
        localizationDriver.ImportCurrentMap(map);
    }

    public void StartMapping(EnvironmentMap map)
    {
        localizationDriver.StartMapping(map);
    }

    public void StopMapping()
    {
        localizationDriver.StopMapping();
    }

    public bool DEBUG_StartMapping;
    public bool DEBUG_StopMapping;

    public void OnTransformHandleChange(RobotTransformHandle handle)
    {

        AgvClient.main.StartCoroutine(AgvClient.main.RealtimeCommand(new RealtimeControllCommand<Transformation>(id, nameof(seedTransformation), new Transformation(handle.transformHandleModel.transform.position, handle.transformHandleModel.transform.rotation.eulerAngles))));
    }

}

public interface ILocalizationDriver : IDriver
{
    public void ImportCurrentMap(EnvironmentMap map);

    public void StartMapping(EnvironmentMap map);

    public void StopMapping();

    public void SetSeedPosition(Transformation seedTransformation);

}
