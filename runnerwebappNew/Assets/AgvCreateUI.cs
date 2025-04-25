using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
public class AgvCreateUI : MonoBehaviour
{
    public TMP_InputField agvName;
    public TMP_InputField agvIp;

    private void OnEnable() {
        agvName.text = "";
        agvIp.text = "";

    }
    private void OnDisable() {
        
    }


    public void Create() {
        //if(agvName.text == "") { return; }
        //if (AgvsUI.main.agvList.Count(val => val.nametext.text == agvName.text) > 0) { return; }
        //
        //FleetClient.main.AddAgv(agvName.text, agvIp.text);
        //gameObject.SetActive(false);
        //AgvsUI.main.gameObject.SetActive(false);
        //AgvsUI.main.gameObject.SetActive(true);
    }
}
