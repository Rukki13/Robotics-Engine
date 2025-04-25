using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class GotoPositionUI : CommandUI<AgvModule.MoveToPositionCommand> {
    //public TMP_InputField x;
    //public TMP_InputField y;
    //public TMP_InputField rot;
    public TMP_Dropdown positionDropdown;

    public override MissionCommand Compile() {
        // crommad.translation.x = float.Parse(x.text);
        // crommad.translation.y = float.Parse(y.text);
        //crommad.rotation = float.Parse(rot.text);
        try {
            if(positionDropdown.value > 0) {
                crommad.positionGuid = MissionEditor.main.mapPositionsAlphabetic[positionDropdown.value - 1].guid;
            } else {
                crommad.positionGuid = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }

        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;

       // x.text = crommad.translation.x.ToString();
       // y.text = crommad.translation.y.ToString();
       // rot.text = crommad.rotation.ToString();

        try {
            positionDropdown.options = MissionEditor.main.mapPositionsAlphabetic.Select(val => new TMP_Dropdown.OptionData(val.name)).Prepend(new TMP_Dropdown.OptionData("None")).ToList();
            positionDropdown.value = MissionEditor.main.mapPositionsAlphabetic.FindIndex(val => val.guid == crommad.positionGuid) +1;
        } catch (Exception e){
            Debug.LogException(e);
        }

    }
}
