using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KnorrSettings {
    public string name = "";
    //public OrderPosition[] shelfPositions = new OrderPosition[9];
    public int chargingTimeout = 0;
    public int chargingMin = 0;
    public int chargingMax = 0;
    public string chargingMissionGuid = "";
    public List<OrderPosition> originStations = new List<OrderPosition>();
    public List<OrderPosition> targetStations = new List<OrderPosition>();


    [Serializable]
    public class OrderPosition {
        public string guid;
        public string name;
        public string vlMarkerGuid;
        public float lifterHeight;
        public float lifterOffset;

        public OrderPosition() { }
        public OrderPosition(string name) {
            this.name = name;
        }
    }

    public static void Save(KnorrSettings settings) {
        return;
        //XMLRPCClientManager.main.SmartControlCommand("SaveOrderSettings", JsonUtility.ToJson(settings));

        //string path = Application.persistentDataPath + "/" + "OrderSave.json";
        //string json = JsonUtility.ToJson(settings);
        //Debug.Log("Saving " + path + "\n" + json);
        //File.WriteAllText(path, json);
    }

    public static KnorrSettings Load() {
        return new KnorrSettings();
        //var response = XMLRPCClientManager.main.SmartControlCommand("LoadOrderSettings", "");
        //if (!String.IsNullOrEmpty(response)) {
        //    Debug.Log("#12341234" + response);
        //    return JsonUtility.FromJson<Settings>(response);
        //
        //} else {
        //    throw new Exception("Could not load");
        //}



        //string path = Application.persistentDataPath + "/" + "OrderSave.json";
        //if (File.Exists(path)) {
        //    return JsonUtility.FromJson<Settings>(File.ReadAllText(path));
        //} else {
        //    var settings = new Settings();
        //    for (int i = 0; i < 3; i++) {
        //        for (int j = 0; j < 3; j++) {
        //            var defaultShelfPositon = new OrderPosition();
        //            defaultShelfPositon.name = new string[] { "A", "B", "C" }[i] + j;
        //            settings.shelfPositions[i * 3 + j] = defaultShelfPositon;
        //        }
        //    }
        //    return settings;
        //}

    }
}
