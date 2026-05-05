using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class RobotConrigurationRoot : RobotBehaviour
{
    Dictionary<string, RobotObject> referenceLookup;
    [Realtime(Realtime.RealtimeLevel.Always)]
    public List<RobotError> errors = new List<RobotError>();
    [RealtimeControll("ClearErrors", ValueDisplayType.Default)]
    public bool clearErrors {
        set {
            if (value) {
                var _erros = errors.ToArray();
                for (int i = 0; i < _erros.Length; i++) {
                    _erros[i].Clear();
                }
            }
        }
    }
    [RealtimeControll("ClearErrorById", ValueDisplayType.Default)]
    public string clearErrorById {
        set {
            var _error = errors.FirstOrDefault(val => val.id == value);
            _error?.Clear();
        }
    }

    [Realtime(Realtime.RealtimeLevel.Always)]
    [RealtimeControll("Speed", ValueDisplayType.Slider)]
    public float speedMultiplier { get { return _speedMultiplier; } set { _speedMultiplier = Mathf.Clamp(value, 0.01f, 1); } }



    [SerializeField]
    [Persistent]
    private float _speedMultiplier = 1;

    public RobotConrigurationRoot()
    {
        initializationOrder = 1000;
    }
    public override void Initialize()
    {
        if(speedMultiplier == 0) {
            speedMultiplier = 1;
        }
        base.Initialize();
        if (ownership != Ownership.Local)
        {
            StopAllCoroutines();
            referenceLookup = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotObject>().ToDictionary(key => key.id, val => val);//todo make constant tracked dictionary in evnironment
            StartCoroutine(UpdateRealtimeInfo());
        }


    }

    IEnumerator UpdateRealtimeInfo()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.1f);
            if (EnvironmentManager.main.activeEnvironment != null)
            {


                yield return Cluster.main.GetRealtime(new EnvironmentInfo(EnvironmentManager.main.activeEnvironment), id, delegate (bool success, string serializedRealtime)
                {
                    if (success)
                    {
                        try
                        {
                            var serializedRealtimeComponents = ConfigurationUtillity.DeserializeConfigurationV2(serializedRealtime);


                            ConfigurationUtillity.InstantiateConfigurationV2(serializedRealtimeComponents, referenceLookup, true);
                        }
                        catch (Exception e)
                        {
                            Debug.LogException(e);
                        }
                    }
                });

                var allChildComponents = robotTransform.FindComponentsInChildren<RobotBehaviour>();
                for (int i = 0; i < allChildComponents.Length; i++)
                {
                    try
                    {
                        allChildComponents[i].OnReltimeUpdate();
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }
            }
        }
    }






}
