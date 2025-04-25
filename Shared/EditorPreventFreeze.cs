//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//#if UNITY_EDITOR
//using UnityEditor;
//[InitializeOnLoad]
//public class EditorPreventFreeze : MonoBehaviour {
//
//    static EditorPreventFreeze() {
//        AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
//        AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
//        EditorApplication.update -= StopPlayingIfRecompiling;
//        EditorApplication.update += StopPlayingIfRecompiling;
//    }
//    public static void OnBeforeAssemblyReload() {
//        EditorApplication.isPlaying = false;
//    }
//
//
//    //Since InitializeOnLoad is called when unity starts AND every time you hit play, we will unsubscribe and resubscribe to avoid duplicates.
//    //Might not be needed to do since EditorApplication.update might be cleared on every InitializeOnLoad call?
//
//
//    static void StopPlayingIfRecompiling() {
//        if (EditorApplication.isCompiling && EditorApplication.isPlaying) {
//            EditorApplication.isPlaying = false;
//        }
//    }
//
//}
//#endif

