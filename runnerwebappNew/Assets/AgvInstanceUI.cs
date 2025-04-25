using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
//using UnityEngine.UIElements;

public class AgvInstanceUI : MonoBehaviour
{
    public TMPro.TMP_Text nametext;
    public TMPro.TMP_Text status;
    public Image statusImg;
    public TMPro.TMP_Text bateryPercentage;
    public TMPro.TMP_Text map;
    public AgvInfo info;
    public AgvRealtimeInfo realtimeInfo;
    public UnityEngine.UI.Image batteryImage;
    public UnityEngine.UI.Image chargingImage;

    public OrderInstanceUI orderPrefab;
    public RectTransform orderQueueContainer;
    public TMPro.TMP_Text orderCount;

    public Button interactionButton;

    public bool showQueue = true;
    public void Initialize(AgvInfo agvInfo) {
        nametext.text = agvInfo.name;
        info = agvInfo;
        if (realtimeInfo.mappingStatus == MappingStatus.Recording) {
            FindObjectOfType<RecordMap>(true).TryContinueRecording();
        } 
    }

    public void UpdateRealtimeInfo(AgvRealtimeInfo realtimeInfo) {
        this.realtimeInfo = realtimeInfo;
        if (statusImg != null) {
            switch (realtimeInfo.state) {
                case AgvState.Offline:
                    status.color = Color.gray;
                    statusImg.color = Color.gray;
                    break;
                case AgvState.Busy:
                case AgvState.Ready:
                    status.color = Color.green;
                    statusImg.color = Color.green;

                    break;
                case AgvState.Error:
                    status.color = Color.red;
                    statusImg.color = Color.red;
                    break;
                default:
                    break;
            }
        }
        status.text = realtimeInfo.state.ToString();

        if (map != null) {
            try {
                map.text = realtimeInfo.mapId.Substring(0, realtimeInfo.mapId.Length - "825e274c404847ee85f6353d9b4de77b".Length);

            } catch (Exception e) {
                map.text = realtimeInfo.mapId;
                Debug.LogException(e);
            }
        }
    }
    // Start is called before the first frame update
    int queueUpdateIndex;
    public List<OrderInstanceUI> orderslist = new List<OrderInstanceUI>();
    // Update is called once per frame
    void Update()
    {
        //UpdateRealtimeInfo(realtimeInfo);
        if (realtimeInfo.state == AgvState.Offline) {
            batteryImage.fillAmount = 0;
            bateryPercentage.text = "?";
        } else {
            bateryPercentage.text = realtimeInfo.batteryPercentage + "%";
            batteryImage.color = realtimeInfo.batteryPercentage > 50 ? Color.green : realtimeInfo.batteryPercentage > 20 ? Color.yellow : Color.red;
            batteryImage.fillAmount = Mathf.Max(0.2f, realtimeInfo.batteryPercentage * 0.01f);
            chargingImage.enabled = realtimeInfo.charging;
            if (realtimeInfo.charging) {
                batteryImage.fillAmount = Mathf.Lerp(batteryImage.fillAmount - 0.1f, 1, (Time.time % 2) / 2);
            }
        }
        //if (showQueue && queueUpdateIndex != DefaultHome.main.missionOrdersUpdateIndex) {
        //    var orders = DefaultHome.main.missionOrders.Where(val => (val.targetAgvGuid == info.id || (val.executingAgv != null && val.executingAgv.id == info.id)) && (int)val.status < (int)MissionStatus._________THRESHOLD_ISDONE_________).ToList();
        //    orderCount.text =  orders.Count.ToString();  
        //    if (orderQueueContainer.gameObject.activeSelf) {
        //        queueUpdateIndex = DefaultHome.main.missionOrdersUpdateIndex;
        //
        //
        //        //Remove nonexistent Entries
        //        for (int i = 0; i < orderslist.Count; i++) {
        //            if (orders.Count(val => val.guid == orderslist[i].missionOrder.guid) == 0) {
        //                Destroy(orderslist[i].gameObject);
        //                orderslist.RemoveAt(i);
        //                i--;
        //            }
        //        }
        //
        //
        //        //AddNewOrders / update existing
        //        for (int i = 0; i < orders.Count; i++) {
        //            var match = orderslist.FirstOrDefault(val => val.missionOrder.guid == orders[i].guid);
        //            if (match == null) {
        //                var current = Instantiate(orderPrefab, orderQueueContainer);
        //                current.Initialize(orders[i]);
        //                orderslist.Add(current);
        //            } else {
        //                match.Initialize(orders[i]);
        //            }
        //        }
        //
        //        //Resort
        //        for (int i = 0; i < orders.Count; i++) {
        //            orderslist.First(val => val.missionOrder.guid == orders[i].guid).transform.SetSiblingIndex(i);
        //        }
        //
        //       
        //
        //        //for (int i = orderQueueContainer.childCount -1; i >= 0; i--) {
        //        //    Destroy(orderQueueContainer.GetChild(i).gameObject);
        //        //}
        //        //for (int i = 0; i < orders.Count; i++) {
        //        //    Instantiate(orderPrefab, orderQueueContainer).Initialize(orders[i]);
        //        //
        //        //}
        //        RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //        //RebuildRecursive(GetComponentInParent<ScrollRect>().transform.parent as RectTransform);
        //
        //    }
        //}


        var missions = GetComponentsInChildren<OrderInstanceUI>().Where(val => val.inProgress).ToArray();
        interactionText = "";
        for (int i = 0; i < missions.Length; i++) {
            if (missions[i].statusInfo.text.Contains("Wait For User")) {
                interactionText = missions[i].statusInfo.text;
                break;
            }
        }
        interactionButton.gameObject.SetActive(!string.IsNullOrEmpty(interactionText));
    }

    public string interactionText;

    
    public void InteractionButtonPressed() {
        InteractionPopups.main.ShowInteractionPopup(this, interactionText);
    }

    public void RebuildRecursive(RectTransform current) {
        LayoutRebuilder.ForceRebuildLayoutImmediate(current);
        for (int i = 0; i < current.childCount; i++) {
            RebuildRecursive(current.GetChild(i) as RectTransform);

        }


    }

   


}
