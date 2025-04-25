using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PopupManager : MonoBehaviour {

    private static PopupManager _main;
    public static PopupManager main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<PopupManager>(true);
            }
            return _main;
        }
    }
    [SerializeField]
    private DefaultPopup defaultPopupPrefab;

    public DefaultPopup GetDefaultPopup() { return Instantiate(defaultPopupPrefab, transform); }

}
