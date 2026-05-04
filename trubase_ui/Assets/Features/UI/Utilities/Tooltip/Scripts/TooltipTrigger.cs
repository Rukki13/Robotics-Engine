using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TruOS.UI
{
    [RequireComponent(typeof(Graphic))]
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Content")]
        [SerializeField] private ContentType _contentType = ContentType.Text;

        [Header("Value")]
        [SerializeField] private string _tooltipText;
        public Sprite TooltipSprite;
        [SerializeField] private RectTransform _tooltipRectTransform;

        #region Public Properties
        public string TooltipText => _tooltipText;
        #endregion

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (WC_Tooltip.Instance)
            {
                switch (_contentType)
                {
                    case ContentType.Text:
                        WC_Tooltip.Instance.Show(_tooltipText);
                        break;
                    case ContentType.Sprite:
                        WC_Tooltip.Instance.Show(TooltipSprite);
                        break;
                    case ContentType.RectTransform:
                        WC_Tooltip.Instance.Show(_tooltipRectTransform);
                        break;
                }
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (WC_Tooltip.Instance)
            {
                WC_Tooltip.Instance.Hide();
            }
        }

        #region Types
        public enum ContentType
        {
            Text,
            Sprite,
            RectTransform
        }
        #endregion
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(TooltipTrigger))]
    public class TooltipTriggerEditor : Editor
    {
        private SerializedProperty _contentTypeProp;
        private SerializedProperty _tooltipTextProp;
        private SerializedProperty _tooltipSpriteProp;
        private SerializedProperty _tooltipRectTransformProp;

        private void OnEnable()
        {
            _contentTypeProp = serializedObject.FindProperty("_contentType");
            _tooltipTextProp = serializedObject.FindProperty("_tooltipText");
            _tooltipSpriteProp = serializedObject.FindProperty("TooltipSprite");
            _tooltipRectTransformProp = serializedObject.FindProperty("_tooltipRectTransform");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_contentTypeProp);

            TooltipTrigger.ContentType type = (TooltipTrigger.ContentType)_contentTypeProp.enumValueIndex;
            switch (type)
            {
                case TooltipTrigger.ContentType.Text:
                    EditorGUILayout.PropertyField(_tooltipTextProp);
                    break;
                case TooltipTrigger.ContentType.Sprite:
                    EditorGUILayout.PropertyField(_tooltipSpriteProp);
                    break;
                case TooltipTrigger.ContentType.RectTransform:
                    EditorGUILayout.PropertyField(_tooltipRectTransformProp);
                    break;
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}
