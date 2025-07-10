using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class AppStartup : MonoBehaviour
{


    public void Awake() {
        StartCoroutine(Initialize());


    }


    IEnumerator Initialize() {

        //Debug.Log("PlayerSettings.gcIncremental" + PlayerSettings.gcIncremental);
        //PlayerSettings.gcIncremental = true;
#if ROBOT

        yield return PlayerLoopActionManager.main.Initialize();
#endif
        yield return OwnerShipManager.main.Initialize();
        yield return UserAuth.main.Initialize();



#if UI
        yield return AgvClient.main.Initialize();
#endif
#if ROBOT
        yield return AgvServer.main.Initialize();

        yield return FileManager.main.Initialize();

        yield return PersistenceManager.main.Initialize();
#endif

        var _ = EnvironmentManager.main;
        yield return Cluster.main.Initialize();


        yield return EnvironmentManager.main.Initialize();


        if(UIComponentRealtimeControllManager.main != null) {
            yield return UIComponentRealtimeControllManager.main.Initialize();

        }
#if ROBOT

        yield return Cluster.main.node.StartAPIServer();
#endif

    }
}
