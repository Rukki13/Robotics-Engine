using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class UIEnvironmentObjectCreateMenu : MonoBehaviour
{
    private static UIEnvironmentObjectCreateMenu _main;
  
    public static UIEnvironmentObjectCreateMenu main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<UIEnvironmentObjectCreateMenu>(true);
            }
            return _main;
        }
    }
    public ContextMenu contextMenuPrefab;
    public RectTransform container;
    public RectTransform menu;
    public void ToggleMenu() {
        menu.gameObject.SetActive(!menu.gameObject.activeSelf);
    }
    
    public void Awake() {
        Dictionary<string, ContextMenu> contextMenus = new Dictionary<string, ContextMenu>();
        var envObjectTypes = typeof(EnvironmentObject).Assembly.GetTypes().Where(val => typeof(EnvironmentObject).IsAssignableFrom(val)).Where(val => val.GetCustomAttribute<EnvironmentObjectCreateMenuAttr>() != null).ToList();
        for (int i = 0; i < envObjectTypes.Count; i++) {
            var type = envObjectTypes[i];
            var attr = type.GetCustomAttribute<EnvironmentObjectCreateMenuAttr>();
            string[] path = attr.menuPath.Split('/');
            if (!contextMenus.TryGetValue(path[0], out ContextMenu contextMenu)) {
                contextMenu = Instantiate(contextMenuPrefab, container);
                contextMenu.Initialize(path[0]);
                contextMenus.Add(path[0], contextMenu);
            }
            var unityEvent =  new UnityEngine.Events.UnityEvent() ;
            unityEvent.AddListener(delegate () {
                var createType = type;
                GeneralPopup.main.Show("Create new " + path[1], "", "Name", delegate (string name) {
                    StartCoroutine(AgvClient.CreateEnvironmentObject(name, type, FindObjectOfType<EnvironmentMap>(), EnvironmentView.main.mapCamera.transform.position, Quaternion.identity, delegate (bool success, EnvironmentObject result) {
                        EnvironmentView.main.Select(result);
                    }));
                }, delegate () {

                });
            });
            contextMenu.AddOption(new ContextMenuData() {
                text = path[1],
                action = unityEvent
            });
        }
    }

}
