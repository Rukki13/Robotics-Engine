using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AutoMissionUI : MonoBehaviour
{
    public Toggle enableToggle;
    public InputField nameInput;
    public Dropdown typeDropdown;

    public Dropdown variableDropdown;
    public Dropdown operatorDropdown;
    //public Dropdown valueDropdown;
    public InputField valueField;

    public InputField missionName;


    public Automission automission;
    public void Initialize(Automission automission) {
        this.automission = automission;
        valueField.text = automission.condition.compValue;
        switch (automission.condition.compType) {
            case AutoMissionCondition.Startup:
            case AutoMissionCondition.Battery:
            case AutoMissionCondition.Idle:
                variableDropdown.gameObject.SetActive(false);
                //valueDropdown.gameObject.SetActive(false);

                break;
            case AutoMissionCondition.Variable:
                variableDropdown.gameObject.SetActive(true);
                //valueDropdown.gameObject.SetActive(true);
                throw new NotImplementedException("get variables");
                break;
            default:
                break;
        }
        nameInput.text = automission.name;
        typeDropdown.value = (int)automission.condition.compType;
        //valueDropdown.value = valueDropdown.options.FindIndex(val => val.text == automission.condition.compValue);
        operatorDropdown.value = (int)automission.condition.compOperator;
        missionName.text = automission.missionName;
        enableToggle.isOn = automission.enabled;
        Update();


    }

   
    private void Update() {
        switch (automission.condition.compType) {
            case AutoMissionCondition.Startup:
            case AutoMissionCondition.Battery:
            case AutoMissionCondition.Idle:
                variableDropdown.gameObject.SetActive(false);
                //valueDropdown.gameObject.SetActive(false);

                break;
            case AutoMissionCondition.Variable:
                variableDropdown.gameObject.SetActive(true);
                //valueDropdown.gameObject.SetActive(true);
                break;
            default:
                break;
        }
        automission.name = nameInput.text;
        automission.condition.compValue = valueField.text;
        automission.condition.compOperator = (CompareOperator)operatorDropdown.value;
        automission.condition.compType = (AutoMissionCondition)typeDropdown.value;
        automission.missionName = missionName.text;
        automission.enabled = enableToggle.isOn;

    }
}
