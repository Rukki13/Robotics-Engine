using NUnit.Framework.Internal;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Unity.RuntimeSceneSerialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine;
using static UnityEngine.Networking.UnityWebRequest;
[ExecuteInEditMode]
public class ConfigurationManagerTest : MonoBehaviour
{
    static ConfigurationManagerTest _main;
    public static ConfigurationManagerTest main { get {
            if(_main == null) {
                _main = FindObjectOfType<ConfigurationManagerTest>();
            }
            return _main;
        } 
    }
    public GameObject configuration;
    public void Initialize() {
        Instantiate(configuration, transform);
    }
    public bool test;
    public string assetPath;
    public string outputPath;

#if UNITY_EDITOR
    private void Update() {
        if (test) {
            test = false;
            BuildBundles();
        }
    }
    public void BuildBundles() {
        List<AssetBundleBuild> assetBundleDefinitionList = new();

        // Define two asset bundles, populated based on file system structure

        // The first bundle is all the scene files in the Scenes directory (non-recursive)
        {
            AssetBundleBuild ab = new();
            ab.assetBundleName = "test";
            ab.assetNames = new string[] { assetPath };
            assetBundleDefinitionList.Add(ab);
        }

        //// The second bundle is all the asset files found recursively in the Meshes directory
        //{
        //    AssetBundleBuild ab = new();
        //    ab.assetBundleName = "Meshes";
        //    ab.assetNames = RecursiveGetAllAssetsInDirectory("Assets/" + ab.assetBundleName).ToArray();
        //    assetBundleDefinitionList.Add(ab);
        //}


        if (!Directory.Exists(outputPath))
            Directory.CreateDirectory(outputPath);

        // Assemble all the input needed to perform the build in this structure.
        // The project's current build settings will be used because target and subtarget fields are not filled in
        BuildAssetBundlesParameters buildInput = new() {
            outputPath = outputPath,
            options = BuildAssetBundleOptions.AssetBundleStripUnityVersion,
            bundleDefinitions = assetBundleDefinitionList.ToArray()
        };
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(buildInput);

        // Look at the results
        if (manifest != null) {
            foreach (var bundleName in manifest.GetAllAssetBundles()) {
                string projectRelativePath = buildInput.outputPath + "/" + bundleName;
                Debug.Log($"Size of AssetBundle {projectRelativePath} is {new FileInfo(projectRelativePath).Length}");
            }
        } else {
            Debug.Log("Build failed, see Console and Editor log for details");
        }
    }
#endif
    //static List<string> RecursiveGetAllAssetsInDirectory(string path) {
    //    List<string> assets = new();
    //    foreach (var f in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
    //        if (Path.GetExtension(f) != ".meta" &&
    //            Path.GetExtension(f) != ".cs" &&  // Scripts are not supported in AssetBundles
    //            Path.GetExtension(f) != ".unity") // Scenes cannot be mixed with other file types in a bundle
    //            assets.Add(f);
    //
    //    return assets;
    //}


    /*
     public GameObject configurationRoot;
    public string configurationDirecotry;
    public string configurationHistoryDirectory;

    public string EDITOR_Configuration;
    public bool EDITOR_SaveConfiguration;
    public bool EDITOR_LoadConfiguration;


    private void Awake() {
//#if UNITY_EDITOR
//        configurationDirecotry = Application.dataPath + "/Configurations/";
//#else
        configurationDirecotry = Application.persistentDataPath + "/Data/" + "Configuration/";
//#endif

        if (!Directory.Exists(configurationDirecotry)) {
            Directory.CreateDirectory(configurationDirecotry);
        }
//#if UNITY_EDITOR
//        configurationHistoryDirectory = Application.dataPath + "/Configurations/History/";
//#else
        configurationHistoryDirectory = Application.persistentDataPath + "/Data/" + "Configuration/History/";
//#endif
        if (!Directory.Exists(configurationHistoryDirectory)) {
            Directory.CreateDirectory(configurationHistoryDirectory);
        }



    }

    private void Update() {
        if (EDITOR_SaveConfiguration) {
            EDITOR_SaveConfiguration = false;
            Save(EDITOR_Configuration);
        }
        if (EDITOR_LoadConfiguration) {
            EDITOR_LoadConfiguration = false;
            if (configurationRoot != null) {
                DestroyImmediate(configurationRoot);
            }
            Load(EDITOR_Configuration);
        }
    }

    public void Initialize() {
        Awake();



#if UNITY_EDITOR
        if (configurationRoot != null) {
            Save("config");
        }
#endif
        if (configurationRoot != null) {
            Debug.LogWarning("Configuration is not null! Make sure to delete it before build");
            Destroy(configurationRoot);
            Thread.Sleep(1000);
        }
        Load("config");
    }



    void Load(string path) {
        path = configurationDirecotry + path + ".json";
        if (!File.Exists(path)) {
            Debug.LogError("No configuration found at: " + path);
#if UNITY_EDITOR
#else
            Application.Quit();
#endif 
        }
        
        string configJson = File.ReadAllText(path);
        string sceneJson = @"{
            ""m_FormatVersion"": 2,
            ""m_RootGameObjects"": [ 
                " + configJson +
    @"  ],
            ""m_RenderSettings"": null
        }";
        var scene = SceneSerialization.ImportScene(sceneJson);
        configurationRoot = scene.GetSceneObject(0) as GameObject;
        configurationRoot.transform.parent = transform;
    }
    void Save(string path) {
        path = configurationDirecotry + path + ".json";

        if (configurationRoot == null) {
            throw new Exception("Config root is null! There is nothing to save.");
        }

        if (File.Exists(path)) {
            File.Move(path, configurationHistoryDirectory + Path.GetFileNameWithoutExtension(path) + System.DateTime.Now.ToString("yyyy-dd-M--HH-mm-ss") + ".json");
        }


        var asdf = new SerializationMetadata();
        asdf.AddToMetadataRecursively(configurationRoot);


        string configJson = Unity.RuntimeSceneSerialization.SceneSerialization.ToJson(configurationRoot, asdf);
        File.WriteAllText(path, configJson);
    }
     
     */
}
