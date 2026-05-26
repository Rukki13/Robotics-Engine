using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EnvironmentView : MonoBehaviour
{
    public static EnvironmentView main;
    //public RobotEnvironment environment;
    public RobotConrigurationRoot configurationRoot;
    public RobotTransfromHandleModel transformHandleModel;
    public Camera mapCamera;
    public RawImage viewImage;
    public RenderTexture viewTex;
    public TMP_Text selectionPath;

    Vector2 mouseDownPosition0;
    Vector2 mouseDownPosition1;
    Vector2 lastMousePosition;
    public DateTime lastMouseDown0;
    public DateTime lastMouseDown1;

    public UIInput uiInput = new UIInput();

    public RobotTransfromHandleModel dragedHandle;

    public CustomRobotEditor activeEditor;
    public List<CustomRobotEditor> editors = new List<CustomRobotEditor>();

    public RobotBehaviour selectedComponent;
    public RobotTransform selectedRobotTransform;

    Vector3 touchStart;

    public Material outlineCombineMaterial;
    public Material outlineMaskMaterial;

    Vector2 camRot = new Vector2(0, 0.25f);
    public float camRotSensitivity = 1f;

    private void Awake()
    {
        main = this;
    }

    void Start()
    { }

    void Update()
    {
        Vector2Int viewSize = Vector2Int.RoundToInt(viewImage.rectTransform.GetWorldRect().size);
        if (viewTex == null || viewSize != new Vector2Int(viewTex.width, viewTex.height))
        {
            if (viewTex != null)
            {
                Destroy(viewTex);
            }
            viewTex = new RenderTexture(viewSize.x, viewSize.y, 24);
            viewImage.texture = viewTex;
            mapCamera.targetTexture = viewTex;
        }

        HandleInput();
    }

    private void LateUpdate()
    {
        mapCamera.Render();

        if (selectedComponent != null)
        {
            Camera.SetupCurrent(mapCamera);
            RenderTexture temp = RenderTexture.GetTemporary(viewTex.descriptor);
            RenderTexture.active = temp;
            GL.Clear(true, true, Color.clear);
            MeshFilter[] selectionMeshes = selectedComponent.GetComponentsInChildren<MeshFilter>();
            outlineMaskMaterial.SetPass(0);
            for (int i = 0; i < selectionMeshes.Length; i++)
            {
                MeshFilter current = selectionMeshes[i];
                Graphics.DrawMeshNow(current.mesh, current.transform.position, current.transform.rotation);
            }
            Graphics.Blit(temp, viewTex, outlineCombineMaterial);
            RenderTexture.ReleaseTemporary(temp);
        }
    }

    public void TryShowEditor(CustomRobotEditor customRobotEditor)
    {
        if (TryHideActiveEditor())
        {
            activeEditor = Instantiate(customRobotEditor, viewImage.transform);
            activeEditor.Show(selectedComponent);
        }
    }

    public bool TryHideActiveEditor()
    {
        if (activeEditor != null)
        {
            if (activeEditor.RequestHide())
            {
                activeEditor.OnHide();
                Destroy(activeEditor.gameObject);
                activeEditor = null;
            }
            else
            {
                return false;
            }
        }
        return true;
    }

    public void ForceHideEditor()
    {
        if (activeEditor != null)
        {
            activeEditor.OnHide();
            Destroy(activeEditor.gameObject);
            activeEditor = null;
        }
    }

    void HandleInput()
    {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = Input.mousePosition;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        bool hovering = results.Count > 0 && results[0].gameObject == viewImage.gameObject;

        uiInput.mousePosition = Input.mousePosition;
        uiInput.mouseRay = mapCamera.ScreenPointToRay(uiInput.mousePosition - viewImage.rectTransform.GetWorldRect().position);
        uiInput.mouseDelta = uiInput.mousePosition - lastMousePosition;

        if (uiInput.mouseDelta != Vector2.zero)
        {
            uiInput.clickCount = 0;
        }

        uiInput.primaryClick = false;
        uiInput.secondaryClick = false;

        if (hovering)
        {
            if (Input.GetMouseButtonDown(0))
            {
                uiInput.primaryDown = true;
                mouseDownPosition0 = Input.mousePosition;
                lastMouseDown0 = DateTime.Now;
            }

            if (Input.GetMouseButton(0))
            {
                if (uiInput.primaryDown && !uiInput.primaryDrag && (((mouseDownPosition0 - uiInput.mousePosition).magnitude > 1 && (DateTime.Now - lastMouseDown0).TotalSeconds > 0.1f) || (mouseDownPosition0 - uiInput.mousePosition).magnitude > 10))
                {
                    uiInput.primaryDrag = true;
                    OnStartDragPrimary(mouseDownPosition0);
                    uiInput.mouseDelta = uiInput.mousePosition - mouseDownPosition0;
                }
            }

            if (Input.GetMouseButtonUp(0) && uiInput.primaryDown)
            {
                if (!uiInput.primaryDrag)
                {
                    uiInput.primaryClick = true;
                }
            }

            if (Input.GetMouseButtonDown(1))
            {
                uiInput.secondaryDown = true;
                mouseDownPosition1 = Input.mousePosition;
                lastMouseDown1 = DateTime.Now;
            }

            if (Input.GetMouseButton(1))
            {
                if (uiInput.secondaryDown && !uiInput.secondaryDrag && (((mouseDownPosition1 - uiInput.mousePosition).magnitude > 1 && (DateTime.Now - lastMouseDown1).TotalSeconds > 0.1f) || (mouseDownPosition1 - uiInput.mousePosition).magnitude > 10))
                {
                    uiInput.secondaryDrag = true;
                    OnStartDragPrimary(mouseDownPosition1);
                    uiInput.mouseDelta = uiInput.mousePosition - mouseDownPosition1;
                }
            }

            if (Input.GetMouseButtonUp(1) && uiInput.secondaryDown)
            {
                if (!uiInput.secondaryDrag)
                {
                    uiInput.primaryClick = true;
                }
            }


            if (Input.mouseScrollDelta.y != 0)
            {
                uiInput.zooming = true;
                uiInput.zoomDelta = Input.mouseScrollDelta.y;
            }
            else
            {
                uiInput.zooming = false;
                uiInput.zoomDelta = 0;
            }
        }

        if (uiInput.primaryClick)
        {
            uiInput.clickCount++;
        }

        bool used = false;

        if (activeEditor != null)
        {
            try
            {
                used = activeEditor.OnInput(uiInput);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                used = true;
            }
        }

        if (!used)
        {
            if (uiInput.zooming)
            {
                OnZoom(-uiInput.zoomDelta * 0.1f);
            }

            if (uiInput.primaryClick)
            {
                Select(OnClick());
            }

            if (uiInput.primaryDrag)
            {
                OnDragPrimary(uiInput.mouseDelta);
            }

            if (uiInput.secondaryDrag)
            {
                OnDragSecondary(uiInput.mouseDelta);
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            uiInput.primaryDown = false;

            if (uiInput.primaryDrag)
            {
                if (dragedHandle != null)
                {
                    dragedHandle.OnEndDrag();
                }
            }
            uiInput.primaryDrag = false;
            dragedHandle = null;
        }

        if (Input.GetMouseButtonUp(1))
        {
            uiInput.secondaryDown = false;

            if (uiInput.secondaryDrag)
            {

            }
            uiInput.secondaryDrag = false;
        }

        lastMousePosition = uiInput.mousePosition;
    }

    public RobotBehaviour OnClick()
    {
        RaycastHit[] hits = Raycast(Input.mousePosition);

        GameObject[] hitsGameobjects = hits.Where(val => val.collider.gameObject.GetComponent<RobotBehaviour>() != null).OrderBy(val => val.distance).Select(val => val.collider.gameObject).ToArray();

        List<RobotBehaviour> componentHits = new List<RobotBehaviour>();
        for (int i = 0; i < hitsGameobjects.Length; i++)
        {
            RobotBehaviour currentComponent = GetClickedComponent(hitsGameobjects[i]);

            if (currentComponent != null)
            {
                if (hitsGameobjects.Length > 1 && currentComponent.GetType() == typeof(EnvironmentMap))
                {
                    continue;
                }

                RobotBehaviour root = GetClickedComponent(GetObjectRoot(currentComponent)?.gameObject);
                if (root != null)
                {
                    componentHits.Add(root);
                }

                componentHits.Add(currentComponent);
            }
        }
        componentHits = componentHits.Distinct().OrderBy(val => GetHierarchyDepth(val)).ToList();

        RobotBehaviour newSelection = null;
        //componentHits = componentHits.Where(val => val.GetType() != typeof(RobotTransform)).ToArray();
        if (componentHits.Count > 0)
        {
            int hitIndex = (uiInput.clickCount - 1) % componentHits.Count;

            newSelection = componentHits[hitIndex];
            if (newSelection == selectedComponent)
            {
                hitIndex = (hitIndex + 1) % componentHits.Count;
                newSelection = componentHits[hitIndex];
            }
        }
        //Select(newSelection);
        return newSelection;
    }

    RobotBehaviour GetClickedComponent(GameObject gameObject)
    {
        RobotBehaviour currentComponent = null;
        if (gameObject.GetComponent<RobotModel>() != null)
        {
            currentComponent = gameObject.GetComponent<RobotModel>().componentPointer;
        }
        if (currentComponent == null)
        {
            currentComponent = gameObject.GetComponent<RobotBehaviour>();
        }
        if (currentComponent == null)
        {
            currentComponent = gameObject.GetComponent<EnvironmentObject>();
        }
        return currentComponent;
    }

    RobotTransform GetObjectRoot(RobotObject component)
    {
        RobotTransform objectRoot = component.robotTransform;
        while (objectRoot.parent.GetComponent<RobotEnvironment>() == null && objectRoot.parent.GetComponent<EnvironmentMap>() == null)
        {
            objectRoot = objectRoot.parent;
        }
        return objectRoot;
    }

    int GetHierarchyDepth(RobotObject component)
    {
        int depth = 0;
        RobotTransform objectRoot = component.robotTransform;
        while (objectRoot.parent.GetComponent<RobotEnvironment>() == null && objectRoot.parent.GetComponent<EnvironmentMap>() == null)
        {
            objectRoot = objectRoot.parent;
            depth++;
        }
        return depth;
    }

    public RaycastHit[] Raycast(Vector2 mousePosition)
    {
        return Raycast(mapCamera.ScreenPointToRay(mousePosition - viewImage.rectTransform.GetWorldRect().position));
    }

    public RaycastHit[] Raycast(Ray screenRay)
    {
        return Physics.RaycastAll(screenRay);
    }

    void OnZoom(float delta)
    {
        Vector3[] corners = new Vector3[4];
        (viewImage.transform as RectTransform).GetWorldCorners(corners);
        Rect rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);

        if (rect.Contains(Input.mousePosition))
        {
            float factor = Mathf.Clamp(mapCamera.orthographicSize * (1 + delta), 0.1f, 100);
            //mapCamera.transform.position = ((mapCamera.transform.position - mapCamera.ScreenToWorldPoint(Input.mousePosition))) * increment + mapCamera.transform.position;
            //mapCamera.orthographicSize = factor;
            Vector3 p1 = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
            mapCamera.orthographicSize = factor;
            mapCamera.transform.position += ((p1 - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y))));
        }
    }

    public void OnStartDragPrimary(Vector2 mousePosition)
    {
        GameObject handleHit = Raycast(mousePosition).Where(val => val.collider.transform.parent != null && val.collider.transform.parent.GetComponent<RobotTransfromHandleModel>() != null)
                                                     .OrderBy(val => val.distance)
                                                     .Select(val => val.collider.gameObject)
                                                     .FirstOrDefault();
        if (handleHit != null)
        {
            Ray screenRay = mapCamera.ScreenPointToRay(mousePosition - viewImage.rectTransform.GetWorldRect().position);
            dragedHandle = handleHit.transform.parent.GetComponent<RobotTransfromHandleModel>();
            dragedHandle.StartDrag(handleHit.name, screenRay);
        }
        else
        {
            Rect rect = viewImage.rectTransform.GetWorldRect();
            touchStart = MouseGroundCollision(mousePosition - new Vector2(rect.x, rect.y));
        }

    }

    void OnDragPrimary(Vector2 delta)
    {
        if (dragedHandle != null)
        {
            Ray screenRay = mapCamera.ScreenPointToRay(Input.mousePosition - (Vector3)viewImage.rectTransform.GetWorldRect().position);
            dragedHandle.UpdateDrag(screenRay);
        }
        else
        {
            Rect rect = viewImage.rectTransform.GetWorldRect();
            Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);
            Vector3 direction = (touchStart - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y)));
            direction.y = 0;
            mapCamera.transform.position = mapCamera.transform.position + (direction);
            touchStart = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
        }
    }

    public void OnStartDragSecondary(Vector2 mousePosition)
    { }

    void OnDragSecondary(Vector2 delta)
    {
        Rect rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);
        camRot = new Vector2((camRot.x + (delta.x / viewSize.x) * camRotSensitivity) % 1, Mathf.Clamp(camRot.y - (delta.y / viewSize.y) * camRotSensitivity, 0, 0.25f));
        mapCamera.transform.rotation = Quaternion.Euler(new Vector3(camRot.y, camRot.x, 0) * 360);
    }

    public void Select(RobotBehaviour newSelection)
    {
        if (newSelection != selectedComponent)
        {
            if (TryHideActiveEditor())
            {
                OnDeselectComponent(selectedComponent);
                selectedComponent = newSelection;
                selectedRobotTransform = newSelection?.robotTransform;
                OnSelectComponent();
            }
        }
    }

    public void Select(RobotTransform newSelection) {
        selectedRobotTransform = newSelection;
        Select(newSelection._components.FirstOrDefault());
        
    }

    public void OnSelectComponent()
    {
        if (selectedComponent == null)
        {
            selectionPath.transform.parent.gameObject.SetActive(false);
        }
        else
        {
            RobotObject currentParent = selectedComponent;
            List<RobotObject> parents = new List<RobotObject>();
            while (currentParent != null && currentParent.GetType() != typeof(RobotEnvironment))
            {
                parents.Add(currentParent);
                currentParent = currentParent.transform.parent?.GetComponent<RobotBehaviour>();
                if (currentParent == null)
                {
                    currentParent = currentParent.transform.parent?.GetComponent<RobotObject>();
                }
            }

            selectionPath.text = string.Join(" > ", parents.Select(val => typeof(EnvironmentObject).IsAssignableFrom(val.GetType()) ? ((EnvironmentObject)val).Name : val.Id).Reverse());
            selectionPath.transform.parent.gameObject.SetActive(true);

            EnvironmentEditorButtonSideMenu.main.RegisterEditors(editors.Where(val => val.IsValidFor(selectedComponent)).ToList());

            // Not sure if objects that do not inherit from EnvironmentObject can appear here.
            if ((selectedComponent is EnvironmentObject eo && eo.movableInEnvironment) || selectedComponent is not EnvironmentObject)
            {
                //instead do onselect of robotmodel and use unityevents
                RobotTransformHandle handle = selectedComponent.GetComponent<RobotTransformHandle>();
                if (handle != null)
                {
                    handle.Activate();
                }
            }

            try
            {
                selectedComponent.GetComponent<RobotModel>()?.onSelectEvent.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }

    public void OnDeselectComponent(RobotObject oldSelection)
    {
        if (oldSelection != null)
        {
            try
            {
                oldSelection.GetComponent<RobotModel>()?.onDeSlectEvent.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            EnvironmentEditorButtonSideMenu.main.ClearEditors();

            // Not sure if objects that do not inherit from EnvironmentObject can appear here.
            if ((oldSelection is EnvironmentObject eo && eo.movableInEnvironment) || oldSelection is not EnvironmentObject)
            {
                RobotTransformHandle handle = oldSelection.GetComponent<RobotTransformHandle>();
                if (handle != null)
                {
                    handle.Deactivate();
                }
            }
        }
    }

    Vector3 MouseGroundCollision(Vector2 screenPoint)
    {
        Ray ray = mapCamera.ScreenPointToRay(screenPoint);
        if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float hit))
        {
            return ray.origin + ray.direction * hit;
        }
        return new Vector3();
    }

    [Serializable]
    public class UIInput
    {
        public bool primaryClick;
        public bool primaryDown;
        public bool primaryDrag;

        public bool secondaryClick;
        public bool secondaryDown;
        public bool secondaryDrag;

        public Vector2 mousePosition;
        public Vector2 mouseDelta;

        public Ray mouseRay;

        public bool zooming;
        public float zoomDelta;

        public int clickCount;

        public override string ToString()
        {
            StringBuilder sb = new();

            sb.Append($"primaryClick: {primaryClick}");
            sb.Append(" -- ");
            sb.Append($"primaryDown: {primaryDown}");
            sb.Append(" -- ");
            sb.Append($"primaryDrag: {primaryDrag}");
            sb.Append(" -- ");
            sb.Append($"secondaryClick: {secondaryClick}");
            sb.Append(" -- ");
            sb.Append($"secondaryDown: {secondaryDown}");
            sb.Append(" -- ");
            sb.Append($"secondaryDrag: {secondaryDrag}");
            sb.Append(" -- ");
            sb.Append($"mousePosition: {mousePosition}");
            sb.Append(" -- ");
            sb.Append($"mouseDelta: {mouseDelta}");
            sb.Append(" -- ");
            sb.Append($"mouseRay: {mouseRay}");
            sb.Append(" -- ");
            sb.Append($"zooming: {zooming}");
            sb.Append(" -- ");
            sb.Append($"zoomDelta: {zoomDelta}");
            sb.Append(" -- ");
            sb.Append($"clickCount: {clickCount}");

            return sb.ToString();
        }
    }
}
