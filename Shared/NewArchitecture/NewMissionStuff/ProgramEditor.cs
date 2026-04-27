using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using TruOS.Shared.Features.AppData;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[ExecuteInEditMode]
public class ProgramEditor : MonoBehaviour
{
    public static ProgramEditor main;
    public VariableSelectionPopup variableSelectionPopup;
    public List<SerializedComponent> components;
    public List<ProgramVariableReference> variables;
    public List<ProgramVariableReference> localVariables;

    public TMPro.TMP_Text programName;

    [Serializable]
    public class ComponentFunction
    {
        public string name;
        public ParameterInfo[] parameters;
        public ComponentFunction(MethodInfo methodInfo)
        {
            ExportFunction attr = methodInfo.GetCustomAttribute<ExportFunction>();
            name = attr.name;
            parameters = methodInfo.GetParameters();
        }
    }

    [Serializable]
    public class ComponentFunctions
    {
        public string id;
        public List<ComponentFunction> functions = new List<ComponentFunction>();
    }

    public UIComponentMenu componentMenuPrefab;
    public RectTransform componentMenusContainer;
    public RectTransform programContainer;
    public List<UIComponentMenu> componentMenus = new List<UIComponentMenu>();
    public UIRobotSubProgram subProgramPrefab;
    public UIProgramBlock blockPrefab;
    public UIProgramVariableReference variablePrefab;
    public UIProgramParameter parameterPrefab;
    public UIProgramSetVariable defineVariablePrefab;


    public UIProgramBlock selectedBlock;
    public UIProgramParameter selectedParameter;

    public UIProgramBlockInlineDefine inlineDefinePrefab;

    public RectTransform deleteHover;

    public List<UIProgramBlock> customBlocks = new List<UIProgramBlock>();

    public ProgramDetailView detailView;
    public UIVariableDefinitions localVariableDefinitions;

    public List<ProgramVariableReference> environmentObjects = new List<ProgramVariableReference>();

    public UIRobotSubProgram programEntryPoint;

    public ProgramController connectedRobot;

    public UIProgramBlock dragBlock;
    public bool DEBUG_LoadProgram;

    public RectTransform dragIndicator;

    public Vector2 DEBUGMousePos;
    public Rect DEBUGHoverRect;
    public bool testPackUnpack;

    public bool DEBUGTEstenum;
    public EnumDropdown debugenumDropdown;

    public bool DEBUG_SerializeProgram;
    public bool DEBUG_DeserializeProgram;

    public string serializedProgram;

    public RobotProgramInfo programInfo;


    public Button pauseButton;
    public Button pausePlayButton;
    void Start()
    {
        if (Application.isPlaying)
        {
            DEBUG_LoadProgram = true;
        }
    }

    private void Awake()
    {


    }


    void Update()
    {
        main = this;
        if (DEBUGTEstenum)
        {
            DEBUGTEstenum = false;
            debugenumDropdown.Initialize(typeof(LogicController.ComparisonType));
        }
        if (DEBUG_SerializeProgram)
        {
            DEBUG_SerializeProgram = false;
            using (TextWriter twriter = new StringWriter())
            {
                using (JsonTextWriter writer = new JsonTextWriter(twriter))
                {
                    new RobotProgram() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() }, localVariables = localVariableDefinitions.Pack() }.Serialize(writer);
                }
                serializedProgram = twriter.ToString();
            }

        }
        if (DEBUG_DeserializeProgram)
        {
            DEBUG_DeserializeProgram = false;
            using (TextReader treader = new StringReader(serializedProgram))
            {
                using (JsonTextReader reader = new JsonTextReader(treader))
                {
                    reader.Read();
                    RobotProgram program = RobotProgram.Deserialize(reader);
                    LoadProgram(program);
                }
            }
        }

        if (testPackUnpack)
        {
            testPackUnpack = false;

            LoadProgram(new RobotProgram() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() } });

        }
        //if (DEBUG_LoadConfiguration) {
        //    DEBUG_LoadConfiguration = false;
        //    LoadConfiguration(ConfigurationUtillity.DeserializeConfiguration(DEBUG_Configuration));
        //}
        if (DEBUG_LoadProgram)
        {
            DEBUG_LoadProgram = false;
            LoadProgram(new RobotProgram());
        }

        if (dragBlock != null)
        {
            PointerEventData eventData = new PointerEventData(EventSystem.current);
            eventData.position = Input.mousePosition;
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            //if (Input.GetMouseButtonUp(0)) {
            //   
            //    for (int i = 0; i < results.Count; i++) {
            //        var current = results[i];
            //        var parameterHit = current.gameObject.GetComponent<UIProgramParameter>();
            //        if (parameterHit != null) {
            //            dragBlock.transform.parent = parameterHit.holder;
            //            break;
            //        }
            //    }
            //    dragBlock = null;
            //    dragIndicator.gameObject.SetActive(false);
            //}

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                           dragIndicator.parent as RectTransform, // Or your canvas RectTransform
                           Input.mousePosition,
                           null, // null if Canvas is in Screen Space - Overlay
                                   out Vector2 dragIndicatorPos
                       );
            dragIndicator.localPosition = dragIndicatorPos;
            bool hoverDelete = results.Select(val => val.gameObject).Contains(deleteHover.gameObject);
            if (hoverDelete)
            {
                Rect rect = (deleteHover as RectTransform).GetWorldRect();
                dragIndicator.localPosition = rect.position;
                results.Clear();
                deleteHover.GetComponent<Image>().color = new Color(1, 0, 0, 0.5f);
            }
            else
            {
                deleteHover.GetComponent<Image>().color = new Color(0, 0, 0, 0.25f);

            }
            if (results.Select(val => val.gameObject).Count(val => val == dragBlock.gameObject) > 0)
            {
                results.Clear();
            }
            for (int i = 0; i < results.Count; i++)
            {
                RaycastResult current = results[i];
                UIProgramParameter parameterHit = current.gameObject.GetComponent<UIProgramParameter>();
                if (parameterHit != null && dragBlock.VerifyDrop(parameterHit))
                {
                    Rect rect = (parameterHit.holder.transform as RectTransform).GetWorldRect();

                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            dragIndicator.parent as RectTransform, // Or your canvas RectTransform
                            new Vector2(rect.x, rect.y),
                            null, // null if Canvas is in Screen Space - Overlay
                                    out dragIndicatorPos
                        );
                    dragIndicator.localPosition = dragIndicatorPos;

                    if (Input.GetMouseButtonUp(0))
                    {
                        parameterHit.AddContent(1000, dragBlock);
                        dragBlock.gameObject.SetActive(true);
                    }
                    break;
                }
                UIProgramBlock blockHit = current.gameObject.GetComponent<UIProgramBlock>();
                parameterHit = blockHit?.transform.GetComponentInParent<UIProgramParameter>();
                if (blockHit != null && dragBlock.VerifyDrop(parameterHit))
                {

                    Rect rect = (blockHit.transform as RectTransform).GetWorldRect();
                    DEBUGHoverRect = rect;
                    DEBUGMousePos = Input.mousePosition;
                    Vector2 indicatorPos = rect.position;
                    bool insertAfter;
                    if (rect.y + rect.height * 0.5f < Input.mousePosition.y)
                    {
                        indicatorPos = new Vector2(rect.x, rect.y + rect.height);
                        insertAfter = false;
                    }
                    else
                    {
                        indicatorPos = new Vector2(rect.x, rect.y);
                        insertAfter = true;
                    }
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                                dragIndicator.parent as RectTransform, // Or your canvas RectTransform
                                indicatorPos,
                                null, // null if Canvas is in Screen Space - Overlay
                                        out dragIndicatorPos
                            );

                    if (Input.GetMouseButtonUp(0))
                    {
                        int insertIndex = blockHit.transform.GetSiblingIndex();
                        if (dragBlock.transform.parent == blockHit.transform.parent && dragBlock.transform.GetSiblingIndex() < blockHit.transform.GetSiblingIndex())
                        {
                            insertIndex -= 1;
                        }
                        if (insertAfter)
                        {
                            insertIndex += 1;
                        }
                        parameterHit.AddContent(insertIndex, dragBlock);
                        dragBlock.gameObject.SetActive(true);

                    }
                    dragIndicator.localPosition = dragIndicatorPos;
                    break;
                }
            }
            if (Input.GetMouseButtonUp(0))
            {

                if (!dragBlock.gameObject.activeSelf || hoverDelete)
                {
                    Destroy(dragBlock.gameObject);
                }
                dragBlock = null;
                dragIndicator.gameObject.SetActive(false);
                deleteHover.gameObject.SetActive(false);

            }
        }
        if (Input.GetMouseButtonUp(0))
        {
            PointerEventData eventData = new PointerEventData(EventSystem.current);
            eventData.position = Input.mousePosition;
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            for (int i = 0; i < results.Count; i++)
            {
                RaycastResult current = results[i];
            }

        }

        if (safePlayButton != null)
        {
            if (!safeplayActive)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    var p = new PointerEventData(EventSystem.current);
                    p.position = Input.mousePosition;
                    List<RaycastResult> results = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(p, results);
                    if (results.Count(val => val.gameObject == safePlayButton.gameObject) > 0)
                    {
                        safeplayActive = true;
                        OnClickPlay();
                    }
                }
            }
        }

        if (safeplayActive)
        {
            if (Input.GetMouseButtonUp(0))
            {
                safeplayActive = false;
                ((IProgramControll)connectedRobot).Stop();
            }
        }


        if (connectedRobot != null)
        {

            if (connectedRobot.isPaused)
            {
                pauseButton.gameObject.SetActive(false);
                pausePlayButton.gameObject.SetActive(true);
            }
            else
            {
                pauseButton.gameObject.SetActive(true);
                pausePlayButton.gameObject.SetActive(false);
            }
        }
    }
    public bool safeplayActive;
    public Button safePlayButton;

    public void LoadConfiguration(RobotConrigurationRoot configuration)
    {
        if (!configuration)
        {
            Debug.LogError("The configuration is null");
            return;
        }
        connectedRobot = configuration.GetComponent<ProgramController>();
        if (!connectedRobot)
        {
            Debug.LogError("The connected robot is null");
            return;
        }

        for (int i = 0; i < componentMenus.Count; i++)
        {
            if (Application.isPlaying)
            {
                Destroy(componentMenus[i].gameObject);
            }
            else
            {
                DestroyImmediate(componentMenus[i].gameObject);
            }
        }
        componentMenus.Clear();

        RobotBehaviour[] components = configuration.GetComponentsInChildren<RobotBehaviour>();
        this.components = ConfigurationUtillity.SerializeConfigurationV2(configuration.GetComponent<RobotTransform>(), typeof(Configurable)).ToList();

        List<ProgramFunctionEntry> discoveredFunctions = new();
        for (int i = 0; i < components.Length; i++)
        {
            RobotBehaviour component = components[i];
            if (component.controllable)
            {
                UIComponentMenu componentMenu = Instantiate(componentMenuPrefab, componentMenusContainer);
                componentMenu.Initialize(component.GetType(), component.name);

                List<FieldInfo> fields = component.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Where(val => val.GetCustomAttribute(typeof(ExportVariable)) != null).ToList();
                List<ProgramVariableReference> currentVars = new();
                for (int j = 0; j < fields.Count; j++)
                {
                    currentVars.Add(new ProgramVariableReference(component.GetType(), component.name, fields[j]) { variableType = ProgramVariableReference.VariableType.componentField });
                }
                variables.AddRange(currentVars.OrderBy(val => val.order));

                Type componentType = component.GetType();
                IEnumerable<MethodInfo> methods = componentType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.GetCustomAttribute<ExportFunction>() != null)
                    .OrderBy(m => m.GetCustomAttribute<ExportFunction>().order);
                foreach (MethodInfo method in methods)
                {
                    discoveredFunctions.Add(new ProgramFunctionEntry(component.name, componentType, method));
                }

                componentMenus.Add(componentMenu);
            }
        }

        PushConfigurationToAppData(discoveredFunctions);
    }

    private void PushConfigurationToAppData(List<ProgramFunctionEntry> functions)
    {
        if (!Application.isPlaying) return;
        AppPersistentData.Program?.SetConfiguration(variables.ToList(), functions);
    }

    private void ClearConfigurationFromAppData()
    {
        if (!Application.isPlaying) return;
        AppPersistentData.Program?.ClearConfiguration();
    }

    private void OnDestroy()
    {
        ClearConfigurationFromAppData();
    }

    public void LoadProgram(string serializedProgram)
    {
        using TextReader treader = new StringReader(serializedProgram);
        using JsonTextReader reader = new(treader);
        reader.Read();
        RobotProgram program = RobotProgram.Deserialize(reader);
        LoadProgram(program);
    }

    public void LoadProgram(RobotProgram program)
    {
        LoadConfiguration(FindAnyObjectByType<RobotConrigurationRoot>());
        variableSelectionPopup.Clear();
        localVariableDefinitions.Initialize(program.localVariables.Select(val => new ProgramVariableReference() { name = val.name, type = val.type, variableType = ProgramVariableReference.VariableType.local, typeName = val.type.FullName }).ToList());
        for (int i = programContainer.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
            {
                Destroy(programContainer.GetChild(i).gameObject);
            }
            else
            {
                DestroyImmediate(programContainer.GetChild(i).gameObject);
            }
        }
        programName.text = string.IsNullOrEmpty(program.name) ? "Untitled" : program.name;

        if (program.subPrograms.Count == 0)
        {
            program.subPrograms.Add(new RobotSubProgram() { name = "Main" });
        }
        for (int i = 0; i < program.subPrograms.Count; i++)
        {
            Instantiate(subProgramPrefab, programContainer).Unpack(program.subPrograms[i]);
        }
    }

    public void StartDrag(UIProgramBlock block)
    {
        dragBlock = block;
        dragIndicator.gameObject.SetActive(true);
        deleteHover.gameObject.SetActive(true);
        deleteHover.GetComponent<Image>().color = new Color(0, 0, 0, 0.25f);
    }

    public UIProgramBlock CreateBlock(MethodInfo method, Transform parent = null)
    {
        ExportFunction attr = method.GetCustomAttribute<ExportFunction>();

        UIProgramBlock newBlock;
        if (attr.customDisplay != null)
        {
            UIProgramBlock customBlock = customBlocks.FirstOrDefault(val => val.GetComponent<UIProgramBlock>().GetType() == attr.customDisplay);
            if (customBlock == null)
            {
                Debug.LogError("Could not find custom block of type " + attr.customDisplay);
                customBlock = blockPrefab;
            }
            newBlock = Instantiate(customBlock, parent == null ? programContainer.GetComponentInChildren<UIRobotSubProgram>().functions.transform : parent);
        }
        else
        {
            newBlock = Instantiate(blockPrefab, parent == null ? programContainer.GetComponentInChildren<UIRobotSubProgram>().functions.transform : parent);
        }
        return newBlock;
    }

    public void OnClickOpenProgram()
    {
        FileExplorer.main.ShowOpen("Open Program", "Programs", new string[] { "tpp" }, delegate (bool success, string serializedProgram)
        {
            if (success)
            {
                LoadProgram(serializedProgram);
            }
        });
    }

    public void OnClickSaveProgram()
    {
        SaveProgram();
    }

    public void OnClickPlay()
    {
        StopCoroutine(nameof(PlayCurrentProgram));
        StartCoroutine(PlayCurrentProgram());

        //connectedRobot.AddProgramToQueueByName(programName.text);
        //connectedRobot.Play();
    }

    public void OnClickPlayFromHere()
    {
        StopCoroutine(nameof(PlayCurrentProgram));
        StartCoroutine(PlayCurrentProgram(true));

    }

    IEnumerator PlayCurrentProgram(bool playFromSelection = false)
    {
        RobotProgram program = new RobotProgram() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() }, localVariables = localVariableDefinitions.Pack() };
        program.name = programName.text;
        string playFromGuid = "";
        if (playFromSelection && selectedBlock != null)
        {
            playFromGuid = ">" + selectedBlock.guid;
        }
        yield return Cluster.main.SaveFile("Programs/UnsavedProgram.tpp", program.Serialize(), delegate (bool success)
        {
            if (success)
            {
                connectedRobot.AddProgramToQueueByName("UnsavedProgram" + playFromGuid);
                connectedRobot.Play();
            }
        });
    }


    public void Duplicate()
    {
        if (selectedBlock != null)
        {

            var c = selectedBlock.Pack() as ProgramFunction;
            var copy = ProgramEditor.main.CreateBlock(c.method, selectedBlock.transform.parent);
            copy.Unpack(c);
            foreach (var item in copy.GetComponentsInChildren<UIProgramBlock>())
            {
                item.guid = Guid.NewGuid().ToString();
            }
        }
    }


    public void OnClickPause()
    {
        connectedRobot.Pause();

    }

    public void OnClickStop()
    {
        ((IProgramControll)connectedRobot).Stop();

    }

    public void OnClickNewProgram()
    {
        LoadProgram(new RobotProgram());
    }

    void SaveProgram()
    {
        RobotProgram program = new() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() }, localVariables = localVariableDefinitions.Pack() };

        FileExplorer.main.ShowSaveWithCallback("Save Program", "Programs", programName.text, new string[] { "tpp" }, delegate (string savePath)
        {
            program.name = Path.GetFileNameWithoutExtension(savePath);
            programName.text = program.name;
            return program.Serialize();
        });
    }
}
