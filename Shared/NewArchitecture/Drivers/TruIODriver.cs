using System.Collections.Generic;
using UnityEngine;

public class TruIODriver : Driver, IIODriver, ICanDriver, ILightDriver {
    [field: SerializeField] public List<IODevice> ios { get; set; }
    [field: SerializeField] public ICanDriver.BaudRate baudRate { get; set; }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void UpdateLight(int address, int offset, int count, Color[] colors) {
        throw new System.NotImplementedException();
    }
}
