using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DefaultPopup : MonoBehaviour
{
    public TMPro.TMP_Text title;
    public TMPro.TMP_Text message;

    public Button optionPrefab;
    public class PopupOption {
        public string name;
        public Func<bool> callback;
        public PopupOption(string name, Func<bool> callback) {
            this.name = name;
            this.callback = callback;
        }
    }
   
    public RectTransform container;
    public RectTransform optionsContainer;


    public void Show(string title, string message, List<PopupOption> options) {
        this.title.text = title;
        this.message.text = message;

        //options
        for (int i = 0; i < options.Count; i++) {
            var option = options[i];
            var currentOption = Instantiate(optionPrefab, optionsContainer);
            currentOption.GetComponentInChildren<TMPro.TMP_Text>().text = option.name;
            currentOption.onClick.AddListener(() => { if (option.callback()) { Destroy(gameObject); } });
        }
    }

    public void Close() {
        Destroy(gameObject);
    }



}
