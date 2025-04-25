using RosMessageTypes.InnokBackend;
using System.Collections;
using System.Collections.Generic;
using Unity.RuntimeSceneSerialization;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Networking.UnityWebRequest;
using Newtonsoft.Json;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Reflection;

[ExecuteInEditMode]
public class TestSerialization : MonoBehaviour
{

    public bool serialize;
    public bool deserialize;
    public GameObject testObj;
    public string json;
    public GameObject result;
    public bool doOverride;
    SerializationMetadata asdf = new SerializationMetadata();



    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
                if(serialize) {
                    serialize = false;
                    asdf = new SerializationMetadata();
                    asdf.AddToMetadataRecursively(testObj);
        
                    json =
        
                         Unity.RuntimeSceneSerialization.SceneSerialization.ToJson(testObj, asdf);
        
        
                    //for (int i = 0; i < SceneManager.sceneCount; i++) {
                    //    var scene = SceneManager.GetSceneAt(i);
                    //    if(scene.name == "TestConfigScene") {
                    //        json = SceneSerialization.SerializeScene(scene);
                    //    }
                    //}
                }
                if (deserialize) {
                    deserialize = false;
                    string sceneJson = @"{
            ""m_FormatVersion"": 2,
            ""m_RootGameObjects"": [ 
                " + json +
        @"  ],
            ""m_RenderSettings"": null
        }";
                    var s = SceneSerialization.ImportScene(sceneJson) ;
                    result =  s.GetSceneObject(0) as GameObject;
        
        
        
                }
                if (doOverride) {
                    doOverride = false;
                    SceneSerialization.FromJsonOverride(json, ref result, asdf);
                }

             //if (serialize) {
             //    serialize = false;
             //    string json = JsonConvert.SerializeObject(people, Formatting.Indented,
             //new JsonSerializerSettings { PreserveReferencesHandling = PreserveReferencesHandling.Objects });
             //}

        if (serialize) {
            serialize = false;

            ObjectSerializer.SerializeGameObject(testObj, Application.dataPath + "/" + testObj.name + ".cfg");

            result = ObjectSerializer.DeserializeGameObject(Application.dataPath + "/" + testObj.name + ".cfg");
            ObjectSerializer.ResolveReferences();
        }
    }

  

    public class GameObjectSerialized {
        public string name;
        public List<GameObjectSerialized> children = new List<GameObjectSerialized>();
        public Vector3 localPosition;
        public Quaternion localRotation;
        
        public GameObjectSerialized(GameObject go) {
            name = go.name;
            localPosition = go.transform.localPosition;
            localRotation = go.transform.localRotation;
            for (int i = 0; i < go.transform.childCount; i++) {
                children.Add(new GameObjectSerialized(go.transform.GetChild(i).gameObject));
            }
        }

    }
}


