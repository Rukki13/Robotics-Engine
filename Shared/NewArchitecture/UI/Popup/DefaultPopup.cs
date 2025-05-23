using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public enum OptionPopupType {
    None,
    Accept,
    Cancel
}
public class DefaultPopup : MonoBehaviour
{
    public TMPro.TMP_Text title;
    public TMPro.TMP_Text message;

    public Button optionPrefab;




    public class PopupOption {
        public OptionPopupType optionType;


        public string name;
        public Func<bool> callback;
        public PopupOption(string name, Func<bool> callback, OptionPopupType optionType = OptionPopupType.None) {
            this.optionType = optionType;
            this.name = name;
            this.callback = callback;
        }
    }
   
    public RectTransform container;
    public RectTransform optionsContainer;


    public List<PopupOption> options = new List<PopupOption>();
    public void Show(string title, string message, List<PopupOption> options) {
        this.title.text = title;
        this.message.text = message;

        //options
        this.options = options;
        for (int i = 0; i < options.Count; i++) {
            var option = options[i];
            var currentOption = Instantiate(optionPrefab, optionsContainer);
            currentOption.GetComponentInChildren<TMPro.TMP_Text>().text = option.name;
            currentOption.onClick.AddListener(() => { if (option.callback()) { Destroy(gameObject); } });

        }
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.Return)) {
            var acceptOption = options.FirstOrDefault(val => val.optionType == OptionPopupType.Accept);
            if(acceptOption != null) {
                if (acceptOption.callback()) { Destroy(gameObject); }
            }
        }
        if (Input.GetKeyDown(KeyCode.Escape)) {
            var acceptOption = options.FirstOrDefault(val => val.optionType == OptionPopupType.Cancel);
            if (acceptOption != null) {
                if (acceptOption.callback()) { Destroy(gameObject); }
            }
        }
    }

    public void Close() {
        Destroy(gameObject);
    }



}
