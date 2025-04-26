using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.RuntimeSceneSerialization;
using UnityEngine;
[ExecuteInEditMode]
public class StartupApp : MonoBehaviour
{
    public static StartupApp main;
    public string dataPath;



    private void Awake() {
        main = this;
        dataPath = Application.persistentDataPath + "/Data/";
        if (!Directory.Exists(dataPath)) {
            Directory.CreateDirectory(dataPath);
        }
    }
    // Start is called before the first frame update
    void Start()
    {

        if (Application.isPlaying) {
            StartCoroutine(StartupRoutine());

        }


    }

    IEnumerator StartupRoutine() {


        yield return AgvServer.main.Initialize();
        //ConfigurationManager.main.Initialize();
        ModuleManager.main.Initialize();

        yield return MissionManager.main.Initialize();
        yield return MapManager.main.Initialize();

        
    }
}
