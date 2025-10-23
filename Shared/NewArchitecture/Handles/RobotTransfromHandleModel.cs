using System.Linq;
using UnityEngine;
using static RobotTransformHandle;

public class RobotTransfromHandleModel : MonoBehaviour
{
    public RobotTransformHandle handle;
    public GameObject x;
    public GameObject y;
    public GameObject z;
    public GameObject xy;
    public GameObject xz;
    public GameObject yz;
    public GameObject rx;
    public GameObject ry;
    public GameObject rz;

    public GameObject ghostRoot;

    public Vector3 startDragHitPosition;
    public Vector3 startDragPosition;
    public Vector3 startDragRotation;
    public Vector3 currentDragHitPosition;
    public string dragType;
    public DragState dragState;
    public enum DragState
    {
        Start,
        Update,
        End
    }

    public bool dragging { get { return !string.IsNullOrEmpty(dragType); } }
    public Vector3 deltaPos { get { return handle.transform.InverseTransformPoint(transform.position); } }
    // public Quaternion deltaRot { get { return handle.transform.InverseTransformRotation(transform.rotation); } }

    public float deltaRot;

    public Vector3 lastDragHitPosition;

    public float scale;

    public bool dragInProgress;

    public void Update()
    {
        if (handle == null)
        {
            Destroy(gameObject);
            return;
        }

        if (handle.delayed && dragInProgress)
        {
            if (Input.GetKeyDown(KeyCode.Return))
            {
                handle.OnChange();
                dragInProgress = false;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                dragInProgress = false;
            }
        }

        if (!dragging && !dragInProgress)
        {
            transform.position = handle.transform.position;
            switch (handle.transfromSpace)
            {
                case TransfromSpace.Local:
                    transform.rotation = handle.transform.rotation;
                    break;
                case TransfromSpace.Global:
                    transform.rotation = Quaternion.identity;
                    break;
                case TransfromSpace.Relative:
                    transform.rotation = handle.relativeSpaceReference.transform.rotation;
                    break;
                default:
                    break;
            }
        }

        if (handle.ghost && ghostRoot != null)
        {
            ghostRoot.transform.position = transform.position;
            ghostRoot.transform.rotation = transform.rotation;
        }

        if (EnvironmentView.main.mapCamera.orthographic)
        {
            transform.localScale = handle.size * Vector3.one * (handle.constantSize ? 1 : EnvironmentView.main.mapCamera.orthographicSize * scale);
        }
    }

    private void OnDestroy()
    {
        if (ghostRoot != null)
        {
            Destroy(ghostRoot);
        }
    }

    public void Initialize(RobotTransformHandle robotTransformHandle)
    {
        this.handle = robotTransformHandle;
        x.SetActive(handle.translationConstraints.x);
        y.SetActive(handle.translationConstraints.y);
        z.SetActive(handle.translationConstraints.z);
        xy.SetActive(handle.translationConstraints.x && handle.translationConstraints.y);
        xz.SetActive(handle.translationConstraints.x && handle.translationConstraints.z);
        yz.SetActive(handle.translationConstraints.y && handle.translationConstraints.z);
        rx.SetActive(handle.rotationConstraints.x);
        ry.SetActive(handle.rotationConstraints.y);
        rz.SetActive(handle.rotationConstraints.z);

        transform.position = handle.transform.position;
        switch (handle.transfromSpace)
        {
            case TransfromSpace.Local:
                transform.rotation = handle.transform.rotation;
                break;
            case TransfromSpace.Global:
                transform.rotation = Quaternion.identity;
                break;
            case TransfromSpace.Relative:
                transform.rotation = handle.relativeSpaceReference.transform.rotation;
                break;
            default:
                break;
        }

        if (handle.ghost)
        {
            ghostRoot = new GameObject("Ghost");
            ghostRoot.transform.position = transform.position;
            ghostRoot.transform.rotation = transform.rotation;
            MeshFilter[] meshFilters = handle.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter meshFilter = meshFilters[i];
                GameObject ghostObject = new GameObject("Ghost");
                ghostObject.transform.parent = ghostRoot.transform;
                ghostObject.transform.position = meshFilter.transform.position;
                ghostObject.transform.rotation = meshFilter.transform.rotation;
                MeshFilter ghostMeshFilter = ghostObject.AddComponent<MeshFilter>();
                ghostMeshFilter.mesh = meshFilter.mesh;
                MeshRenderer ghostMeshRenderer = ghostObject.AddComponent<MeshRenderer>();
                ghostMeshRenderer.material = EnvironmentPrefabs.main.ghostMaterial;
            }
        }

        Update();
    }

    public void StartDrag(string dragType, Ray screenRay)
    {
        this.dragType = dragType;
        startDragPosition = transform.position;
        startDragRotation = transform.rotation.eulerAngles;
        deltaRot = 0;
        bool isRotation = false;
        Vector3 rotationAxis = Vector3.zero;
        switch (dragType)
        {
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
            case "RX":
                isRotation = true;
                rotationAxis = transform.right;
                // deltaStartRot = handle.transform.InverseTransformDirection(transform.right);

                break;
            case "RY":
                isRotation = true;
                rotationAxis = transform.forward;
                break;
            case "RZ":
                isRotation = true;
                rotationAxis = transform.up;
                break;
            default:
                break;
        }

        if (isRotation)
        {
            startDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, rotationAxis, screenRay);
        }

        if (handle.delayed)
        {
            dragInProgress = true;
        }

        lastDragHitPosition = startDragHitPosition;
        dragState = DragState.Start;
        if (!handle.delayed)
        {
            handle.OnChange();
        }
    }

    public void UpdateDrag(Ray screenRay)
    {
        currentDragHitPosition = startDragHitPosition;
        bool isRotation = false;
        Vector3 localRotationAxis = Vector3.zero;
        Vector3 rotationAxis = Vector3.zero;
        switch (dragType)
        {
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
            case "RX":
                localRotationAxis = Vector3.right;
                rotationAxis = transform.right;
                currentDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, rotationAxis, screenRay);
                isRotation = true;

                break;
            case "RY":
                localRotationAxis = Vector3.forward;
                rotationAxis = transform.forward;
                currentDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, rotationAxis, screenRay);
                isRotation = true;
                break;
            case "RZ":
                localRotationAxis = Vector3.up;
                rotationAxis = transform.up;
                currentDragHitPosition = GeometryUtility.RayPlaneIntersection(startDragPosition, rotationAxis, screenRay);
                isRotation = true;
                break;
            default:
                break;
        }

        if (isRotation)
        {
            //transform.rotation = Quaternion.Euler(startDragRotation + rotationAxis * Vector3.SignedAngle(startDragHitPosition - startDragPosition, currentDragHitPosition - startDragPosition, rotationAxis));
            deltaRot = Vector3.SignedAngle(lastDragHitPosition - startDragPosition, currentDragHitPosition - startDragPosition, rotationAxis);

            transform.rotation = Quaternion.AngleAxis(deltaRot, rotationAxis) * transform.rotation;// Quaternion.AngleAxis(Vector3.SignedAngle(startDragHitPosition - startDragPosition, currentDragHitPosition - startDragPosition, rotationAxis), rotationAxis) * Quaternion.Euler(startDragRotation);
            //transform.rotation = Quaternion.Euler(startDragRotation) * Quaternion.AngleAxis(Vector3.SignedAngle(startDragHitPosition - startDragPosition, currentDragHitPosition - startDragPosition, localRotationAxis), rotationAxis);


        }
        else
        {
            Vector3 newPos = startDragPosition + (currentDragHitPosition - startDragHitPosition);

            if (handle.floored)
            {
                RaycastHit[] hits = EnvironmentView.main.Raycast(EnvironmentView.main.mapCamera.ScreenPointToRay((Vector2)EnvironmentView.main.mapCamera.WorldToScreenPoint(newPos))).Where(val => val.collider.gameObject.GetComponent<EnvironmentMap>() != null)
                    .OrderBy(val => val.distance).ToArray();
                EnvironmentMap map = hits.Select(val => val.collider.gameObject.GetComponent<EnvironmentMap>()).FirstOrDefault(val => true);
                if (map != null)
                {
                    transform.position = hits[0].point;
                }
            }
            else
            {
                transform.position = newPos;
            }

        }
        dragState = DragState.Update;

        if (!handle.delayed)
        {
            handle.OnChange();
        }
        lastDragHitPosition = currentDragHitPosition;
    }

    public void OnEndDrag()
    {
        deltaRot = 0;
        dragType = "";
        dragState = DragState.End;

        if (!handle.delayed)
        {
            handle.OnChange();
        }
    }


}
