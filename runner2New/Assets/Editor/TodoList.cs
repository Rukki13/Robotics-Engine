using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class TodoList : EditorWindow {
    [MenuItem("Window/TodoList")]
    public static void Show() {
        TodoList wnd = GetWindow<TodoList>();

    }
    string todo;
    private void OnEnable() {
        todo = EditorPrefs.GetString("TODO");
    }
    void OnGUI() {
        EditorGUI.BeginChangeCheck();
        todo = EditorGUILayout.TextArea(todo, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));

        if (EditorGUI.EndChangeCheck()) {
            EditorPrefs.SetString("TODO", todo);

        }
    }

    private void OnDestroy() {
        EditorPrefs.SetString("TODO", todo);
    }

}