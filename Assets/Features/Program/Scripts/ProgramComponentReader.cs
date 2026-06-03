using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TruOS.Features.AppData;
using UnityEngine;

namespace TruOS.Features.Features.Program
{
    public class ProgramComponentReader : MonoBehaviour
    {
        #region Unity Lifecycle
        void Start()
        {
            RobotBehaviour[] components = GetComponentsInChildren<RobotBehaviour>();
            List<ProgramExportedComponent> componentEntries = new();
            for (int i = 0; i < components.Length; i++)
            {
                RobotBehaviour robotBehaviour = components[i];
                if (!robotBehaviour || !robotBehaviour.Controllable) continue;

                // Component
                Type componentType = robotBehaviour.GetType();

                // Fields
                FieldInfo[] fieldInfos = componentType
                    .GetFields(BindingFlags.Public | BindingFlags.Instance)
                    .Where(val => val.GetCustomAttribute(typeof(ExportVariable)) != null)
                    .OrderBy(val => val.GetCustomAttribute<ExportVariable>().order)
                    .ToArray();
                ProgramExportedField[] fieldEntries = null;
                if (fieldInfos.Length != 0)
                {
                    fieldEntries = new ProgramExportedField[fieldInfos.Length];
                    for (int j = 0; j < fieldEntries.Length; j++)
                        fieldEntries[j] = new ProgramExportedField(fieldInfos[j], new Access(true, true));
                }

                // Methods
                MethodInfo[] methodInfos = componentType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(val => val.GetCustomAttribute<ExportFunction>() != null)
                    .OrderBy(val => val.GetCustomAttribute<ExportFunction>().Order)
                    .ToArray();
                ProgramExportedMethod[] methodEntries = null;
                if (methodInfos.Length != 0)
                {
                    methodEntries = new ProgramExportedMethod[methodInfos.Length];
                    for (int j = 0; j < methodEntries.Length; j++)
                        methodEntries[j] = new ProgramExportedMethod(methodInfos[j], new(true, true), robotBehaviour);
                }

                if (fieldEntries != null || methodEntries != null)
                    componentEntries.Add(new ProgramExportedComponent(robotBehaviour, componentType, fieldEntries, methodEntries));
            }

            AppPersistentData.Program.AddToComponentList(componentEntries);
        }

        void OnDestroy()
        {
            if (!Application.isPlaying || !AppPersistentData.Program) return;
            
            AppPersistentData.Program.ClearComponentList();
        }
        #endregion
    }
}