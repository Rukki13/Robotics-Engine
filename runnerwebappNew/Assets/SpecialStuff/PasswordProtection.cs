using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PasswordProtection : MonoBehaviour
{

    public TMPro.TMP_InputField inputField;
    public TMPro.TMP_Text message;
    // Start is called before the first frame update
    void Start()
    {
#if UNITY_EDITOR
        gameObject.SetActive(false);

#endif
        StartCoroutine(LoginRoutine(false));

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Submit() {
        StartCoroutine(LoginRoutine(true));

    }

    public IEnumerator LoginRoutine(bool showFailMsg) {
        yield return FleetClient.main.CheckPassword(inputField.text, delegate(bool success) {
            if(success) {
                gameObject.SetActive(false);
            } else {
                if (showFailMsg) {
                    message.text = "Failed to login";
                }
            }
        });

    }
}
