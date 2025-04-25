using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class AutoMissionsPopup : MonoBehaviour
{
    public AutoMissionConfig config;
    public AgvInfo current;
    public AutoMissionUI prefab;

    public RectTransform container;


    public List<AutoMissionUI> autoMissionUIs = new List<AutoMissionUI>();

    public Toggle enableToggle;
    public void Show(AgvInfo agvInfo) {
        current = agvInfo;
        gameObject.SetActive(true);
        enableToggle.isOn = current.autoMissions;
        FleetClient.main.GetAutoMissionConfig(current.id, Initialize);
    }

    void Initialize(AutoMissionConfig cfg) {
        config = cfg;
        for (int i = 0; i < config.automissions.Count; i++) {
            InstantiateUI(config.automissions[i]);
        }
    }


    private void InstantiateUI(Automission automission) {
        var asdf = Instantiate(prefab, container);
        asdf.Initialize(automission);
        autoMissionUIs.Add(asdf);
    }

    public void Add() {
        InstantiateUI(new Automission());
    }

    public void Remove(AutoMissionUI reference) {
        autoMissionUIs.Remove(reference);
        Destroy(reference.gameObject);
    }

    public void Save() {
        config.automissions = autoMissionUIs.Select(val => val.automission).ToList();
        current.autoMissions = enableToggle.isOn;
        FleetClient.main.SaveAutoMissionConfig(config, delegate(bool success) { });
        FleetClient.main.SaveAgv(current);
    }

    

    private void OnDisable() {
        autoMissionUIs.Clear();
        container.DestroyChildren();
    }
}
