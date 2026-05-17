using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.Shared
{
    public class UIInputComponentReference : UIInput
    {
        public TMPro.TMP_Text selectionName;
        public ContextMenu contextMenu;

        public RobotBehaviour value;

        public override void Initialize(Type type, IUIFieldLabel label)
        {
            base.Initialize(type, label);
        }

        public void OnContextClick()
        {
            contextMenu.options.Clear();
            var options = EnvironmentManager.main.activeEnvironment.GetComponentsInChildren(type);
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i] as RobotBehaviour;
                var action = new UnityEvent();
                action.AddListener(delegate ()
                {
                    SetValue(option);
                    OnChange();
                });
                contextMenu.options.Add(new ContextMenuData() { text = option.name, action = action });
            }
        }

        public void SetValue(RobotBehaviour value)
        {
            this.value = value;
            if (value != null)
            {
                selectionName.text = value.name;
            }
        }

        public override object GetValue()
        {
            return value;
        }

        public override void SetValue(object value)
        {
            this.value = value as RobotBehaviour;
            if (this.value == null)
            {
                selectionName.text = "Null";
            }
            else
            {
                selectionName.text = this.value.name;
            }
        }

    }
}