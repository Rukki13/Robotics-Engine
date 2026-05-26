using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TruOS.Shared;
using UnityEditor;
using UnityEngine;

[ExecuteInEditMode]
public class ConfigurationManager : MonoBehaviour
{
    public static ConfigurationManager main;
    public Transform configuration;

    List<SerializedComponent> deserializedv2;

    public RobotObject instanceV2;

    public bool useEditorInstance;

    private void Awake()
    {
        configuration?.gameObject.SetActive(false);
        main = this;
    }

    void SetParentRecursive(RobotTransform parent)
    {
        for (int i = 0; i < parent.transform.childCount; i++)
        {
            var currentChild = parent.transform.GetChild(i).GetComponent<RobotTransform>();
            currentChild.parent = parent;
            SetParentRecursive(currentChild);
        }
    }

    public void Serialize()
    {
        //var transforms = configuration.GetComponentsInChildren<RobotTransform>();
        //for (int i = 0; i < transforms.Length; i++) {
        //    transforms[i].parent = transforms[i].transform.parent?.GetComponent<RobotTransform>();
        //}
        SetParentRecursive(configuration.GetComponent<RobotTransform>());
        //serialized = ConfigurationUtillity.SerializeConfiguration(configuration, typeof(Configurable), out serializedConfiguration);
        string serialized = ConfigurationUtillity.ToJson(ConfigurationUtillity.SerializeConfigurationV2(configuration.GetComponent<RobotTransform>(), typeof(Configurable)), typeof(Configurable));
        File.WriteAllText(Application.dataPath + "/testConfig.json", serialized);
    }

    public void Deserialize()
    {
        deserializedv2 = ConfigurationUtillity.DeserializeConfigurationV2(File.ReadAllText(Application.dataPath + "/testConfig.json"));
    }

    public void Instantiate()
    {
        if (instanceV2 != null)
        {
            if (Application.isPlaying)
            {
                Destroy(instanceV2.gameObject);
            }
            else
            {
                DestroyImmediate(instanceV2.gameObject);
            }
        }
        instanceV2 = ConfigurationUtillity.InstantiateConfigurationV2(deserializedv2, new Dictionary<string, RobotObject>());
#if UNITY_EDITOR
        SetExpandedRecursive(instanceV2.gameObject.GetInstanceID(), true);
#endif
    }

    public void Unload()
    {
        if (instanceV2 != null)
        {
            if (Application.isPlaying)
            {
                Destroy(instanceV2.gameObject);
            }
            else
            {
                DestroyImmediate(instanceV2.gameObject);
            }
        }
        instanceV2 = null;
    }

    public IEnumerator InstantiateOrOverride()
    {

        if (Application.isPlaying && Application.isEditor && useEditorInstance)
        {
            var transforms = configuration.GetComponentsInChildren<RobotTransform>();
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].parent = transforms[i].transform.parent?.GetComponent<RobotTransform>();
            }
            instanceV2 = configuration.GetComponent<RobotConrigurationRoot>();
            instanceV2.gameObject.SetActive(true);
            configuration.GetComponentsInChildren<RobotObject>();
            if (instanceV2.transform.parent == null)
            {
                instanceV2.transform.parent = EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>().transform;
            }
            var existingRoots = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotConrigurationRoot>();
            var existingRoot = existingRoots.FirstOrDefault(val => val.OwnerId == OwnerShipManager.OwnershipId);
            DeleteNonexistent(instanceV2.GetComponentsInChildren<RobotObject>().Select(val => val.Id).ToList(), existingRoot);
        }
        else
        {
            DateTime lastLoad = DateTime.MinValue;
            if (File.Exists(Application.dataPath + "/lastLoad.json"))
            {
                lastLoad = new DateTime(long.Parse(File.ReadAllText(Application.dataPath + "/lastLoad.json")));
            }

            DateTime lastWrite = File.GetLastWriteTime(Application.dataPath + "/testConfig.json");

            bool import = lastWrite > lastLoad;

            import |= EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotConrigurationRoot>().Where(val => val.Ownership == Ownership.Local).Count() == 0;

            if (import)
            {
                Debug.Log("Load Configuration");
                deserializedv2 = ConfigurationUtillity.DeserializeConfigurationV2(File.ReadAllText(Application.dataPath + "/testConfig.json"));
                var roots = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotConrigurationRoot>();
                var configRoot = roots.FirstOrDefault(val => val.OwnerId == OwnerShipManager.OwnershipId);
                DeleteNonexistent(deserializedv2.Select(val => val.id).ToList(), configRoot);
                Dictionary<string, RobotObject> referenceLookup = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotObject>().ToDictionary(key => key.Id, val => val);

                instanceV2 = ConfigurationUtillity.InstantiateConfigurationV2(deserializedv2, referenceLookup);


                if (instanceV2.transform.parent == null)
                {
                    instanceV2.transform.parent = EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>().transform;
                    instanceV2.GetComponent<RobotTransform>().parent = EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>().GetComponent<RobotTransform>();
                }


                var components = instanceV2.GetComponentsInChildren<RobotObject>();
                for (int i = 0; i < components.Length; i++)
                {
                    components[i].OwnerId = OwnerShipManager.OwnershipId;
                    components[i].SetDirty();
                }
                File.WriteAllText(Application.dataPath + "/lastLoad.json", lastWrite.Ticks.ToString());
            }
            else
            {
                Debug.Log("Configuration already loaded");
            }

        }
        yield return null;

    }

    void GatherComponentsExceptEnvObjects(Transform current, List<RobotObject> result)
    {
        if (current.GetComponent<EnvironmentObject>() == null)
        {
            result.AddRange(current.GetComponents<RobotObject>());
            for (int i = 0; i < current.childCount; i++)
            {
                GatherComponentsExceptEnvObjects(current.GetChild(i), result);
            }
        }
    }

    void DeleteNonexistent(List<string> configIds, RobotConrigurationRoot root)
    {
        if (root == null)
        {
            return;
        }
        List<RobotObject> deleted = new List<RobotObject>();
        if (root != null)
        {

            List<RobotObject> componentsInWorld = new List<RobotObject>();
            GatherComponentsExceptEnvObjects(root.transform, componentsInWorld);

            for (int i = 0; i < componentsInWorld.Count; i++)
            {
                var component = componentsInWorld[i];
                if (!configIds.Contains(component.Id))
                {
                    if (!deleted.Contains(component))
                    {
                        deleted.Add(component);
                    }
                    if (component.GetType() == typeof(RobotTransform))
                    {
                        var childComponents = component.GetComponentsInChildren<RobotObject>();
                        for (int j = 0; j < childComponents.Length; j++)
                        {
                            var childComponent = childComponents[j];
                            if (!deleted.Contains(childComponent))
                            {
                                deleted.Add(childComponent);
                            }
                        }
                    }

                }
            }
        }
        if (deleted.Count > 0)
        {
            Debug.Log("Destroy ConfigObjects: \n" + string.Join(",\n", deleted.Select(val => val.Name + " " + val.GetType().Name + " " + val.Id)));
            List<string> deletedIds = deleted.Select(val => val.Id).ToList();
            for (int i = 0; i < deleted.Count; i++)
            {
                if (deleted[i] != null)
                {
                    if (deleted[i].GetType() == typeof(RobotTransform))
                    {
                        deleted[i].transform.parent = null;
                        Destroy(deleted[i].gameObject);
                    }
                    else
                    {
                        Destroy(deleted[i]);
                    }
                }
            }
            EnvironmentManager.main.activeEnvironment.Commit(new RobotEnvironment.EnvironmentCommit(new List<RobotObject>(), deletedIds, OwnerShipManager.OwnershipId), null);
        }
    }



#if UNITY_EDITOR

    private static object[] m_ParametersExpand = new object[] { null, true };
    private static object[] m_ParametersCollapse = new object[] { null, false };
    private static System.Type m_SceneHierarchyWindowType = null;
    private static System.Type SceneHierarchyWindowType
    {
        get
        {
            if (m_SceneHierarchyWindowType == null)
            {
                var assembly = typeof(EditorWindow).Assembly;
                m_SceneHierarchyWindowType = assembly.GetType("UnityEditor.SceneHierarchyWindow");
            }
            return m_SceneHierarchyWindowType;
        }
    }
    private static MethodInfo m_SetExpandedRecursive = null;
    private static MethodInfo SetExpandedRecursiveImpl
    {
        get
        {
            if (m_SetExpandedRecursive == null)
                m_SetExpandedRecursive = m_SceneHierarchyWindowType.GetMethod("SetExpandedRecursive");
            return m_SetExpandedRecursive;
        }
    }
    public static void SetExpandedRecursive(int aInstanceID, bool aExpand)
    {
        var hierachyWindow = EditorWindow.GetWindow(SceneHierarchyWindowType);
        if (aExpand)
        {
            m_ParametersExpand[0] = aInstanceID;
            SetExpandedRecursiveImpl.Invoke(hierachyWindow, m_ParametersExpand);
        }
        else
        {
            m_ParametersCollapse[0] = aInstanceID;
            SetExpandedRecursiveImpl.Invoke(hierachyWindow, m_ParametersCollapse);
        }
    }
#endif


}
