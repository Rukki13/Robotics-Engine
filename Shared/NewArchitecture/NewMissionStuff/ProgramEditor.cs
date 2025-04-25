using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Analytics;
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




    [Serializable]
    public class ComponentFunction {
        public string name;
        public ParameterInfo[] parameters;
        public ComponentFunction(MethodInfo methodInfo) {
            var attr = methodInfo.GetCustomAttribute<ExportFunction>();
            name = attr.name;
            parameters = methodInfo.GetParameters();
        }

    }
    [Serializable]
    public class ComponentFunctions {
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

    public void LoadConfiguration(SerializedTransform configuration) {

        components = configuration.GatherComponents();
        for (int i = 0; i < componentMenus.Count; i++) {
            if (Application.isPlaying) {
                Destroy(componentMenus[i].gameObject);
            } else {
                DestroyImmediate(componentMenus[i].gameObject);
            }
        }
        componentMenus.Clear();
        variables.Clear();
        environmentObjects.Clear();
        environmentObjects.Add(new ProgramVariableReference() { type = typeof(EnvironmentPosition), name = "Pos1", variableType = ProgramVariableReference.VariableType.environmentObject, writeable = false, referenceId = "3w45w345w453" });
        environmentObjects.Add(new ProgramVariableReference() { type = typeof(EnvironmentPosition), name = "Pos2", variableType = ProgramVariableReference.VariableType.environmentObject, writeable = false, referenceId = "3w45w345w453" });
        environmentObjects.Add(new ProgramVariableReference() { type = typeof(EnvironmentPosition), name = "Pos3", variableType = ProgramVariableReference.VariableType.environmentObject, writeable = false, referenceId = "3w45w345w453" });
        variables.AddRange(environmentObjects);


        for (int i = 0; i < components.Count; i++) {
            var component = components[i];
            if (component.controllable) {
                var componentMenu = Instantiate(componentMenuPrefab, componentMenusContainer);
                componentMenu.Initialize(component);

                var fields = component.type.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(val => val.GetCustomAttribute(typeof(ExportVariable)) != null).ToList();
                List<ProgramVariableReference> currentVars = new List<ProgramVariableReference>();
                for (int j = 0; j < fields.Count; j++) {
                    currentVars.Add(new ProgramVariableReference(component,fields[j]) { variableType = ProgramVariableReference.VariableType.componentField});
                }
                variables.AddRange(currentVars.OrderBy(val => val.order));
                componentMenus.Add(componentMenu);
            }
        }

        for (int i = 0; i < localVariables.Count; i++) {
            localVariables[i].type = SerializationUtility.FindType(localVariables[i].typeName);
            if (localVariables[i].type == null) {
                localVariables[i].type = SerializationUtility.FindType(localVariables[i].typeName);
            }
        }
        variables.AddRange(localVariables);
        variableSelectionPopup.Initialize(variables);
    }

    public void LoadProgram(RobotProgram program) {
        variableSelectionPopup.Clear();
        localVariableDefinitions.Initialize(program.localVariables.Select(val => new ProgramVariableReference() { name = val.name, type = val.type, variableType = ProgramVariableReference.VariableType.local, typeName = val.type.FullName }).ToList());
        for (int i = programContainer.childCount -1; i >= 0; i--) {
            if (Application.isPlaying) {
                Destroy(programContainer.GetChild(i).gameObject);
            } else {
                DestroyImmediate(programContainer.GetChild(i).gameObject);
            }
        }
        if(program.subPrograms.Count == 0) {
            program.subPrograms.Add(new RobotSubProgram() { name = "Main" });
        }
        for (int i = 0; i < program.subPrograms.Count; i++) {
            Instantiate(subProgramPrefab, programContainer).Unpack(program.subPrograms[i]);
        }
    }

    public UIProgramBlock dragBlock;
    public void StartDrag(UIProgramBlock block) {
        dragBlock = block;
        dragIndicator.gameObject.SetActive(true);
        deleteHover.gameObject.SetActive(true);
        deleteHover.GetComponent<Image>().color = new Color(0, 0, 0, 0.25f);
    }


    public bool DEBUG_LoadConfiguration;
    public bool DEBUG_LoadProgram;
    public string DEBUG_Configuration;

    public RectTransform dragIndicator;
    // Start is called before the first frame update
    void Start()
    {
        if (Application.isPlaying) {
            DEBUG_LoadConfiguration = true;
            DEBUG_LoadProgram = true;
        }
    }

    public Vector2 DEBUGMousePos;
    public Rect DEBUGHoverRect;
    private void Awake() {
        

    }


    public UIProgramBlock CreateBlock( MethodInfo method, Transform parent = null) {
        var attr = method.GetCustomAttribute<ExportFunction>();

        UIProgramBlock newBlock;
        if (attr.customDisplay != null) {
            var customBlock = customBlocks.FirstOrDefault(val => val.GetComponent<UIProgramBlock>().GetType() == attr.customDisplay);
            if(customBlock == null) {
                Debug.LogError("Could not find custom block of type " + attr.customDisplay);
                customBlock = blockPrefab;
            }
            newBlock = Instantiate(customBlock, parent == null ? programContainer.GetComponentInChildren<UIRobotSubProgram>().functions.transform : parent);
        } else {
            newBlock = Instantiate(blockPrefab, parent == null ? programContainer.GetComponentInChildren<UIRobotSubProgram>().functions.transform : parent);
        }
        return newBlock;
    }
    public bool testPackUnpack;

    public bool DEBUGTEstenum;
    public EnumDropdown debugenumDropdown;

    public bool DEBUG_SerializeProgram;
    public bool DEBUG_DeserializeProgram;

    public string serializedProgram;

    public RobotProgramInfo programInfo;
    public void OnClickSaveProgram() {
        StartCoroutine(SaveProgram());
    }
    IEnumerator SaveProgram() {
        var program = new RobotProgram() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() }, localVariables = localVariableDefinitions.Pack() };
        yield return AgvClient.main.SaveSerializedProgram(programInfo.name, program.Serialize(), delegate (bool success) {
            if (success) {
                GeneralPopup.main.Show("Saving successful", $"Saved Program {programInfo.name}.");
            } else {
                GeneralPopup.main.Show("Saving failed", $"Did not save Program {programInfo.name}.");
            }
        });
    }
    // Update is called once per frame
    void Update()
    {
        main = this;
        if (DEBUGTEstenum) {
            DEBUGTEstenum = false;
            debugenumDropdown.Initialize(typeof(LogicController.ComparisonType));
        }
        if (DEBUG_SerializeProgram) {
            DEBUG_SerializeProgram = false;
            using (System.IO.TextWriter twriter = new System.IO.StringWriter()) {
                using (JsonTextWriter writer = new JsonTextWriter(twriter)) {
                    new RobotProgram() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() } , localVariables = localVariableDefinitions.Pack()}.Serialize(writer);
                }
                serializedProgram = twriter.ToString();
            }
            
        }
        if (DEBUG_DeserializeProgram) {
            DEBUG_DeserializeProgram = false;
            using (System.IO.TextReader treader = new System.IO.StringReader(serializedProgram)) {
                using (JsonTextReader reader = new JsonTextReader(treader)) {
                    reader.Read();
                    var program = RobotProgram.Deserialize(reader);
                    LoadProgram(program);
                }
            }
        }

        if (testPackUnpack) {
            testPackUnpack = false;

            LoadProgram(new RobotProgram() { subPrograms = new List<RobotSubProgram>() { programContainer.GetComponentInChildren<UIRobotSubProgram>().Pack() } });
            
        }
        if (DEBUG_LoadConfiguration) {
            DEBUG_LoadConfiguration = false;
            LoadConfiguration(ConfigurationUtillity.DeserializeConfiguration(DEBUG_Configuration));
        }
        if (DEBUG_LoadProgram) {
            DEBUG_LoadProgram = false;
            LoadProgram(new RobotProgram());
        }

        if(dragBlock != null) {
            var eventData = new PointerEventData(EventSystem.current);
            eventData.position = Input.mousePosition;
            var results = new List<RaycastResult>();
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
            if (hoverDelete) {
                var rect = (deleteHover as RectTransform).GetWorldRect();
                dragIndicator.localPosition = rect.position;
                results.Clear();
                deleteHover.GetComponent<Image>().color = new Color(1, 0, 0, 0.5f);
            } else {
                deleteHover.GetComponent<Image>().color = new Color(0, 0, 0, 0.25f);

            }
            if (results.Select(val => val.gameObject).Count(val => val == dragBlock.gameObject) > 0) {
                results.Clear();
            }
            for (int i = 0; i < results.Count; i++) {
                var current = results[i];
                var parameterHit = current.gameObject.GetComponent<UIProgramParameter>();
                if (parameterHit != null && dragBlock.VerifyDrop(parameterHit)) {
                    var rect = (parameterHit.holder.transform as RectTransform).GetWorldRect();

                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            dragIndicator.parent as RectTransform, // Or your canvas RectTransform
                            new Vector2(rect.x,rect.y ),
                            null, // null if Canvas is in Screen Space - Overlay
                                    out dragIndicatorPos
                        );
                    dragIndicator.localPosition = dragIndicatorPos;

                    if (Input.GetMouseButtonUp(0)) {
                        parameterHit.AddContent(1000, dragBlock);
                        dragBlock.gameObject.SetActive(true);
                    }
                    break;
                }
                var blockHit = current.gameObject.GetComponent<UIProgramBlock>();
                parameterHit = blockHit?.transform.GetComponentInParent<UIProgramParameter>();
                if (blockHit != null && dragBlock.VerifyDrop(parameterHit)) {

                        var rect = (blockHit.transform as RectTransform).GetWorldRect();
                    DEBUGHoverRect = rect;
                    DEBUGMousePos = Input.mousePosition;
                    Vector2 indicatorPos = rect.position;
                    bool insertAfter;
                    if(rect.y + rect.height*0.5f < Input.mousePosition.y) {
                        indicatorPos = new Vector2(rect.x, rect.y + rect.height);
                        insertAfter = false;
                    } else {
                        indicatorPos = new Vector2(rect.x, rect.y);
                        insertAfter = true;
                    }
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                                dragIndicator.parent as RectTransform, // Or your canvas RectTransform
                                indicatorPos,
                                null, // null if Canvas is in Screen Space - Overlay
                                        out dragIndicatorPos
                            );

                    if (Input.GetMouseButtonUp(0)){
                        int insertIndex = blockHit.transform.GetSiblingIndex();
                        if(dragBlock.transform.parent == blockHit.transform.parent && dragBlock.transform.GetSiblingIndex() < blockHit.transform.GetSiblingIndex()) {
                            insertIndex -= 1;
                        }
                        if (insertAfter) {
                            insertIndex += 1;
                        }
                        parameterHit.AddContent(insertIndex, dragBlock);
                        dragBlock.gameObject.SetActive(true);

                    }
                    dragIndicator.localPosition = dragIndicatorPos;
                    break;
                }
            }
            if (Input.GetMouseButtonUp(0)) {

                if (!dragBlock.gameObject.activeSelf || hoverDelete) {
                    Destroy(dragBlock.gameObject);
                }
                dragBlock = null;
                dragIndicator.gameObject.SetActive(false);
                deleteHover.gameObject.SetActive(false);

            }
        }
        if (Input.GetMouseButtonUp(0)) {
            var eventData = new PointerEventData(EventSystem.current);
            eventData.position = Input.mousePosition;
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            for (int i = 0; i < results.Count; i++) {
                var current = results[i];
            }

        }
    }
}
