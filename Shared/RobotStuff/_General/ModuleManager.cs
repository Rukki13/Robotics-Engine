using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class ModuleManager : MonoBehaviour
{
    public static ModuleManager main;


    public Dictionary<string, Type> moduleRealtimeCommandTypes = new Dictionary<string, Type>();

    public List<ModuleRealtimeInfo> realtimeInfos = new List<ModuleRealtimeInfo>();
    public List<string> moduleTypeNames = new List<string>();
    public Module[] activeModules;

    private void Awake() {
        main = this;
    }


    public void Initialize() {
        moduleRealtimeCommandTypes = typeof(ModuleRealtimeControll).Assembly.GetTypes().Where(val => val.IsSubclassOf(typeof(ModuleRealtimeControll))).ToDictionary(val => val.Name);

        UpdateActiveModules();
    }


    void UpdateActiveModules() {
        activeModules = FindObjectsOfType<Module>(false);
        realtimeInfos = activeModules.Select(val => val._realtimeInfo).ToList();
    }

    public void Update() {
        UpdateActiveModules();
        var modulesType = activeModules.Select(val => val.GetType()).ToList();
        var modulesAll = new List<string>();
        for (int i = 0; i < modulesType.Count; i++) {
            var currentType = modulesType[i];
            while (currentType != typeof(Module)) {
                if (currentType.GetCustomAttribute<ModuleName>() != null) {
                    modulesAll.Add(currentType.GetCustomAttribute<ModuleName>().name);
                }
                currentType = currentType.BaseType;
            }

        }
        moduleTypeNames = modulesAll;
    }

    public void Verify() {

    }


    public string GetModuleList() {
        return string.Join(",", GameObject.FindObjectsOfType<Module>(false).Select(val => val.GetType().FullName));
    }

    public List<ModuleRealtimeInfo> GetRealtimeInfo() {
        return realtimeInfos;
    }

    public void ExecuteRealtimeCommand(DateTime sendTime, ModuleRealtimeControll cmd) {
        for (int i = 0; i < activeModules.Length; i++) {
            if (activeModules[i].id == cmd.id) {
                activeModules[i].ExecuteRealtimeCommand(sendTime, cmd);
            }
        }
    }

}

