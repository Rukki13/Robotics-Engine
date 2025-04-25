using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class MissionCallUI : CommandUI<MissionCallCommand> {
    public TMP_Dropdown missionDropdown;

    public override MissionCommand Compile() {
        try {
            if (missionDropdown.value > 0) {
                crommad.missionName = MissionEditor.main.missionNames[missionDropdown.value - 1];
            } else {
                crommad.missionName = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }

        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;

        try {
            missionDropdown.options = MissionEditor.main.missionNames.Select(val => new TMP_Dropdown.OptionData(val)).Prepend(new TMP_Dropdown.OptionData("None")).ToList();
            missionDropdown.value = MissionEditor.main.missionNames.FindIndex(val => val == crommad.missionName) + 1;
        } catch (Exception e) {
            Debug.LogException(e);
        }

    }
}
