using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace EkodaDashboard
{
    public enum Status
    {
        Disconnected = 0,
        Error = 1,
        Connected = 2,
    }

    public class StatusDetails : MonoBehaviour
    {
        public List<string> devices;
        public List<string> statusTexts;
        public GameObject prefab;

        List<TrafficLight> trafficLights = new List<TrafficLight>();
        List<TMP_Text> statusDetails = new List<TMP_Text>();

        private void Awake()
        {
            foreach (string device in devices)
            {
                var d = Instantiate(prefab, prefab.transform.parent);
                d.SetActive(true);
                trafficLights.Add(d.GetComponentInChildren<TrafficLight>());
                statusDetails.Add(d.GetComponentInChildren<TMP_Text>());
                SetStatus(device, Status.Disconnected);
            }
        }

        public void Toggle()
        {
            gameObject.SetActive(!gameObject.activeSelf);
        }

        public void SetStatus(string name, Status status)
        {
            int index = devices.IndexOf(name);

            print(index + " " + trafficLights[index]);
            trafficLights[index].SetStatus((int)status);
            statusDetails[index].text = $"{name} {statusTexts[(int)status]}";
        }
    }
}
