using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
[ExecuteInEditMode]
public class ConfigurationTest : MonoBehaviour
{
    public static ConfigurationTest main;
    public Transform configuration;
    public bool serialize;
    public bool deserialize;
    public bool instantiate;
    public SerializedTransform serializedConfiguration;

    public string serialized;

    public SerializedTransform deserialized;

    public Transform instance;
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
            serialized = ConfigurationUtillity.SerializeConfiguration(configuration, typeof(Configurable), out serializedConfiguration);
        }
        if (deserialize) {
            deserialize = false;
            deserialized = ConfigurationUtillity.DeserializeConfiguration(serialized);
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
            instance = deserialized.Instantiate(null);
#if UNITY_EDITOR
            SetExpandedRecursive(instance.gameObject.GetInstanceID(), true);

            if (Application.isPlaying) {
                ConfigurationUtillity.InitializeComponents(instance);
            }
#endif
        }
    }


    public void Instantiate() {
        deserialized = ConfigurationUtillity.DeserializeConfiguration(serialized);
        if (instance != null) {
            if (Application.isPlaying) {
                Destroy(instance.gameObject);
            } else {
                DestroyImmediate(instance.gameObject);
            }
        }
        instance = deserialized.Instantiate(null);

#if UNITY_EDITOR
        SetExpandedRecursive(instance.gameObject.GetInstanceID(), true);
        var components = instance.GetComponentsInChildren<RobotComponent>();
        for (int i = 0; i < components.Length; i++) {
            components[i].ownerId = OwnerShipManager.OwnershipId;
        }
        if (Application.isPlaying) {
            ConfigurationUtillity.InitializeComponents(instance);
        }
#endif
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
