using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(ConfigurationManager))]
public class ConfigurationManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ConfigurationManager manager = (ConfigurationManager)target;

        GUILayout.BeginHorizontal();
        if(GUILayout.Button("Serialize"))
        {
            manager.Serialize();
            Debug.Log("Serialized");
        }
        if(GUILayout.Button("Deserialize"))
        {
            manager.Deserialize();
            Debug.Log("Deserialized");
        }
        if(GUILayout.Button("Instantiate"))
        {
            manager.Instantiate();
            Debug.Log("Instantiated");
        }
        GUILayout.EndHorizontal();
    }
}
