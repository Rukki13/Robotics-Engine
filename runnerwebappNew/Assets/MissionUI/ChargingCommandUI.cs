using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;
public class ChargingCommandUI : CommandUI<AgvModule.ChargingCommand> {
    public TMP_InputField minCharge;
    public TMP_Dropdown positionDropdown;

    public override MissionCommand Compile() {
        try {
            crommad.minCharge = int.Parse(minCharge.text);

            if (positionDropdown.value > 0) {
                crommad.markerGuid = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Charger).ToArray()[positionDropdown.value - 1].guid;
            } else {
                crommad.markerGuid = "";
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }

        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;

        try {
            minCharge.text = crommad.minCharge.ToString();

            positionDropdown.options = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.LVL).Select(val => new TMP_Dropdown.OptionData(val.name)).Prepend(new TMP_Dropdown.OptionData("Nearest")).ToList();
            positionDropdown.value = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.LVL).ToList().FindIndex(val => val.guid == crommad.markerGuid) + 1;
        } catch (Exception e) {
            Debug.LogException(e);
        }

    }
}
