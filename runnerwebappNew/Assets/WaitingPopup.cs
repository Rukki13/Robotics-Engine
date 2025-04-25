using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaitingPopup : MonoBehaviour
{

    static  WaitingPopup _main;
    public static WaitingPopup main {
        get {
            if(_main == null) {
                _main = FindObjectOfType<WaitingPopup>(true);
            }
            return _main;
        }
    }
    public TMPro.TMP_Text textField;
    public RectTransform spinner;
    public void Show(string text = "") {
        textField.text = text;
        gameObject.SetActive(true);
    }
    private void Update() {
        spinner.Rotate(new Vector3(0, 0, Time.deltaTime * 240));
    }
    public void Hide() {
        gameObject.SetActive(false);
    }
}


public class WaitingPopupHandle : IDisposable {
    bool disposed;

    public WaitingPopupHandle(string message) {
        WaitingPopup.main.Show(message);
    }

    protected virtual void Dispose(bool disposing) {
        if (!disposed) {
            if (disposing) {
                WaitingPopup.main.Hide();
            }
        }
        disposed = true;
    }

    public void Dispose() {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}