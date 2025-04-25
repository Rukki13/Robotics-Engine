using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestCan : MonoBehaviour
{
    public THE_TruIO truio;
    public string method;
    public string data;
    public bool sendTestMessage;
    // Start is called before the first frame update
    void Start()
    {
        truio.AddListener("Error", asdf);
    }
    void asdf(byte[] data) {

    }
    // Update is called once per frame
    void Update()
    {
        if(sendTestMessage) {
            sendTestMessage = false;
            truio.Write(method, data);
        }
    }
}
