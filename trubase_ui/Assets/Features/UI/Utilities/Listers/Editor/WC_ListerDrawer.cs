using TruOS.Utilities.UI.Listing;
using UnityEditor;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Utilities.Listers.Editor
{
    [CustomPropertyDrawer(typeof(WC_Lister<>), true)]
    public class WC_ListerDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            float lineHeight = EditorGUIUtility.singleLineHeight;
            float spacing = EditorGUIUtility.standardVerticalSpacing;

            var foldoutRect = new Rect(position.x, position.y, position.width, lineHeight);
            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;

                var parentTypeProp = property.FindPropertyRelative("_itemParentType");
                var scrollRectProp = property.FindPropertyRelative("_scrollRect");
                var itemParentTProp = property.FindPropertyRelative("_itemParentT");
                var itemPrefabProp = property.FindPropertyRelative("_itemPrefab");

                float y = position.y + lineHeight + spacing;
                var rect = new Rect(position.x, y, position.width, lineHeight);

                EditorGUI.PropertyField(rect, parentTypeProp);
                y += lineHeight + spacing;

                rect.y = y;
                bool isScrollView = parentTypeProp.enumValueIndex == 0;
                EditorGUI.PropertyField(rect, isScrollView ? scrollRectProp : itemParentTProp);
                y += lineHeight + spacing;

                rect.y = y;
                EditorGUI.PropertyField(rect, itemPrefabProp);

                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float spacing = EditorGUIUtility.standardVerticalSpacing;

            if (!property.isExpanded)
                return lineHeight;

            return (lineHeight * 4) + (spacing * 3);
        }
    }
}
