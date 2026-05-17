using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Shared
{
    public class ContextMenu : MonoBehaviour
    {
        public TMPro.TMP_Text title;
        public List<ContextMenuData> options;

        public void Initialize(string name)
        {
            title.text = name;
        }
        public void Show()
        {
            OnClick.Invoke();
            ContextMenuPopup.main.Show(this);
        }

        public void AddOption(ContextMenuData option)
        {
            options.Add(option);
        }

        public UnityEvent OnClick = new UnityEvent();

        public void Hide()
        {
        }

    }

    [Serializable]
    public class ContextMenuData
    {
        public string text;
        public Sprite sprite;
        public UnityEngine.Events.UnityEvent action;
    }
}