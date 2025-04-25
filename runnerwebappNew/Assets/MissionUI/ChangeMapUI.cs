using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class ChangeMapUI : CommandUI<AgvModule.ChangeMapCommand> {
    public TMP_Dropdown positionDropdown;

    public override MissionCommand Compile() {
        try {
            if (positionDropdown.value > 0) {
                crommad.mapId = MissionEditor.main.maps[positionDropdown.value - 1].id;
            } else {
                crommad.mapId = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }

        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;


        try {
            positionDropdown.options = MissionEditor.main.maps.Select(val => new TMP_Dropdown.OptionData(val.name)).Prepend(new TMP_Dropdown.OptionData("None")).ToList();
            positionDropdown.value = MissionEditor.main.maps.FindIndex(val => val.id == crommad.mapId) + 1;
        } catch (Exception e) {
            Debug.LogException(e);
        }

    }
}
