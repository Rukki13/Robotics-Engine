using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

public class AudioController : RobotController {

    [ExportFunction("Play", order = 100)]
    public void Play([ExportParameter("name")] string name) {
        playing = true;
        try {
            PlayerLoopActionManager.main.AddPlayerLoopAction(() => StartCoroutine(LoadAndPlay(name)));

            while (playing) {
                Thread.Sleep(100);
            }
        } catch {
            if(temp != null) {
                PlayerLoopActionManager.main.AddPlayerLoopAction(() => { if (temp != null) { Destroy(temp); } });
            }
        }
       
    }
    bool playing = false;
    GameObject temp = new GameObject("TempAudio");

    IEnumerator LoadAndPlay(string fileName) {
        playing = true;
        
        string path = FileManager.main.AbsolutePath(fileName); 
#if UNITY_ANDROID && !UNITY_EDITOR
    UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG);
#else
        UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip("file://" + path, AudioType.MPEG);
#endif

        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success) {
            Debug.LogError("MP3 load failed: " + req.error);
            playing = false;
            yield break;
        }

        AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
        if (clip.loadState != AudioDataLoadState.Loaded) {
            Debug.LogError("Clip failed to load.");
            playing = false;
            yield break;
        }
        if(temp != null) {
            Destroy(temp);
        }
         temp = new GameObject("TempAudio");

        AudioSource src = temp.AddComponent<AudioSource>();
        src.clip = clip;
        src.spatialBlend = 0f; 
        src.Play();
        yield return new WaitForSeconds(clip.length);

        Destroy(temp, clip.length);
        playing = false;

    }


}
