using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Reflection;

public class MissionEditor : MonoBehaviour
{
    private static MissionEditor _main;
    public static MissionEditor main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<MissionEditor>(true);
            }
            return _main;
        }
    }

    public MissionUIBlock blockPrefab;
    public RectTransform commandContainerPrefab;
    public TMPro.TMP_Text labelPrefab;
    public TMPro.TMP_Text labelNamePrefab;
    public TMPro.TMP_InputField intFieldPrefab;
    public TMPro.TMP_InputField floatFieldPrefab;
    public Button buttonPrefab;
    public UnityEngine.UI.Slider sliderFieldPrefab;
    public TMPro.TMP_InputField textFieldPrefab;
    public Toggle toggleFieldPrefab;
    public TMPro.TMP_Dropdown dropdownFieldPrefab;

    public Mission loadedMission;

    public List<CommandUI> prefabs;
    public RectTransform missionUIContainer;
    public RectTransform dragContainer;
    public RectTransform dragIndicator;

    public List<MapPosition> mapPositions { get { return AgvClient.main.mapPositions; } }
    public List<MapPosition> mapPositionsAlphabetic { get { return mapPositions.Count > 0 ? mapPositions.OrderBy(val => val.name).ToList() : mapPositions; } }
    public List<MapMarker> mapMarkers { get { return AgvClient.main.mapMarkers; } }
    public List<MapArea> mapAreas { get { return AgvClient.main.mapAreas; } }
    public List<MapInfo> maps { get { return AgvClient.main.maps; } }
    public List<Variable> variables { get { return AgvClient.main.variables; } }

    public List<string> missionNames { get { return AgvClient.main.missionNames; } }


    public void NewMission(string missionName, List<string> modules) {
        loadedMission = new Mission();
        loadedMission.modules = modules;
        loadedMission.name = missionName;
        LoadMission(loadedMission.Serialize());
    }
    public void LoadMission(Mission json) {
        loadedMission = json;
        MissionsListUI.main.gameObject.SetActive(false);
        gameObject.SetActive(true);

        UpdateAvailableModuleCommands();

        for (int i = 0; i < loadedMission.commiands.Count; i++) {
            var cmd = loadedMission.commiands[i];
            Instantiate(blockPrefab, missionUIContainer).Initialize(cmd);
        }
       
    }
    public void LoadMission(string json) {
        loadedMission = Mission.Deserialize(json);
        LoadMission(loadedMission);
    }



    public void Zoom(float zoom) {
        missionUIContainer.transform.localScale *= zoom;
    }


    public void SaveMission() {
        loadedMission.commiands.Clear();
        for (int i = 0; i < missionUIContainer.childCount; i++) {
            var cmd = missionUIContainer.GetChild(i).GetComponent<MissionUIBlock>().cmd;
            loadedMission.commiands.Add(cmd);
            cmd.Compile();
        }
        StartCoroutine(AgvClient.main.SaveMission(loadedMission, delegate (bool requestSuccess, bool success) {
            if (success) {
                GeneralPopup.main.Show($"Saved", $"Saved mission '{loadedMission.name}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to save mission '{loadedMission.name}'");
            }
        }));
    }
   


    public CommandUI GetPrefab(MissionCommand cmd) {
        return prefabs.First(val => val.GetType().BaseType.GenericTypeArguments[0] == cmd.GetType());
    }

    public bool dragging;
   //public void StartDrag(CommandUI cmdUI) {
   //    cmdUI.transform.parent = dragContainer;
   //    dragging = true;
   //}
    public void StartDrag(MissionUIBlock cmdUI) {
        selected = cmdUI;
        cmdUI.transform.parent = dragContainer;
        dragging = true;
    }

    public MissionUIBlock selected;
    public void CreateCommand(string comardName) {
        //MissionCommand cmd = null;
        //Debug.Log(comardName);
        //
        //
        //cmd = Activator.CreateInstance(usedCommands.First(val => val.GetCustomAttribute<CommandName>().name == comardName)) as MissionCommand;
        //
        //loadedMission.commiands.Add(cmd);
        //var prefab = GetPrefab(cmd);
        //CommandUI cmdUI = Instantiate(prefab, missionUIContainer);
        //cmdUI.Decompile(cmd);

        

        var cmd = usedCommands.First(val => val.GetCustomAttribute<CommandName>() != null && val.GetCustomAttribute<CommandName>().name == comardName);

        Transform p = missionUIContainer;
        if (selected != null && selected.GetComponentInParent<MissionEditor>() != null && selected.transform.parent.GetComponent<CommandContainerUI>() != null) {
            int siblingIndex = selected.transform.GetSiblingIndex();
            selected = Instantiate(blockPrefab, selected.transform.parent);
            selected.transform.SetSiblingIndex(siblingIndex + 1);
        } else {
            selected = Instantiate(blockPrefab, missionUIContainer);
        }
        selected.Initialize(Activator.CreateInstance(cmd) as MissionCommand);
    }
    public RectTransform topContainer;
    public TMPro.TMP_Dropdown dropdownPrefab;
    public List<TMPro.TMP_Dropdown> dropdowns = new List<TMPro.TMP_Dropdown>();

    private void Start() {

    }
    public List<Type> usedCommands;
    public List<Type> usedModules;
    public void UpdateAvailableModuleCommands() {






        var commandTypes = this.GetType().Assembly.GetTypes().Where(val => typeof(MissionCommand).IsAssignableFrom(val) && val != typeof(MissionCommand) && val.GetCustomAttribute<CommandCathegory>() != null).ToList();


        usedModules = new List<Type>();
        usedModules.AddRange(this.GetType().Assembly.GetTypes().Where(val => typeof(Module).IsAssignableFrom(val) && val != typeof(Module) && val.GetCustomAttribute<ModuleName>() != null && loadedMission.modules.Contains(val.GetCustomAttribute<ModuleName>().name)));

        usedCommands = new List<Type>();
        for (int i = 0; i < loadedMission.modules.Count; i++) {
            var currentModuleName = loadedMission.modules[i];

            for (int j = 0; j < commandTypes.Count; j++) {
                var type = commandTypes[j];
                var cathegory = type.GetCustomAttribute<CommandCathegory>().cathegory;
                if(cathegory == currentModuleName) {
                    usedCommands.Add(type);
                }
            }
        }
        usedCommands.AddRange(commandTypes.Where(val => val.GetCustomAttribute<CommandCathegory>().cathegory == "Logic"));

        for (int i = 0; i < dropdowns.Count; i++) {
            dropdowns[i].ClearOptions();
            dropdowns[i].options.Add(new TMPro.TMP_Dropdown.OptionData(""));
        }



        for (int i = 0; i < usedCommands.Count; i++) {
            var commandType = usedCommands[i];
            var cathegory = (CommandCathegory)commandType.GetCustomAttribute(typeof(CommandCathegory));
            if (cathegory != null) {
                string cathegoryName = cathegory.cathegory;
                TMPro.TMP_Dropdown dropdown = null;
                for (int j = 0; j < dropdowns.Count; j++) {
                    if (cathegoryName == dropdowns[j].name) {
                        dropdown = dropdowns[j];
                        break;
                    }
                }
                if (dropdown == null) {
                    dropdown = Instantiate(dropdownPrefab, topContainer);
                    dropdown.GetComponent<DropdownCaller>().OnChange.AddListener(CreateCommand);
                    dropdown.name = cathegoryName;
                    dropdown.transform.Find("CathegoryLabel").GetComponent<TMPro.TMP_Text>().text = cathegoryName;
                    dropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(""));
                    dropdowns.Add(dropdown);
                }

                if(commandType.GetCustomAttribute<CommandName>() != null) {
                    dropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(commandType.GetCustomAttribute<CommandName>().name));
                } else {
                    Debug.LogError($"Command '{commandType.FullName}' has no 'CommandNameAttribute'!");
                }

            }
        }
    }
    private void OnEnable() {
        clicksSinceLastSave = 0;
        missionUIContainer.transform.localScale = Vector3.one;
    }

    private void Update() {
        if (Input.GetMouseButtonUp(0)) {
            clicksSinceLastSave++;
        }

        //var layouts = GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>();
        //for (int i = 0; i < layouts.Length; i++) {
        //LayoutRebuilder.MarkLayoutForRebuild(layouts[i].GetComponent<RectTransform>());
        //
        //}
        if (dragging) {
            dragContainer.anchoredPosition = new Vector2(Input.mousePosition.x, Input.mousePosition.y - Screen.height) / gameObject.GetComponentInParent<Canvas>().scaleFactor;
            //Set up the new Pointer Event
            var m_PointerEventData = new PointerEventData(EventSystem.current);
            //Set the Pointer Event Position to that of the game object
            m_PointerEventData.position = dragContainer.position;

            //Create a list of Raycast Results
            List<RaycastResult> results = new List<RaycastResult>();

            //Raycast using the Graphics Raycaster and mouse click position
            GetComponentInParent<GraphicRaycaster>().Raycast(m_PointerEventData, results);
            dragIndicator.gameObject.SetActive(false);
            bool isHoveringContainer = false;
            bool skip = false;
            for (int i = 0; i < results.Count; i++) {
                if (results[i].gameObject.GetComponent<CommandContainerUI>() != null) {
                    isHoveringContainer = true;
                    
                    if(dragIndicator.parent != results[i].gameObject.transform) {
                        dragIndicator.parent = results[i].gameObject.transform;
                    }

                    for (int j = 0; j < results[i].gameObject.transform.childCount; j++) {
                        RectTransform r = results[i].gameObject.transform.GetChild(j) as RectTransform;
                        if(r == dragIndicator) {
                            skip = true;
                            continue;
                        }
                        Debug.Log(r.rect.height);
                        dragContainer.anchoredPosition = new Vector2(Input.mousePosition.x, Input.mousePosition.y - Screen.height) / gameObject.GetComponentInParent<Canvas>().scaleFactor;
                       
                        if (r.position.y > dragContainer.position.y &&
                            r.position.y - (r.rect.height * gameObject.GetComponentInParent<Canvas>().scaleFactor)  < dragContainer.position.y) {

                            if(r.position.y - (r.rect.height * gameObject.GetComponentInParent<Canvas>().scaleFactor) * 0.5f > dragContainer.position.y) {
                                dragIndicator.SetSiblingIndex(j + 1 + (skip ? -1 : 0));

                            } else {
                                dragIndicator.SetSiblingIndex(j + (skip ? -1 : 0));

                            }
                            break;
                        }
                    }
                    LayoutRebuilder.MarkLayoutForRebuild(dragIndicator);

                    dragIndicator.gameObject.SetActive(true);
                    break;
                }
            }
            if (!isHoveringContainer) {
                dragIndicator.parent = transform.parent;
                dragIndicator.gameObject.SetActive(false);
            }
            if (Input.GetMouseButtonUp(0)) {
                if (dragIndicator.gameObject.activeInHierarchy) {
                    var dragedElement = dragContainer.GetChild(0);
                    LayoutRebuilder.MarkLayoutForRebuild(dragIndicator.transform.parent as RectTransform);
                    dragedElement.parent = dragIndicator.transform.parent;
                    dragedElement.SetSiblingIndex(dragIndicator.GetSiblingIndex());

                } else {
                    var item = dragContainer.GetChild(0);


                    //item.parent = MissionEditorHistory.main.transform;
                    Destroy(item.gameObject);


                    selected = null;
                }

                dragIndicator.parent = transform.parent;
                dragIndicator.gameObject.SetActive(false);
                dragging = false;
            }
        }
    }

    public int clicksSinceLastSave;

    public void Exit() {
        //if (clicksSinceLastSave >= 2) {
        //    //GeneralPopup.main.Show("Exit without saving?", "All unsaved changes will be lost", delegate () {
        //    //    gameObject.SetActive(false);
        //    //});
        //    GeneralPopup.main.Show("Exit without saving?", "All unsaved changes will be lost", delegate () {
        //        gameObject.SetActive(false);
        //    }, delegate () {
        //        
        //    });
        //} else {
            gameObject.SetActive(false);
        //}
    }

    private void OnDisable() {
        StopAllCoroutines();
        for (int i = missionUIContainer.childCount-1; i >= 0; i--) {
            Destroy(missionUIContainer.GetChild(i).gameObject);
        }
        for (int i = 0; i < dropdowns.Count; i++) {
            Destroy(dropdowns[i].gameObject);
        }
        dropdowns.Clear();
        MissionsListUI.main.gameObject.SetActive(true);

    }

}
