using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MissionUIBlock : MonoBehaviour
{
    public TMPro.TMP_Text blockName;
    public RectTransform dragHandle;
    public RectTransform headder;
    public Image background;
    public MissionCommand cmd;

    public void OnClick() {
        MissionEditor.main.selected = this;
    }
    public void Initialize(MissionCommand cmd) {
        this.cmd = cmd;
        blockName.text = cmd.GetType().GetCustomAttribute<CommandName>().name;
        background.color = cmd.GetType().GetCustomAttribute<CommandName>().color;
        if (background.color == Color.clear) {
            try {
                background.color = MissionEditor.main.usedModules.First(val => val.GetCustomAttribute<ModuleName>().name == cmd.GetType().GetCustomAttribute<CommandCathegory>().cathegory).GetCustomAttribute<ModuleName>().color;
            }catch(Exception e) {
                background.color = new Color(0.2235294f, 0.5647059f, 0.8862745f, 1);
            }
        }
        cmd.uiBlock = this;
        cmd.Decompile();
    }

    void Start() {
        var trigger = dragHandle.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.BeginDrag;
        entry.callback.AddListener((data) => { StartDrag((PointerEventData)data); });
        trigger.triggers.Add(entry);
    }
    void StartDrag(PointerEventData e) {
        MissionEditor.main.StartDrag(this);
    }
    Dictionary<string, object> fields = new Dictionary<string, object>();


    public TMPro.TMP_Text AddLabel(string name) {
        if (name != null) {
            var label = Instantiate(MissionEditor.main.labelPrefab, headder);
            label.text = name;
            return label;
        } else { return null; }
    }
    public Toggle AddToggleField(string name, bool value) {
        AddLabel(name);
        var input = Instantiate(MissionEditor.main.toggleFieldPrefab, headder);
        input.isOn = value;
        if (name != null) { fields.TryAdd(name, input); }

        return input;
    }
    public TMPro.TMP_InputField AddTextField(string name, string value) {
        AddLabel(name);
        var input = Instantiate(MissionEditor.main.textFieldPrefab, headder);
        input.text = value;
        if (name != null) { fields.TryAdd(name, input); }

        return input;
    }
    public TMPro.TMP_InputField AddIntField(string name, int value) {
        AddLabel(name);
        var input = Instantiate(MissionEditor.main.intFieldPrefab, headder);
        input.text = value.ToString();
        if (name != null) { fields.TryAdd(name, input); }

        return input;
    }
    public TMPro.TMP_InputField AddFloatField(string name, float value) {
        AddLabel(name);
        var input = Instantiate(MissionEditor.main.floatFieldPrefab, headder);
        input.text = value.ToString();
        if (name != null) { fields.TryAdd(name, input); }

        return input;
    }
    public Button AddButton(string name) {
        AddLabel(name);
        var button = Instantiate(MissionEditor.main.buttonPrefab, headder);
        button.GetComponentInChildren<TMPro.TMP_Text>().text = name;
        return button;
    }
    public UnityEngine.UI.Slider AddSliderField(string name, float value, float min = 0, float max = 1) {
        AddLabel(name);
        var input = Instantiate(MissionEditor.main.sliderFieldPrefab, headder);
        input.value = value;
        if (name != null) { fields.TryAdd(name, input); }

        return input;
    }

    public TMPro.TMP_Dropdown AddDrowdownField(string name, string[] values, int value) {
        AddLabel(name);
        var input = Instantiate(MissionEditor.main.dropdownFieldPrefab, headder);
        for (int i = 0; i < values.Length; i++) {
            input.options.Add(new TMPro.TMP_Dropdown.OptionData(values[i]));
        }
        input.value = value;
        if(name != null) {  fields.TryAdd(name, input); }
        return input;
    }


    public RectTransform AddChildContainer() {
        var container = Instantiate(MissionEditor.main.commandContainerPrefab, this.transform);
        return container;
    }
    public void AddChildContainerSeperator(string seperatorName) {
        var seperator = Instantiate(MissionEditor.main.labelNamePrefab, this.transform);
        seperator.margin = new Vector4(55,0,0,0);
        seperator.text = seperatorName;
    }
    public string GetTextField(string name) {
        return ((TMPro.TMP_InputField)fields[name]).text;
    }
    public int GetIntField(string name) {
        return int.Parse(((TMPro.TMP_InputField)fields[name]).text);
    }
    public float GetFloatField(string name) {
        return float.Parse(((TMPro.TMP_InputField)fields[name]).text);
    }
    public float GetSliderField(string name) {
        return ((UnityEngine.UI.Slider)fields[name]).value;
    }
    public int GetDropdownField(string name) {
        return ((TMPro.TMP_Dropdown)fields[name]).value;
    }
    public bool GetToggleField(string name) {
        return ((Toggle)fields[name]).isOn;
    }

    public TMPro.TMP_InputField FindTextField(string name) {
        return ((TMPro.TMP_InputField)fields[name]);
    }
    public TMPro.TMP_InputField FindIntField(string name) {
        return ((TMPro.TMP_InputField)fields[name]);
    }
    public TMPro.TMP_InputField FindFloatField(string name) {
        return (((TMPro.TMP_InputField)fields[name]));
    }
    public Slider FindSliderField(string name) {
        return ((UnityEngine.UI.Slider)fields[name]);
    }
    public TMPro.TMP_Dropdown FindDropdownField(string name) {
        return ((TMPro.TMP_Dropdown)fields[name]);
    }
    public Toggle FindToggleField(string name) {
        return ((Toggle)fields[name]);
    }


}
