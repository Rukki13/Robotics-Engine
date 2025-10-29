using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnvironmentPrefabs : MonoBehaviour
{
    public static EnvironmentPrefabs main;
    public Material defaultMaterial;
    public Material pointsMaterial;
    public Material ghostMaterial;
    public Material transparentMaterial;

    public List<EnvironmentObject> prefabs;

    private void Awake()
    {
        main = this;
    }

    public EnvironmentObject GetPrefab(Type type)
    {
        return prefabs.FirstOrDefault(val => val.GetType() == type);
    }

}
