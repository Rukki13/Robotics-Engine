using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
[ExecuteInEditMode]
public class ConfigurationManager : MonoBehaviour
{
    public static ConfigurationManager main;
    public Transform configuration;
    public bool serialize;
    public bool deserialize;
    public bool instantiate;
    public SerializedTransform serializedConfiguration;

    //public string serialized;

    public SerializedTransform deserialized;

    public List<SerializedComponent> deserializedv2;

    public Transform instance;
    public RobotComponent instanceV2;

    public bool useEditorInstance;

    private void Awake() {
        configuration?.gameObject.SetActive(false);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        main = this;
        if (serialize) {
            serialize = false;
            var transforms = configuration.GetComponentsInChildren<RobotTransform>();
            for (int i = 0; i < transforms.Length; i++) {
                transforms[i].parent = transforms[i].transform.parent?.GetComponent<RobotTransform>();
            }
            //serialized = ConfigurationUtillity.SerializeConfiguration(configuration, typeof(Configurable), out serializedConfiguration);
            string serialized = ConfigurationUtillity.ToJson(ConfigurationUtillity.SerializeConfigurationV2(configuration.GetComponent<RobotTransform>(), typeof(Configurable)), typeof(Configurable));
            File.WriteAllText(Application.dataPath + "/testConfig.json", serialized);
        }
        if (deserialize) {
            deserialize = false;
            deserializedv2 = ConfigurationUtillity.DeserializeConfigurationV2(File.ReadAllText(Application.dataPath + "/testConfig.json"));
        }
        if (instantiate) {
            instantiate = false;
            if(instance != null) {
                if (Application.isPlaying) {
                    Destroy(instance.gameObject);
                } else {
                    DestroyImmediate(instance.gameObject);
                }
            }


            instanceV2 = ConfigurationUtillity.InstantiateConfigurationV2(deserializedv2, new Dictionary<string, RobotComponent>());
            //instance = deserialized.Instantiate(null);
#if UNITY_EDITOR
            SetExpandedRecursive(instanceV2.gameObject.GetInstanceID(), true);

            //if (Application.isPlaying) {
            //    ConfigurationUtillity.InitializeComponents(instance);
            //}
#endif
        }
    }


    public void Unload() {
        if (instance != null) {
            if (Application.isPlaying) {
                Destroy(instance.gameObject);
            } else {
                DestroyImmediate(instance.gameObject);
            }
        }
        instance = null;
    }

    public void InstantiateOrOverride() {


        //Unload();
        //foreach (var item in EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotConrigurationRoot>().Where(val => val.ownership == Ownership.Local)) {
        //    Destroy(item.gameObject);
        //}



        if (Application.isPlaying && Application.isEditor && useEditorInstance) {
            var transforms = configuration.GetComponentsInChildren<RobotTransform>();
            for (int i = 0; i < transforms.Length; i++) {
                transforms[i].parent = transforms[i].transform.parent?.GetComponent<RobotTransform>();
            }
            instanceV2 = configuration.GetComponent<RobotConrigurationRoot>();
            instanceV2.gameObject.SetActive(true);
            configuration.GetComponentsInChildren<RobotComponent>();
            if (instanceV2.transform.parent == null) {
                instanceV2.transform.parent = EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>().transform;
            }
            var existingRoots = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotConrigurationRoot>();
            var existingRoot = existingRoots.FirstOrDefault(val => val.ownerId == OwnerShipManager.OwnershipId);

            //DeleteNonexistent(new List<string>(), existingRoot);
        } else {
            deserializedv2 = ConfigurationUtillity.DeserializeConfigurationV2(File.ReadAllText(Application.dataPath + "/testConfig.json"));
            var roots = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotConrigurationRoot>();
            var configRoot = roots.FirstOrDefault(val => val.ownerId == OwnerShipManager.OwnershipId);
            //DeleteNonexistent(deserializedv2.Select(val => val.id).ToList(), configRoot);
            Dictionary<string, RobotComponent> referenceLookup = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotComponent>().ToDictionary(key => key.id, val => val);

            instanceV2 = ConfigurationUtillity.InstantiateConfigurationV2(deserializedv2, referenceLookup);
        }

        if(instanceV2.transform.parent == null) {
            instanceV2.transform.parent = EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>().transform;
        }
        //deserialized = ConfigurationUtillity.DeserializeConfiguration(serialized);
        //instance = deserialized.Instantiate(EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>().transform);
        var components = instanceV2.GetComponentsInChildren<RobotComponent>();
        for (int i = 0; i < components.Length; i++) {
            components[i].ownerId = OwnerShipManager.OwnershipId;
            components[i].SetDirty();
        }
    }


    void DeleteNonexistent(List<string> existing, RobotConrigurationRoot root) {
        if(root == null) {
            return;
        }
        List<RobotComponent> deleted = new List<RobotComponent>();
        if (root != null) {
            var configobjects = root.GetComponentsInChildren<RobotComponent>().ToArray();
            for (int i = 0; i < configobjects.Length; i++) {
                var component = configobjects[i];
                if (deserializedv2.FirstOrDefault(val => val.id == component.id) == null) {
                    if (!deleted.Contains(component)) {
                        deleted.Add(component);
                    }
                    if (component.GetType() == typeof(RobotTransform)) {
                        var childComponents = component.GetComponentsInChildren<RobotComponent>();
                        for (int j = 0; j < childComponents.Length; j++) {
                            var childComponent = childComponents[j];
                            if (!deleted.Contains(childComponent)) {
                                deleted.Add(childComponent);
                            }
                        }
                    }

                }
            }
        }
        if (deleted.Count > 0) {
            Debug.Log("Destroy ConfigObjects: \n" + string.Join(",\n", deleted.Select(val => val.name + " " + val.GetType().Name + " " + val.id)));
            List<string> deletedIds = deleted.Select(val => val.id).ToList();
            for (int i = 0; i < deleted.Count; i++) {
                if (deleted[i] != null) {
                    if (deleted[i].GetType() == typeof(RobotTransform)) {
                        Destroy(deleted[i].gameObject);
                    } else {
                        Destroy(deleted[i]);
                    }
                }
            }

            EnvironmentManager.main.activeEnvironment.Commit(new RobotEnvironment.EnvironmentCommit(new List<RobotComponent>(), deletedIds, OwnerShipManager.OwnershipId), null);
        }
    }




#if UNITY_EDITOR

    private static object[] m_ParametersExpand = new object[] { null, true };
    private static object[] m_ParametersCollapse = new object[] { null, false };
    private static System.Type m_SceneHierarchyWindowType = null;
    private static System.Type SceneHierarchyWindowType {
        get {
            if (m_SceneHierarchyWindowType == null) {
                var assembly = typeof(EditorWindow).Assembly;
                m_SceneHierarchyWindowType = assembly.GetType("UnityEditor.SceneHierarchyWindow");
            }
            return m_SceneHierarchyWindowType;
        }
    }
    private static MethodInfo m_SetExpandedRecursive = null;
    private static MethodInfo SetExpandedRecursiveImpl {
        get {
            if (m_SetExpandedRecursive == null)
                m_SetExpandedRecursive = m_SceneHierarchyWindowType.GetMethod("SetExpandedRecursive");
            return m_SetExpandedRecursive;
        }
    }
    public static void SetExpandedRecursive(int aInstanceID, bool aExpand) {
        var hierachyWindow = EditorWindow.GetWindow(SceneHierarchyWindowType);
        if (aExpand) {
            m_ParametersExpand[0] = aInstanceID;
            SetExpandedRecursiveImpl.Invoke(hierachyWindow, m_ParametersExpand);
        } else {
            m_ParametersCollapse[0] = aInstanceID;
            SetExpandedRecursiveImpl.Invoke(hierachyWindow, m_ParametersCollapse);
        }
    }
#endif


}
