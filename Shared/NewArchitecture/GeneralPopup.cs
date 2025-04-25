using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GeneralPopup : MonoBehaviour
{
    public static GeneralPopup main;
    public TMPro.TMP_Text titleUI;
    public TMPro.TMP_Text messageUI;

    public UnityEngine.UI.Button okButton;
    public UnityEngine.UI.Button cancelButton;
    Callback okCallback;
    Callback cancelCallback;
    public RectTransform container;
    public RectTransform fieldsContainer;

    

    public delegate void Callback();

    public float timout = -1;
    private void Awake() {
        main = this;
    }

    private void Update() {
        if(timout > 0) {
            timout -= Time.deltaTime;
            if(timout <= 0) {
                container.gameObject.SetActive(false);

            }
        }
    }
    public void Show(string title, string message, Callback ok = null, Callback cancel = null) {
        this.titleUI.text = title;
        this.messageUI.text = message;
        cancelButton.gameObject.SetActive(cancel != null);
        okCallback = ok;
        cancelCallback = cancel;
        container.gameObject.SetActive(true);
        timout = -1;
    }
    public void Show(string title, string message, int timeout, Callback ok = null, Callback cancel = null) {
        this.titleUI.text = title;
        this.messageUI.text = message;
        this.timout = timeout;
        cancelButton.gameObject.SetActive(cancel != null);
        okCallback = ok;
        cancelCallback = cancel;
        container.gameObject.SetActive(true);
    }

    public void Show(string title, string message, string inputFieldName, Action<string> ok = null, Callback cancel = null) {
        this.titleUI.text = title;
        this.messageUI.text = message;
        cancelButton.gameObject.SetActive(cancel != null);
        
        var field = Instantiate(ProgramEditor.main.parameterPrefab, fieldsContainer);
        field.allowInlineDefine = true;
        field.collapsible = false;
        field.GetComponent<LayoutElement>().flow = LayoutElement.Flow.Break;
        field.Initialize(inputFieldName, typeof(string));
        okCallback = delegate () {
            ok.Invoke((string)field.holder.GetChild(0).GetComponent<UIProgramBlockInlineDefine>().GetValue());
        };
        cancelCallback = cancel;
        container.gameObject.SetActive(true);
    }


    public void OnOk() {
        okCallback?.Invoke();
        container.gameObject.SetActive(false);
    }
    public void OnCancel() {
        cancelCallback?.Invoke();
        container.gameObject.SetActive(false);
    }


}
