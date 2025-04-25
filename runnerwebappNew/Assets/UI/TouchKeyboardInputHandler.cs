using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Windows;

public class TouchKeyboardInputHandler : MonoBehaviour
{

    public TMP_InputField currentInput;
    TouchScreenKeyboard currentKeyboard = null;

    private void Update() {
        if (TouchScreenKeyboard.isSupported) {
            var selectedInput = EventSystem.current.currentSelectedGameObject?.GetComponent<TMP_InputField>();

            if (selectedInput != null) {
                if (currentInput != selectedInput) {
                    currentInput = selectedInput;
                    if (currentKeyboard != null) {
                        currentKeyboard.active = false;
                    }
                    switch (currentInput.contentType) {
                        case TMP_InputField.ContentType.Standard:
                        case TMP_InputField.ContentType.Autocorrected:
                        case TMP_InputField.ContentType.Custom:
                        case TMP_InputField.ContentType.Name:
                        case TMP_InputField.ContentType.Alphanumeric:
                        case TMP_InputField.ContentType.Password:
                            currentKeyboard = TouchScreenKeyboard.Open(currentInput.text, TouchScreenKeyboardType.Default);
                            break;
                        case TMP_InputField.ContentType.Pin:
                        case TMP_InputField.ContentType.IntegerNumber:
                            currentKeyboard = TouchScreenKeyboard.Open(currentInput.text, TouchScreenKeyboardType.NumberPad);
                            break;
                        case TMP_InputField.ContentType.DecimalNumber:
                            currentKeyboard = TouchScreenKeyboard.Open(currentInput.text, TouchScreenKeyboardType.DecimalPad);
                            break;
                        case TMP_InputField.ContentType.EmailAddress:
                            currentKeyboard = TouchScreenKeyboard.Open(currentInput.text, TouchScreenKeyboardType.EmailAddress);
                            break;
                        default:
                            currentKeyboard = TouchScreenKeyboard.Open(currentInput.text, TouchScreenKeyboardType.Default);
                            break;
                    }
                    currentKeyboard.text = currentInput.text;

                }
            } else {
                currentInput = null;
                if (currentKeyboard != null) {
                    currentKeyboard.active = false;
                    currentKeyboard = null;
                }
            }
            if (currentKeyboard != null) {
                switch (currentKeyboard.status) {
                    case TouchScreenKeyboard.Status.Visible:
                        break;
                    case TouchScreenKeyboard.Status.Done:
                        currentInput.text = currentKeyboard.text;
                        EventSystem.current.SetSelectedGameObject(null);
                        currentKeyboard = null;
                        break;
                    case TouchScreenKeyboard.Status.Canceled:
                    case TouchScreenKeyboard.Status.LostFocus:
                        currentKeyboard = null;
                        EventSystem.current.SetSelectedGameObject(null);
                        break;
                    default:
                        break;
                }

            }

        }
       if(currentInput != null && currentKeyboard != null){
           currentInput.text = currentKeyboard.text;
       }
    }

}
