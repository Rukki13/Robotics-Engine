using UnityEngine;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
public class EnvironmentPrefabs : MonoBehaviour
{
    public static EnvironmentPrefabs main;
    public Material defaultMaterial;
    public Material pointsMaterial;
    public Material ghostMaterial;
    public Material transparentMaterial;


    public List<EnvironmentObject> prefabs;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        main = this;
    }

    // Update is called once per frame
    void Update()
    {
        
    }


    public EnvironmentObject GetPrefab(Type type) {
        return prefabs.FirstOrDefault(val => val.GetType() == type);
    }


    

}
