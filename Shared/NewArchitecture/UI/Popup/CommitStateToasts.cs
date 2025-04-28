using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CommitStateToasts : MonoBehaviour
{
    private static CommitStateToasts _main;
    public static CommitStateToasts main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<CommitStateToasts>();
            }

            return _main;
        }
    }
    public CommitStateToast commitStateToastPrefab;
    public RectTransform container;

    public CommitStateToast AddToast() {
        return Instantiate(commitStateToastPrefab, container);
    }



}
