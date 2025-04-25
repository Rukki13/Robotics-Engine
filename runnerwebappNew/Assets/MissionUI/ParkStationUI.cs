using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System;

public class ParkStationUI : CommandUI<HookModule.ParkRackCommand> {
    public TMP_Dropdown markerDropdown;

    public override MissionCommand Compile() {
        try {
            if (markerDropdown.value > 0) {
                crommad.markerGuid = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).ToArray()[markerDropdown.value - 1].guid;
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
            markerDropdown.options = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).Select(val => new TMP_Dropdown.OptionData(val.name)).Prepend(new TMP_Dropdown.OptionData("None")).ToList();
            markerDropdown.value = MissionEditor.main.mapMarkers.Where(val => val.markerType == MapMarkerType.Rack).ToList().FindIndex(val => val.guid == crommad.markerGuid) + 1;
        } catch (Exception e) {
            Debug.LogException(e);
        }

    }
}
