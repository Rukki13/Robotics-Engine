using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.UIElements;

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
    private void Awake() {
        main = this;
    }
    // Start is called before the first frame update
    void Start()
    {
        //StartCoroutine(LoadEnvironment());
        //StartCoroutine(UpdateRealtimeInfo());
        //StartCoroutine(UpdateEnvironmentChanges());
    }

    
    //IEnumerator LoadEnvironment() {
    //    while (true) {
    //
    //        yield return AgvClient.GetEnvironment(delegate (bool success, SerializedTransform serializedEnvironment) {
    //            if (success) {
    //                try {
    //                    environment = serializedEnvironment.Instantiate(null).GetComponent<RobotEnvironment>();
    //                    ConfigurationUtillity.InitializeComponents(environment.transform);
    //                    configurationRoot = environment.transform.GetComponentInChildren<RobotConrigurationRoot>();
    //                } catch (Exception e) {
    //                    Debug.LogException(e);
    //                }
    //            }
    //        });
    //
    //        try {
    //            UIComponentRealtimeControllManager.main.Initialize(configurationRoot);
    //            yield break;
    //        } catch (Exception e) {
    //            Debug.LogException(e);
    //        }
    //        yield return new WaitForSeconds(1);
    //    }
    //}
    // Update is called once per frame
    void Update() {
        Vector2Int viewSize = Vector2Int.RoundToInt(viewImage.rectTransform.GetWorldRect().size);
        if (viewTex == null || viewSize != new Vector2Int(viewTex.width, viewTex.height)) {
            if (viewTex != null) {
                Destroy(viewTex);
            }
            viewTex = new RenderTexture(viewSize.x, viewSize.y, 24);
            viewImage.texture = viewTex;
            mapCamera.targetTexture = viewTex;
        }

        

        HandleInput();

    }
    bool potentialClick = false;
    Vector2 mouseDownPosition0;
    public bool mouseDown0;
    Vector2 mouseDownPosition1;
    public bool mouseDown1;
    Vector2 lastMousePosition;
    public System.DateTime lastMouseDown0;
    public System.DateTime lastMouseDown1;
    public bool dragging0;
    public bool dragging1;
    public bool zooming;

    public RobotTransfromHandleModel dragedHandle;
    void HandleInput() {

        var eventData = new PointerEventData(EventSystem.current);
        eventData.position = Input.mousePosition;
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        bool hovering = results.Count > 0 && results[0].gameObject == viewImage.gameObject;

        Vector2 mousePosition = Input.mousePosition;
        Vector2 deltaMousePosition = mousePosition - lastMousePosition;
        float zoomValue = 0;
        bool click0 = false;
        if (hovering) {

            if (Input.GetMouseButtonDown(0)) {
                mouseDown0 = true;
                mouseDownPosition0 = Input.mousePosition;
                lastMouseDown0 = DateTime.Now;
            }

            if (Input.GetMouseButton(0)) {
                if(mouseDown0 && !dragging0 && (((mouseDownPosition0 - mousePosition).magnitude > 1 && (DateTime.Now - lastMouseDown0).TotalSeconds > 0.1f) || (mouseDownPosition0 - mousePosition).magnitude > 10)) {
                    dragging0 = true;
                    OnStartDragPrimary(mouseDownPosition0);
                    deltaMousePosition = mousePosition - mouseDownPosition0;
                }
            }

            if (Input.GetMouseButtonUp(0) && mouseDown0) {
                if (!dragging0) {
                    click0 = true;
                }
            }

            if (Input.GetMouseButtonDown(1)) {
                mouseDown1 = true;
                mouseDownPosition1 = Input.mousePosition;
                lastMouseDown1 = DateTime.Now;
            }

            if (Input.GetMouseButton(1)) {
                if (mouseDown1 && !dragging1 && (((mouseDownPosition1 - mousePosition).magnitude > 1 && (DateTime.Now - lastMouseDown1).TotalSeconds > 0.1f) || (mouseDownPosition1 - mousePosition).magnitude > 10)) {
                    dragging1 = true;
                    OnStartDragPrimary(mouseDownPosition1);
                    deltaMousePosition = mousePosition - mouseDownPosition1;
                }
            }

            if (Input.GetMouseButtonUp(1) && mouseDown1) {
                if (!dragging1) {
                    click0 = true;
                }
            }


            if (Input.mouseScrollDelta.y != 0) {
                zooming = true;
                zoomValue = -Input.mouseScrollDelta.y * 0.1f;
            } else {
                zooming = false;
            }
        }

        if (zooming) {
            OnZoom(zoomValue);
        }
        if (click0) {
            OnClick();
        }

        if (dragging0) {
            OnDragPrimary(deltaMousePosition);
        }
        if (dragging1) {
            OnDragSecondary(deltaMousePosition);
        }
        if (Input.GetMouseButtonUp(0)) {
            mouseDown0 = false;

            if (dragging0) {
                if (dragedHandle != null) {
                    dragedHandle.OnEndDrag();
                }
            }
            dragging0 = false;
            dragedHandle = null;
        }

        if (Input.GetMouseButtonUp(1)) {
            mouseDown1 = false;

            if (dragging1) {
                
            }
            dragging1 = false;
        }

        lastMousePosition = mousePosition;
    }
    public void OnClick() {
        var hits = Raycast(Input.mousePosition);
        //var handleHit = hits.Where(val => val.collider.transform.parent != null && val.collider.transform.parent.GetComponent<RobotTransfromHandleModel>() != null).OrderBy(val => val.distance).Select(val => val.collider.gameObject).FirstOrDefault();
        //if (handleHit != null) {
        //   
        //} else {
        var componentHits = hits.Where(val => val.collider.gameObject.GetComponent<RobotComponent>() != null).OrderBy(val => val.distance).Select(val => val.collider.gameObject).ToArray();
        RobotComponent newSelection = null;

        //componentHits = componentHits.Where(val => val.GetType() != typeof(RobotTransform)).ToArray();
        if (componentHits.Length > 0) {
            if (componentHits[0].GetComponent<RobotModel>() != null) {
                newSelection = componentHits[0].GetComponent<RobotModel>().componentPointer;
            }
            if (newSelection == null) {
                newSelection = componentHits[0].GetComponent<RobotBehaviour>();
            }
            if (newSelection == null) {
                newSelection = componentHits[0].GetComponent<EnvironmentObject>();
            }
            if (newSelection == null) {
                newSelection = componentHits[0].GetComponent<RobotTransform>();
            }
            //newSelection = componentHits[0];
        }
        Select(newSelection);
        //}

    }
    public RaycastHit[] Raycast(Vector2 mousePosition) {
        return Raycast(mapCamera.ScreenPointToRay(mousePosition - viewImage.rectTransform.GetWorldRect().position));
    }
    public RaycastHit[] Raycast(Ray screenRay) {
        return Physics.RaycastAll(screenRay);
    }

    void OnZoom(float delta) {

        Vector3[] corners = new Vector3[4];
        (viewImage.transform as RectTransform).GetWorldCorners(corners);
        var rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);

        if (rect.Contains(Input.mousePosition)) {
            float factor = Mathf.Clamp(mapCamera.orthographicSize * (1 + delta), 0.1f, 100);
            //mapCamera.transform.position = ((mapCamera.transform.position - mapCamera.ScreenToWorldPoint(Input.mousePosition))) * increment + mapCamera.transform.position;
            //mapCamera.orthographicSize = factor;
            var p1 = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
            mapCamera.orthographicSize = factor;
            mapCamera.transform.position += ((p1 - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y))));
        }
    }

    public void OnStartDragPrimary(Vector2 mousePosition) {
        
        var handleHit = Raycast(mousePosition).Where(val => val.collider.transform.parent != null && val.collider.transform.parent.GetComponent<RobotTransfromHandleModel>() != null).OrderBy(val => val.distance).Select(val  => val.collider.gameObject).FirstOrDefault();
        if(handleHit != null) {
            Ray screenRay = mapCamera.ScreenPointToRay(mousePosition - viewImage.rectTransform.GetWorldRect().position);
            dragedHandle = handleHit.transform.parent.GetComponent<RobotTransfromHandleModel>();
            dragedHandle.StartDrag(handleHit.name, screenRay);
        } else {
            var rect = viewImage.rectTransform.GetWorldRect();
            touchStart = MouseGroundCollision(mousePosition - new Vector2(rect.x, rect.y));
        }

    }
    void OnDragPrimary(Vector2 delta) {
        
        if(dragedHandle != null) {
            Ray screenRay = mapCamera.ScreenPointToRay(Input.mousePosition - (Vector3)viewImage.rectTransform.GetWorldRect().position);
            dragedHandle.UpdateDrag(screenRay);
        } else {
            var rect = viewImage.rectTransform.GetWorldRect();
            Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);
            Vector3 direction = (touchStart - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y)));
            direction.y = 0;
            mapCamera.transform.position = mapCamera.transform.position + (direction);
            touchStart = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
        }
    }


    Vector2 camRot = new Vector2(0,0.25f);

    public float camRotSensitivity = 1f;



    public void OnStartDragSecondary(Vector2 mousePosition) {

        //camRot = new Vector2(mapCamera.transform.rotation.eulerAngles.y, mapCamera.transform.rotation.eulerAngles.x) / 360;

    }
    void OnDragSecondary(Vector2 delta) {

        var rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);
        camRot = new Vector2((camRot.x + (delta.x / viewSize.x) * camRotSensitivity) % 1, Mathf.Clamp(camRot.y - (delta.y / viewSize.y) * camRotSensitivity, 0,0.25f));
        mapCamera.transform.rotation = Quaternion.Euler(new Vector3(camRot.y, camRot.x, 0) * 360 );
    }

    Vector3 touchStart;


    public Material outlineCombineMaterial;
    public Material outlineMaskMaterial;
    private void LateUpdate() {
        mapCamera.Render();


        if(selectedComponent != null) {
            Camera.SetupCurrent(mapCamera);
            var temp = RenderTexture.GetTemporary(viewTex.descriptor);
            RenderTexture.active = temp;
            GL.Clear(true, true, Color.clear);
            var selectionMeshes = selectedComponent.GetComponentsInChildren<MeshFilter>();
            outlineMaskMaterial.SetPass(0);
            for (int i = 0; i < selectionMeshes.Length; i++) {
                var current = selectionMeshes[i];
                Graphics.DrawMeshNow(current.mesh, current.transform.position, current.transform.rotation);
            }
            Graphics.Blit(temp, viewTex, outlineCombineMaterial);
            RenderTexture.ReleaseTemporary(temp);


        }


    }


    public RobotComponent selectedComponent;

    
    public void Select(RobotComponent newSelection) {
        if (newSelection != selectedComponent) {
            OnDeselectComponent(selectedComponent);
            selectedComponent = newSelection;
            OnSelectComponent();
        }
    }
    public void OnSelectComponent() {
        if (selectedComponent == null) {
            selectionPath.transform.parent.gameObject.SetActive(false);
        } else {
            RobotComponent currentParent = selectedComponent;
            List<RobotComponent> parents = new List<RobotComponent>();
            while(currentParent != null && currentParent.GetType() != typeof(RobotEnvironment)) {
                parents.Add(currentParent);
                currentParent = currentParent.transform.parent?.GetComponent<RobotBehaviour>();
                if(currentParent == null) {
                    currentParent = currentParent.transform.parent?.GetComponent<RobotComponent>();
                }
            }
            
            selectionPath.text = string.Join(" > ", parents.Select(val => typeof(EnvironmentObject).IsAssignableFrom(val.GetType()) ? ((EnvironmentObject)val).name : val.id).Reverse());
            selectionPath.transform.parent.gameObject.SetActive(true);

            //instead do onselect of robotmodel and use unityevents
            var handle = selectedComponent.GetComponent<RobotTransformHandle>();
            if (handle != null) {
                handle.Activate();
            }

            try {
                selectedComponent.GetComponent<RobotModel>()?.onSelectEvent.Invoke();
            } catch (Exception e) {
                Debug.LogException(e);
            }

        }
    }

    public void OnDeselectComponent(RobotComponent oldSelection) {
        if(oldSelection != null) {
            try {
                oldSelection.GetComponent<RobotModel>()?.onDeSlectEvent.Invoke();
            }catch(Exception e) {
                Debug.LogException(e);
            }
            var handle = oldSelection.GetComponent<RobotTransformHandle>();
            
            if (handle != null) {
                handle.Deactivate();
            }
        }
    }


    
    //IEnumerator UpdateEnvironmentChanges() {
    //    long lastStateTime = 0;
    //    while (true) {
    //        yield return new WaitForSeconds(1);
    //        if (environment != null) {
    //            yield return AgvClient.GetEnvironmentChanges(lastStateTime, delegate(bool success, EnvironmentManager.EnvironmentChanges environmentChanges) {
    //                try {
    //                    lastStateTime = environmentChanges.stateTime;
    //
    //                    environmentChanges.OverrideChanges(environment.GetComponentsInChildren<EnvironmentObject>());
    //                } catch (Exception e) {
    //                    Debug.LogException(e);
    //                }
    //            });
    //        }
    //    }
    //}
    
    Vector3 MouseGroundCollision(Vector2 screenPoint) {
        var ray = mapCamera.ScreenPointToRay(screenPoint);
        if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float hit)) {
            return ray.origin + ray.direction * hit;
        }
        return new Vector3();
    }

    

 


}
