using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class OrdersUI : MonoBehaviour
{
    public static OrdersUI main;
    public OrderInstanceUI orderInstancePrefab;
    public Transform listContainer;
    public List<OrderInstanceUI> orderslist = new List<OrderInstanceUI>();


    private void Awake() {
        main = this;
    }

    private void OnEnable() {

        StartCoroutine(UpdateQueue());

        //FleetClient.main.GetOrderQueue(delegate (List<MissionOrder> orders) {
        //    orders.Reverse();
        //    for (int i = 0; i < orders.Count; i++) {
        //        var current = Instantiate(orderInstancePrefab, listContainer);
        //        current.Initialize(orders[i]);
        //        orderslist.Add(current);
        //    }
        //    LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer as RectTransform);
        //    StartCoroutine(UpdateQueue());
        //});
        //LayoutRebuilder.MarkLayoutForRebuild(GetComponent<RectTransform>());
    }
    private void OnDisable() {
        StopAllCoroutines();
        for (int i = listContainer.childCount -1; i >= 0; i--) {
            Destroy(listContainer.GetChild(i).gameObject);
        }
        orderslist.Clear();
    }

    
    public void Update() {


    }

    public void StopAll() {
        StartCoroutine(AgvClient.main.CancelAllOrders(null));
    }

    IEnumerator UpdateQueue() {
        while (true) {
            yield return AgvClient.main.GetOrders(delegate (bool success, List<MissionEntry> orders) {

                //Remove nonexistent Entries
                for (int i = 0; i < orderslist.Count; i++) {
                    if (orders.Count(val => val.guid == orderslist[i].missionOrder.guid) == 0) {
                        Destroy(orderslist[i].gameObject);
                        orderslist.RemoveAt(i);
                        i--;
                    }
                }


                //AddNewOrders / update existing
                for (int i = 0; i < orders.Count; i++) {
                    var match = orderslist.FirstOrDefault(val => val.missionOrder.guid == orders[i].guid);
                    if (match == null) {
                        match = Instantiate(orderInstancePrefab, listContainer);
                        orderslist.Add(match);
                    }
                    match.Initialize(orders[i]);
                }

                //Resort
                for (int i = 0; i < orders.Count; i++) {
                    orderslist.First(val => val.missionOrder.guid == orders[i].guid).transform.SetSiblingIndex(i);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer as RectTransform);
            });


            //yield return  FleetClient.main.GetOrderQueueAsync(delegate (List<MissionOrder> orders) {
            //    orders.Reverse();
            //
            //    //Remove nonexistent Entries
            //    for (int i = 0; i < orderslist.Count; i++) {
            //        if(orders.Count(val => val.guid == orderslist[i].missionOrder.guid) == 0) {
            //            Destroy(orderslist[i].gameObject);
            //            orderslist.RemoveAt(i);
            //            i--;
            //        }
            //    }
            //
            //
            //    //AddNewOrders / update existing
            //    for (int i = 0; i < orders.Count; i++) {
            //        var match = orderslist.FirstOrDefault(val => val.missionOrder.guid == orders[i].guid);
            //        if (match == null) {
            //            var current = Instantiate(orderInstancePrefab, listContainer);
            //            current.Initialize(orders[i]);
            //            orderslist.Add(current);
            //        } else {
            //            match.Initialize(orders[i]);
            //        }
            //    }
            //
            //    //Resort
            //    for (int i = 0; i < orders.Count; i++) {
            //        orderslist.First(val => val.missionOrder.guid == orders[i].guid).transform.SetSiblingIndex(i);
            //    }
            //
            //    LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer as RectTransform);
            //});
            yield return new WaitForSecondsRealtime(1);

        }
    }

}
