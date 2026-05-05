using Microsoft.Extensions.Logging.Abstractions;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class PickByLightStorageController : RobotController {
    [Configurable]
    public List<LightDevice> lights;

    public Payload payload { get { return robotTransform.FindComponentInChildren<Payload>(); } }
    [Realtime(Realtime.RealtimeLevel.Always)]
    [RealtimeControll("StorageState", ValueDisplayType.None)]
    public StorageState storageState;
    public enum StorageState {
        Free,
        Occupied,
        Interact,
    }

    protected override void Update() {
        base.Update();
        if(ownership == Ownership.Local) {


            if(storageState != StorageState.Interact) {
                storageState = payload != null ? StorageState.Occupied : StorageState.Free;
            }


            for (int i = 0; i < lights.Count; i++) {
                switch (storageState) {
                    case StorageState.Free:
                        lights[i].SetColor(Color.green);
                        break;
                    case StorageState.Occupied:
                        lights[i].SetColor(Color.red);
                        break;
                    case StorageState.Interact:
                        lights[i].SetColor(Color.cyan);
                        break;
                    default:
                        break;
                }
            }
        }
        
    }
}
