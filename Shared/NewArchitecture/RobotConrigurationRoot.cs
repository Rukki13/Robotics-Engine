using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RobotConrigurationRoot : RobotBehaviour
{
    Dictionary<string, RobotObject> referenceLookup;






    public RobotConrigurationRoot()
    {
        initializationOrder = 1000;
    }
    public override void Initialize()
    {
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
