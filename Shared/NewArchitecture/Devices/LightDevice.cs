using System;
using System.Collections.Generic;
using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class LightDevice : RobotDevice {
    public ILightDriver lightDriver { get { return driver as ILightDriver; } }

    public List<LightLayer> layers = new List<LightLayer>();
    [Configurable]
    public int address;
    [Configurable]
    public int offset;
    [Configurable]
    public int count;
    [Configurable]
    [Realtime(Realtime.RealtimeLevel.Always)]
    public Color[] lights;

    object lightLock = new object();
    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }
    protected override void OnEnable() {
        base.OnEnable();
    }
    protected override void Update() {
        base.Update();


        if(operationState != OperationState.Ready) { return; }

        var mesh = GetComponent<RobotModel>()?.mesh;
        if (mesh != null) {
            mesh.colors = mesh.colors.Select(val => lights[0]).ToArray();
            
        }
        lightDriver?.UpdateLight(address, offset, count, lights);
    }
    public void RemoveLayer(LightLayer layer) {
        layers.Remove(layer);
    }
  
    public void SetColor(Color newColor, int layer = 0) {
        lock (lightLock) {
            for (int i = 0; i < lights.Length; i++) {
                lights[i] = newColor;
            }
        }
    }

    public void SetColors(List<Color> newColors, int layer = 0) {
        lock (lightLock) {
            for (int i = 0; i < lights.Length && i < newColors.Count; i++) {
                lights[i] = newColors[i];
            }
        }
    }

    [Serializable]
    public class LightLayer {
        public int layerZ;
        public Color baseColor = Color.clear;
        public List<Color> colors = new List<Color>();
    }
}
public interface ILightDriver : IDriver {

    public void UpdateLight(int address, int offset, int count, Color[] colors);
   

}

