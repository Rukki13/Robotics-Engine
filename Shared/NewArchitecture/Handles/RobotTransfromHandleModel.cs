using System.Linq;
using UnityEngine;

public class RobotTransfromHandleModel : MonoBehaviour
{
    public RobotTransformHandle handle;
    public GameObject x;
    public GameObject y;
    public GameObject z;
    public GameObject xy;
    public GameObject xz;
    public GameObject yz;

    public void Initialize(RobotTransformHandle robotTransformHandle) {
        this.handle = robotTransformHandle;
        x.SetActive(handle.translationConstraints.x);
        y.SetActive(handle.translationConstraints.y);
        z.SetActive(handle.translationConstraints.z);
        xy.SetActive(handle.translationConstraints.x && handle.translationConstraints.y);
        xz.SetActive(handle.translationConstraints.x && handle.translationConstraints.z);
        yz.SetActive(handle.translationConstraints.y && handle.translationConstraints.z);
    }

    public Vector3 startDragHitPosition;
    public Vector3 startDragPosition;
    public Vector3 currentDragHitPosition;
    public string dragType;

    public bool dragging { get { return !string.IsNullOrEmpty(dragType); } }
    public void StartDrag(string dragType, Ray screenRay) {
        this.dragType = dragType;
        startDragPosition = transform.position;
        switch (dragType) {
            case "X":
                startDragHitPosition = GeometryUtility.ClosestPointOnRayToRay(new Ray(startDragPosition, transform.right), screenRay);
                break;
            case "Y":
                startDragHitPosition = GeometryUtility.ClosestPointOnRayToRay(new Ray(startDragPosition, transform.forward), screenRay);
                break;
            case "Z":
                startDragHitPosition = GeometryUtility.ClosestPointOnRayToRay(new Ray(startDragPosition, transform.up), screenRay);
                break;
            case "XY":
                startDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, transform.up, screenRay);
                break;
            case "XZ":
                startDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, transform.forward, screenRay);
                break;
            case "YZ":
                startDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, transform.right, screenRay);
                break;
            default:
                break;
        }
    }

    public void UpdateDrag(Ray screenRay) {
        currentDragHitPosition = startDragPosition;
        switch (dragType) {
            case "X":
                currentDragHitPosition = GeometryUtility.ClosestPointOnRayToRay(new Ray(startDragPosition, transform.right), screenRay);
                break;
            case "Y":
                currentDragHitPosition = GeometryUtility.ClosestPointOnRayToRay(new Ray(startDragPosition, transform.forward), screenRay);
                break;
            case "Z":
                currentDragHitPosition = GeometryUtility.ClosestPointOnRayToRay(new Ray(startDragPosition, transform.up), screenRay);
                break;
            case "XY":
                currentDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, transform.up, screenRay);
                break;
            case "XZ":
                currentDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, transform.forward, screenRay);
                break;
            case "YZ":
                currentDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, transform.right, screenRay);
                break;
            default:
                break;
        }
        Vector3 newPos = startDragPosition + (currentDragHitPosition - startDragHitPosition); 

        if (handle.floored) {

            var hits = EnvironmentView.main.Raycast(EnvironmentView.main.mapCamera.ScreenPointToRay((Vector2)EnvironmentView.main.mapCamera.WorldToScreenPoint(newPos))).Where(val => val.collider.gameObject.GetComponent<EnvironmentMap>() != null)
                .OrderBy(val => val.distance).ToArray();
            var map = hits.Select(val => val.collider.gameObject.GetComponent<EnvironmentMap>()).FirstOrDefault(val => true);
            if (map != null) {
                transform.position = hits[0].point;
            }
        } else {
            transform.position = newPos;
        }

        

    }

    public void OnEndDrag() {
        dragType = "";
    }

    public float scale;
    public void Update() {
        if (EnvironmentView.main.mapCamera.orthographic) {
            transform.localScale = Vector3.one * EnvironmentView.main.mapCamera.orthographicSize * scale;
        } else {

        }
    }

}
