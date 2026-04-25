using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.Utilities.Buttons.PlayButton.Editor
{
    [CustomEditor(typeof(WC_PlayButton))]
    public class WC_PlayButtonEditor : UnityEditor.Editor
    {
        private struct GraphicSnapshot
        {
            public Graphic Graphic;
            public Color Color;
            public bool Active;
        }

        private int _previewState = -1;
        private List<GraphicSnapshot> _snapshots;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);

            string[] labels = { "Playing", "Paused", "Stopped", "Disabled" };
            int newState = GUILayout.Toolbar(_previewState, labels);

            if (newState != _previewState)
            {
                Restore();

                if (newState == _previewState)
                    return;

                _previewState = newState;
                Capture();
                ApplyPreview((WC_PlayButton.State)_previewState);
            }
        }

        private void OnDisable()
        {
            Restore();
        }

        private void Capture()
        {
            _snapshots = new List<GraphicSnapshot>();

            string[] fieldNames =
            {
                "_playingStateGraphics",
                "_pausedStateGraphics",
                "_stoppedStateGraphics",
                "_disabledStateGraphics"
            };

            foreach (string fieldName in fieldNames)
            {
                var prop = serializedObject.FindProperty(fieldName);
                if (prop == null) continue;

                for (int i = 0; i < prop.arraySize; i++)
                {
                    var element = prop.GetArrayElementAtIndex(i);
                    var graphicProp = element.FindPropertyRelative("Graphic");
                    var graphic = graphicProp.objectReferenceValue as Graphic;

                    if (!graphic) continue;

                    // Avoid duplicate snapshots for the same graphic
                    bool alreadyCaptured = false;
                    foreach (var s in _snapshots)
                    {
                        if (s.Graphic == graphic) { alreadyCaptured = true; break; }
                    }
                    if (alreadyCaptured) continue;

                    _snapshots.Add(new GraphicSnapshot
                    {
                        Graphic = graphic,
                        Color = graphic.color,
                        Active = graphic.gameObject.activeSelf
                    });
                }
            }
        }

        private void Restore()
        {
            if (_snapshots == null) return;

            foreach (var snapshot in _snapshots)
            {
                if (!snapshot.Graphic) continue;
                snapshot.Graphic.color = snapshot.Color;
                snapshot.Graphic.gameObject.SetActive(snapshot.Active);
                snapshot.Graphic.SetAllDirty();
                EditorUtility.ClearDirty(snapshot.Graphic);
                EditorUtility.ClearDirty(snapshot.Graphic.gameObject);
            }

            _snapshots = null;
            _previewState = -1;

            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
        }

        private void ApplyPreview(WC_PlayButton.State state)
        {
            var prop = state switch
            {
                WC_PlayButton.State.Playing => serializedObject.FindProperty("_playingStateGraphics"),
                WC_PlayButton.State.Paused  => serializedObject.FindProperty("_pausedStateGraphics"),
                WC_PlayButton.State.Stopped => serializedObject.FindProperty("_stoppedStateGraphics"),
                WC_PlayButton.State.Disabled => serializedObject.FindProperty("_disabledStateGraphics"),
                _ => null
            };

            if (prop == null) return;

            for (int i = 0; i < prop.arraySize; i++)
            {
                var element = prop.GetArrayElementAtIndex(i);
                var graphic = element.FindPropertyRelative("Graphic").objectReferenceValue as Graphic;
                if (!graphic) continue;

                var color = element.FindPropertyRelative("Color").colorValue;
                var enabled = element.FindPropertyRelative("isEnabled").boolValue;

                graphic.color = color;
                graphic.gameObject.SetActive(enabled);
                graphic.SetAllDirty();

                EditorUtility.ClearDirty(graphic);
                EditorUtility.ClearDirty(graphic.gameObject);
            }

            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
        }
    }
}
