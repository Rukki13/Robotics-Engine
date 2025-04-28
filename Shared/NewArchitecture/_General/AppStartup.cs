using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AppStartup : MonoBehaviour
{


    public void Awake() {
        StartCoroutine(Initialize());


    }


    IEnumerator Initialize() {
        yield return OwnerShipManager.main.Initialize();
        yield return UserAuth.main.Initialize();

#if UI
        yield return AgvClient.main.Initialize();
#endif
#if ROBOT
        yield return AgvServer.main.Initialize();
#endif

        var _ = EnvironmentManager.main;
        yield return Cluster.main.Initialize();


        yield return EnvironmentManager.main.Initialize();


#if ROBOT

        yield return Cluster.main.node.StartAPIServer();
#endif

    }
}
