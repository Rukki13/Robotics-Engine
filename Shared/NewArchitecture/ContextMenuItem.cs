using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Shared
{
    public class ContextMenuItem : MonoBehaviour
    {
        public Image image;
        public TMPro.TMP_Text label;
        public ContextMenuData data;
        public void Initialize(ContextMenuData data)
        {
            this.data = data;
            image.sprite = data.sprite;
            label.text = data.text;
        }
        public void OnClick()
        {
            ContextMenuPopup.main.Hide();
            data.action?.Invoke();
        }

    }
}