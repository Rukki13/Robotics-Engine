using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimCamera : ICamera {
    


    public Texture tex { get => new RenderTexture(1,1,1); set => throw new System.NotImplementedException(); }


    public void Update() {
        
    }

}
