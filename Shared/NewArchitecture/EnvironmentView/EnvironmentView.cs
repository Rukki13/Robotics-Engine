using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class EnvironmentView : MonoBehaviour
{
    public static EnvironmentView main;
    //public RobotEnvironment environment;
    public RobotConrigurationRoot configurationRoot;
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
        StartCoroutine(UpdateRealtimeInfo());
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
        Zoom();
    }
    public RobotComponent selectedComponent;

    public void OnClick() {
        var hits = Physics.RaycastAll(mapCamera.ScreenPointToRay(Input.mousePosition - (Vector3)viewImage.rectTransform.GetWorldRect().position)).Where(val => val.collider.gameObject.GetComponent<RobotComponent>() != null).OrderBy(val => val.distance).SelectMany(val => val.collider.gameObject.GetComponents<RobotComponent>()).ToArray();
        RobotComponent newSelection = null;
        hits = hits.Where(val => val.GetType() != typeof(RobotTransform)).ToArray();
        if (hits.Length > 0) {
            newSelection = hits[0];
        }
        Select(newSelection);
    }
    public void Select(RobotComponent newSelection) {
        if (newSelection != selectedComponent) {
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
                currentParent = currentParent.transform.parent?.GetComponent<RobotComponent>();
            }
            
            selectionPath.text = string.Join(" > ", parents.Select(val => typeof(EnvironmentObject).IsAssignableFrom(val.GetType()) ? ((EnvironmentObject)val).name : val.id).Reverse());
            selectionPath.transform.parent.gameObject.SetActive(true);

            if (selectedComponent.GetType() == typeof(EnvironmentMap)) {

            } else {


            }
        }
    }

    IEnumerator UpdateRealtimeInfo() {
        while (true) {
            yield return new WaitForSeconds(0.1f);
            if(EnvironmentManager.main.activeEnvironment != null) {

                
                yield return Cluster.main.GetRealtime(new EnvironmentInfo(EnvironmentManager.main.activeEnvironment), delegate (bool success, string serializedRealtime) {
                    if (success) {
                        try {
                            var serializedComponents = ConfigurationUtillity.DeserializeConfigurationV2(serializedRealtime);
                            EnvironmentManager.main.activeEnvironment.ApplyRealtime(serializedComponents);
                        } catch (Exception e) {
                            Debug.LogException(e);
                        }
                    }
                });
               
                var allEnvObjects = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren<RobotComponent>();
                for (int i = 0; i < allEnvObjects.Length; i++) {
                    allEnvObjects[i].OnReltimeUpdate();
                }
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
    public void ZoomIn() {

        mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize * 1.5f, 1, 100);
    }
    public void ZoomOut() {
        mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize / 1.5f, 1, 100);
    }
    // Update is called once per frame
    void Zoom() {

        Vector3[] corners = new Vector3[4];
        (viewImage.transform as RectTransform).GetWorldCorners(corners);
        var rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);

        if (rect.Contains(Input.mousePosition)) {
            float increment = -Input.GetAxis("Mouse ScrollWheel") * 0.5f;
            float factor = Mathf.Clamp(mapCamera.orthographicSize * (1 + increment), 1, 100);
            //mapCamera.transform.position = ((mapCamera.transform.position - mapCamera.ScreenToWorldPoint(Input.mousePosition))) * increment + mapCamera.transform.position;
            //mapCamera.orthographicSize = factor;
            var p1 = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
            mapCamera.orthographicSize = factor;
            mapCamera.transform.position += ((p1 - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y))));

        }
    }

    Vector3 MouseGroundCollision(Vector2 screenPoint) {
        var ray = mapCamera.ScreenPointToRay(screenPoint);
        if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float hit)) {
            return ray.origin + ray.direction * hit;
        }
        return new Vector3();
    }

    public System.DateTime lastDrag;
    public void StartDrag() {
        lastDrag = System.DateTime.Now;
        var rect = viewImage.rectTransform.GetWorldRect();

        touchStart = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
    }
    bool enablePanZoom = true;
    Vector3 touchStart;
    public void Pan() {
        var rect = viewImage.rectTransform.GetWorldRect();
        Vector2Int viewSize = Vector2Int.RoundToInt(rect.size);
        lastDrag = System.DateTime.Now;
        if (enablePanZoom || Input.GetMouseButton(1)) {
            Vector3 direction = (touchStart - MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y)));
            //direction.x = -direction.x / viewSize.x;
            //direction.z = -direction.z / viewSize.z;
            //direction.y = 0;
            direction.y = 0;
            mapCamera.transform.position = mapCamera.transform.position + (direction);
            touchStart = MouseGroundCollision(Input.mousePosition - new Vector3(rect.x, rect.y));
        }


    }
}
