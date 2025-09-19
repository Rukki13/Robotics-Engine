using TMPro;
using UnityEngine;

public class OPCUAViewer : MonoBehaviour
{
    [System.Serializable]
    public enum OPCUAType
    {
        String,
        Int,
        Float,
        Boolean
    }
    
    [System.Serializable]
    public struct OPCUAEntry
    {
        public string name;
        public OPCUAType type;
        public string node;
    }

    private IOpcuaDriver opcua;
    [SerializeField] private TMP_Text displayText;

    [SerializeField] private OPCUAEntry[] entries;

    private void Update()
    {
        if (opcua == null)
        {
            opcua = FindFirstObjectByType<OpcuaDriver>() as IOpcuaDriver;
            return;
        }

        print(opcua);
        displayText.text = "";
        foreach (var entry in entries)
        {
            displayText.text += $"{entry.name}: ";
            switch (entry.type)
            {
                case OPCUAType.String:
                    displayText.text += opcua.ReadNode<string>(entry.node);
                    break;
                case OPCUAType.Int:
                    displayText.text += opcua.ReadNode<int>(entry.node);
                    break;
                case OPCUAType.Float:
                    displayText.text += opcua.ReadNode<float>(entry.node);
                    break;
                case OPCUAType.Boolean:
                    displayText.text += opcua.ReadNode<bool>(entry.node);
                    break;
                default:
                    displayText.text += "Not found";
                    break;
            }
           
            displayText.text += "\n";
        }
    }
}
