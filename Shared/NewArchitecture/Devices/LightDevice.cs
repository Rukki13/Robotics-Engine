using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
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
    public Color[] lights;
    public bool isDirty;


    

    private void OnEnable() {
        lights = new Color[count];
    }

    public void RemoveLayer(LightLayer layer) {
        layers.Remove(layer);
    }
  
    public void SetColor(Color newColor, int layer = 0) {
        lock (lights) {


            for (int i = 0; i < lights.Length; i++) {
                lights[i] = newColor;
            }
            isDirty = true;
        }
    }

    public void SetColors(List<Color> newColors, int layer = 0) {
        lock (lights) {
            for (int i = 0; i < lights.Length && i < newColors.Count; i++) {
                lights[i] = newColors[i];
            }
            isDirty = true;
        }
    }
    [Serializable]
    public class LightLayer {
        public int layerZ;
        public List<Color> colors = new List<Color>();

    }
}
public interface ILightDriver : IDriver {

    public void UpdateLight(int address, int offset, int count, Color[] colors);
   

}

