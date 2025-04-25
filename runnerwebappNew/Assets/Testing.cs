using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Testing : MonoBehaviour
{

    public bool startTest;
    public bool endTest;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (startTest) {
            startTest = false;
            StartCoroutine(TestCoroutine());
        }
    }

    IEnumerator TestCoroutine() {
        using (new WaitingPopupHandle("Testing...")) {
            while (!endTest) {
                yield return new WaitForEndOfFrame();
            }
        }
    }
}
