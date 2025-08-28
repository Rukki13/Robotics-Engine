using System.Collections.Generic;
using UnityEngine;

public class FmlAudioDict : MonoBehaviour
{

    public static FmlAudioDict Instance;
    public List<AudioClip> audioClips;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Instance = this;    
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
