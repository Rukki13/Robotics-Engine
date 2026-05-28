using System;
using System.Collections;
using System.IO;
using System.Threading;
using TruOS.Shared;
using UnityEngine;
using UnityEngine.Networking;
public class AudioController : RobotController
{



    [ExportFunction("Play", Order = 100)]
    public void Play([ExportParameter("name")] string name)
    {
        playing = true;
        //try {
        //    PlayerLoopActionManager.main.AddPlayerLoopAction(() => StartCoroutine(LoadAndPlay(name)));
        //
        //    while (playing) {
        //        Thread.Sleep(100);
        //    }
        //} catch {
        //    if(temp != null) {
        //        PlayerLoopActionManager.main.AddPlayerLoopAction(() => { if (temp != null) { Destroy(temp); } });
        //    }
        //}
        File.WriteAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "playpath.txt"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), name));
        //  Debug.Log("Execute: " + name);
        // System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo() { FileName = "/bin/bash", Arguments =  name, UserName = "truuser", Password = new System.Net.NetworkCredential("", "Csgsrpz09").SecurePassword };
        //  System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo);
        //  try {
        //      process.Start();
        //
        //      while (!process.HasExited) {
        //          Thread.Sleep(100);
        //      }
        //  } catch (Exception e) {
        //      Debug.LogException(e);
        //      process.Kill();
        //  
        //  }
    }

    [ExportFunction("PlayByIndex", Order = 100)]
    public void PlayByIndex([ExportParameter("index")] int name)
    {
        playing = true;
        try
        {
            PlayerLoopActionManager.main.AddPlayerLoopAction(() => StartCoroutine(Play(name)));

            while (playing)
            {
                Thread.Sleep(100);
            }
        }
        catch
        {
            if (temp != null)
            {
                PlayerLoopActionManager.main.AddPlayerLoopAction(() => { if (temp != null) { Destroy(temp); } });
            }
        }

    }

    bool playing = false;
    GameObject temp;

    IEnumerator LoadAndPlay(string fileName)
    {
        playing = true;

        string path = FileManager.main.AbsolutePath(fileName);
        Debug.Log(path);
#if UNITY_ANDROID && !UNITY_EDITOR
    UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG);
#else
        UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip("file://" + path, AudioType.MPEG);
#endif

        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("MP3 load failed: " + req.error);
            playing = false;
            yield break;
        }

        AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogError("Clip failed to load.");
            playing = false;
            yield break;
        }
        if (temp != null)
        {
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

    IEnumerator Play(int fileName)
    {
        playing = true;
        AudioClip clip = null;
        try
        {

            clip = FmlAudioDict.Instance.audioClips[fileName];
            clip.LoadAudioData();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        Debug.Log(clip);
        //if (clip == null || clip.loadState != AudioDataLoadState.Loaded) {
        //    Debug.LogError("Clip failed to load. index " + fileName);
        //    playing = false;
        //    yield break;
        //}
        Debug.Log(clip.loadState);
        if (temp != null)
        {
            Destroy(temp);
        }
        temp = new GameObject("TempAudio");

        AudioSource src = temp.AddComponent<AudioSource>();
        src.clip = clip;
        src.spatialBlend = 0f;
        src.Play();
        Debug.Log("play and wait " + clip.length);
        yield return new WaitForSeconds(clip.length);

        Destroy(temp, clip.length);
        playing = false;

    }


}
