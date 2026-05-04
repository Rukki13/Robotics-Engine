using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Sliders.Editor
{
    [CustomEditor(typeof(WC_Slider))]
    public class WC_SliderEditor : UnityEditor.Editor
    {
        private SerializedProperty _fillRT;
        private SerializedProperty _fillAreaRT;
        private SerializedProperty _handleRT;
        private SerializedProperty _handleAreaRT;
        private SerializedProperty _dragListener;
        private SerializedProperty _direction;
        private SerializedProperty _fillMode;
        private SerializedProperty _minValue;
        private SerializedProperty _maxValue;
        private SerializedProperty _wholeNumbers;
        private SerializedProperty _value;
        private SerializedProperty _fillPadding;
        private SerializedProperty _lerpSpeed;
        private SerializedProperty _instant;
        private SerializedProperty _stretchHandle;
        private SerializedProperty _valueInputField;

        void OnEnable()
        {
            _fillRT = serializedObject.FindProperty("_fillRT");
            _fillAreaRT = serializedObject.FindProperty("_fillAreaRT");
            _handleRT = serializedObject.FindProperty("_handleRT");
            _handleAreaRT = serializedObject.FindProperty("_handleAreaRT");
            _dragListener = serializedObject.FindProperty("_dragListener");
            _direction = serializedObject.FindProperty("_direction");
            _fillMode = serializedObject.FindProperty("_fillMode");
            _minValue = serializedObject.FindProperty("_minValue");
            _maxValue = serializedObject.FindProperty("_maxValue");
            _wholeNumbers = serializedObject.FindProperty("_wholeNumbers");
            _value = serializedObject.FindProperty("_value");
            _fillPadding = serializedObject.FindProperty("_fillPadding");
            _lerpSpeed = serializedObject.FindProperty("_lerpSpeed");
            _instant = serializedObject.FindProperty("_instant");
            _stretchHandle = serializedObject.FindProperty("_stretchHandle");
            _valueInputField = serializedObject.FindProperty("_valueInputField");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_fillRT);
            EditorGUILayout.PropertyField(_fillAreaRT);
            EditorGUILayout.PropertyField(_handleRT);
            EditorGUILayout.PropertyField(_handleAreaRT);
            EditorGUILayout.PropertyField(_dragListener);
            EditorGUILayout.PropertyField(_valueInputField);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_direction);
            EditorGUILayout.PropertyField(_fillMode);
            EditorGUILayout.PropertyField(_minValue);
            EditorGUILayout.PropertyField(_maxValue);
            EditorGUILayout.PropertyField(_wholeNumbers);

            float min = _minValue.floatValue;
            float max = _maxValue.floatValue;

            if (_wholeNumbers.boolValue)
            {
                int intValue = Mathf.RoundToInt(_value.floatValue);
                int newIntValue = EditorGUILayout.IntSlider(
                    new GUIContent("Value", _value.tooltip),
                    intValue,
                    Mathf.RoundToInt(min),
                    Mathf.RoundToInt(max));

                if (newIntValue != intValue)
                    _value.floatValue = newIntValue;
            }
            else
            {
                EditorGUILayout.Slider(_value, min, max);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Fill", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_fillPadding);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Damping", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_lerpSpeed);
            EditorGUILayout.PropertyField(_instant);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Handle", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_stretchHandle);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
