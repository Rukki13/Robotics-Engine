using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Shared;
using UnityEngine;

namespace TruOS.Shared
{
    public class UIEnvironmentObjectCreateMenu : MonoBehaviour
    {
        private static UIEnvironmentObjectCreateMenu _main;

        public static UIEnvironmentObjectCreateMenu main
        {
            get
            {
                if (_main == null)
                {
                    _main = FindObjectOfType<UIEnvironmentObjectCreateMenu>(true);
                }
                return _main;
            }
        }
        public ContextMenu contextMenuPrefab;
        public RectTransform container;
        public RectTransform menu;
        public void ToggleMenu()
        {
            menu.gameObject.SetActive(!menu.gameObject.activeSelf);
        }

        public void Awake()
        {
            Dictionary<string, ContextMenu> contextMenus = new Dictionary<string, ContextMenu>();
            List<System.Type> envObjectTypes = typeof(EnvironmentObject).Assembly.GetTypes().Where(val => typeof(EnvironmentObject).IsAssignableFrom(val)).Where(val => val.GetCustomAttribute<EnvironmentObjectCreateMenuAttr>() != null).ToList();
            for (int i = 0; i < envObjectTypes.Count; i++)
            {
                System.Type type = envObjectTypes[i];
                EnvironmentObjectCreateMenuAttr attr = type.GetCustomAttribute<EnvironmentObjectCreateMenuAttr>();
                string[] path = attr.menuPath.Split('/');
                if (!contextMenus.TryGetValue(path[0], out ContextMenu contextMenu))
                {
                    contextMenu = Instantiate(contextMenuPrefab, container);
                    contextMenu.Initialize(path[0]);
                    contextMenus.Add(path[0], contextMenu);
                }
                UnityEngine.Events.UnityEvent unityEvent = new UnityEngine.Events.UnityEvent();
                unityEvent.AddListener(delegate ()
                {
                    System.Type createType = type;
                    DefaultPopup popup = PopupManager.main.GetDefaultPopup();
                    UIFieldConfiguration configNameField = Instantiate(UIPrefabs.main.configField, popup.container);
                    configNameField.Initialize(VarInfo.Create(typeof(RobotObject).GetField(nameof(RobotObject.name))));
                    popup.Show("Create new " + path[1], "", new List<DefaultPopup.PopupOption>{
                    new DefaultPopup.PopupOption("Cancel",
                    delegate () {
                        return true;
                    },  OptionPopupType.Cancel),
                    new DefaultPopup.PopupOption("Ok",
                        delegate () {
                            //        var createdObject = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(SerializationUtility.FindType(createRequest.typeName),
                            //createRequest.name,
                            //EnvironmentManager.main.activeEnvironment.FindEnvironmentObjectById(createRequest.parentId),
                            //createRequest.position,
                            //createRequest.rotation);

                            EnvironmentMap map = null;
                            if(EnvironmentView.main.selectedComponent != null) {
                                map = EnvironmentView.main.selectedComponent.gameObject.GetComponentInParent<EnvironmentMap>();
                            }
                            if(map == null) {
                                map = EnvironmentManager.main.activeEnvironment.GetComponentInChildren<EnvironmentMap>();
                            }
                           EnvironmentObject result = EnvironmentManager.main.activeEnvironment.CreateEnvironmentObject(
                               type, configNameField.input.GetValue() as string, map,
                               EnvironmentView.main.mapCamera.transform.position, Quaternion.identity,
                               delegate(RobotEnvironment.EnvironmentCommit commit, bool success) {
                                       Debug.Log("Commit was " + (success ? "success" : "fail"));
                               });

                           EnvironmentView.main.Select(result);

                        return true;
                    }, OptionPopupType.Accept)
                    });
                });
                contextMenu.AddOption(new ContextMenuData()
                {
                    text = path[1],
                    action = unityEvent
                });
            }
        }

    }
}