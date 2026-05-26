using System.Linq;
using UnityEngine;

public class PblUI : MonoBehaviour
{

    public string testname;
    public float testWeight;
    public string testDestination;
    public Vector3 testSize;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    public PickByLightStorageController selectedStorage;

    public ProgramController adsf;
    // Update is called once per frame
    void Update()
    {

        if (Input.GetMouseButtonDown(0)) {
            RaycastHit[] hits = Physics.RaycastAll(Camera.main.ScreenPointToRay((Vector2)Input.mousePosition));

            hits = hits.Where(val => val.collider.gameObject.GetComponent<PickByLightStorageController>() != null)
                    .OrderBy(val => val.distance).ToArray();
            PickByLightStorageController storage = null;
            if(hits.Length > 0) {
                storage = hits[0].collider.gameObject.GetComponent<PickByLightStorageController>();
            }
            selectedStorage = storage;
            adsf = storage.robotTransform.FindComponentInParents<ProgramController>();
            if (selectedStorage == null) {
                return;
            }

            if(selectedStorage.payload == null) {

                if (storage.storageState == PickByLightStorageController.StorageState.Free) {
                    Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<PickByLightStorageController.StorageState>(storage.Id, nameof(storage.storageState), PickByLightStorageController.StorageState.Interact)));
                } else if (storage.storageState == PickByLightStorageController.StorageState.Interact) {
                    var payload = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(typeof(Payload), testname, selectedStorage, new Vector3(), Quaternion.identity, null) as Payload;
                    payload.destination = testDestination;
                    payload.size = RobotBounds.FromSizeOffset(testSize, new Vector3(0, testSize.y / 2, 0));
                    payload.SetDirty();
                    Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<PickByLightStorageController.StorageState>(storage.Id, nameof(storage.storageState), PickByLightStorageController.StorageState.Occupied)));
                }
            } else {
                EnvironmentManager.main.activeEnvironment.DeleteEnvironmentObject(storage.payload);
            }

        }
    }

    public void GoNext() {
        Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<bool>(adsf.Id, nameof(ProgramController.pause), false)));

    }
}
