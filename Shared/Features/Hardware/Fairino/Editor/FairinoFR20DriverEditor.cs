using UnityEngine;
using UnityEditor;
using TruOS.Shared.Features.Utilities.Connections;

namespace TruOS.Shared.Drivers.Fairino
{
    [CustomEditor(typeof(FairinoFR20Driver))]
    public class FairinoFR20DriverEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            FairinoFR20Driver driver = (FairinoFR20Driver)target;

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Connection Status", EditorStyles.boldLabel);

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to see live connection status.", MessageType.Info);
                return;
            }

            var sdk = driver.GetRobotSDK();
            if (sdk == null)
            {
                EditorGUILayout.HelpBox("Not connected — no Robot SDK instance.", MessageType.Warning);
                return;
            }

            DrawChannel("State (20004)", sdk.StateConnection);
            DrawChannel("Command (8080)", sdk.CommandConnection);
            DrawChannel("RPC (20003)", sdk.RpcConnection);

            EditorGUILayout.Space(4);

            // Aggregate status
            string aggregate = driver.IsConnected ? "Fully Connected" : "Partially Connected / Disconnected";
            EditorGUILayout.LabelField("Aggregate", aggregate);

            // Force repaint while playing so status updates live
            if (Application.isPlaying)
                Repaint();
        }

        private void DrawChannel(string label, ManagedConnection mc)
        {
            if (mc == null)
            {
                EditorGUILayout.LabelField(label, "N/A");
                return;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);

            Color prevColor = GUI.color;
            GUI.color = GetStateColor(mc.CurrentState);
            EditorGUILayout.LabelField(mc.CurrentState.ToString(), EditorStyles.boldLabel, GUILayout.Width(100));
            GUI.color = prevColor;

            if (mc.RetryCount > 0)
                EditorGUILayout.LabelField($"(retries: {mc.RetryCount})", GUILayout.Width(80));

            EditorGUILayout.EndHorizontal();
        }

        private static Color GetStateColor(ManagedConnection.State state)
        {
            return state switch
            {
                ManagedConnection.State.Connected => Color.green,
                ManagedConnection.State.Connecting => Color.yellow,
                ManagedConnection.State.Reconnecting => new Color(1f, 0.5f, 0f), // orange
                ManagedConnection.State.Failed => Color.red,
                _ => Color.gray,
            };
        }
    }
}