using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public class PickByLightController : RobotController
{
    [Configurable]
    public List<PickByLightStorageController> storages;


    public string currentStation;
    protected override void Update() {
        base.Update();


        for (int i = 0; i < storages.Count; i++) {

        }
    }

    [ExportFunction("PickingProcess")]
    public void PickByLightProcess() {
        
        while (true) {


            for (int i = 0; i < storages.Count; i++) {
                if(storages[i].storageState == PickByLightStorageController.StorageState.Interact) {
                    storages[i].storageState = PickByLightStorageController.StorageState.Occupied;
                }
            }
            var nextBox = storages.Where(val => val.payload != null).OrderByDescending(val => val.payload.priority).FirstOrDefault()?.payload;
            if(nextBox == null) {
                return;
            }

            var storage = nextBox.robotTransform.FindComponentInParents<PickByLightStorageController>();

            var dest = nextBox.destination;
            var positions = EnvironmentManager.main.activeEnvironment.robotTransform.FindComponentsInChildren<EnvironmentPosition>();
            var destPos = positions.FirstOrDefault(val => val.name == nextBox.destination);
            var nav = configurationRoot.robotTransform.FindComponentInChildren<NavigationDevice>();
            Debug.Log("PBL Move " + destPos);
            nav.MoveTo(destPos, 1000000);
            currentStation = dest;
            for (int i = 0; i < storages.Count; i++) {
                if (storages[i].payload != null && storages[i].payload.destination == dest) {
                    storages[i].storageState = PickByLightStorageController.StorageState.Interact;
                }
            }

            while (storages.Count(val => val.payload != null && val.payload.destination == dest) > 0) {
                for (int i = 0; i < storages.Count; i++) {
                    if (storages[i].payload == null ) {
                        storages[i].storageState = PickByLightStorageController.StorageState.Free;
                    }
                }
                Thread.Sleep(1);
            }
            for (int i = 0; i < storages.Count; i++) {
                if (storages[i].payload == null) {
                    storages[i].storageState = PickByLightStorageController.StorageState.Free;
                }
            }
            ProgramController.GetContext().isPaused = true;
            ProgramController.WaitPause();


        }
    }

}
