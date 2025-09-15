using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TrafficLight : MonoBehaviour
{
    [SerializeField] private Image light;

    public Color[] colors;

    public void SetStatus(int status)
    {
        light.color = colors[status];
    }
}
