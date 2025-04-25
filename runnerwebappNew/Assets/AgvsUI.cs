using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class AgvsUI : MonoBehaviour
{
    public static AgvsUI main;
    public AgvInstanceUI agvInstancePrefab;
    public List<AgvInstanceUI> agvList;

    public Transform listContainer;

    private void Awake() {
        main = this;
    }

    private void OnEnable() {


        FleetClient.main.GetAgvInfos(delegate (List<AgvInfo> agvInfos) {
            for (int i = 0; i < agvInfos.Count; i++) {
                var current = Instantiate(agvInstancePrefab, listContainer);
                current.Initialize(agvInfos[i]);
                agvList.Add(current);
            }


            //StartCoroutine(UpdateAgvStates());
            //LayoutRebuilder.MarkLayoutForRebuild(GetComponent<RectTransform>());
        });

    }



    //IEnumerator UpdateAgvStates() {
    //    while (true) {
    //        yield return FleetClient.main.GetAgvRealtimeInfosAsync(delegate (List<AgvRealtimeInfo> realtimeInfos) {
    //
    //            for (int i = 0; i < realtimeInfos.Count; i++) {
    //                var realtimeInfo = realtimeInfos[i];
    //                var agvUI = agvList.FirstOrDefault(val => val.info.id == realtimeInfo.id);
    //                if(agvUI != null) {
    //                    agvUI.UpdateRealtimeInfo(realtimeInfo);
    //                }
    //            }
    //        });
    //        yield return new WaitForSecondsRealtime(1);
    //
    //    }
    //}
    private void OnDisable() {
        StopAllCoroutines();

        for (int i = 0; i < agvList.Count; i++) {
            Destroy(agvList[i].gameObject);
        }
        agvList.Clear();
    }


    public void Update() {


    }



}
