using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace TruOS.Shared
{
    public class ContextMenuPopup : MonoBehaviour
    {
        private static ContextMenuPopup _main;

        public RectTransform container;
        public ContextMenuItem prefab;
        public static ContextMenuPopup main
        {
            get
            {

                if (_main == null)
                {
                    _main = FindObjectOfType<ContextMenuPopup>(true);
                }
                return _main;
            }
        }
        public ContextMenu current;
        public void Show(ContextMenu contextMenu)
        {
            current = contextMenu;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Destroy(container.GetChild(i).gameObject);
            }
            for (int i = 0; i < contextMenu.options.Count; i++)
            {
                var instance = Instantiate(prefab, container);
                instance.Initialize(contextMenu.options[i]);

            }
            gameObject.SetActive(true);
            Update();
        }

        private void Update()
        {

            Vector3[] corners = new Vector3[4];
            container.GetWorldCorners(corners);
            var rect = new Rect(new Vector2(corners[0].x, corners[0].y), corners[2] - corners[0]);

            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {

                Debug.Log(rect + " " + Input.mousePosition);
                if (rect.Contains(Input.mousePosition))
                {

                }
                else
                {
                    Hide();
                }
            }

            container.pivot = new Vector2(0, 1);
            var refPos = current.transform.position + new Vector3(0, -(current.transform as RectTransform).GetWorldRect().height, 0);
            container.position = refPos;
            container.GetWorldCorners(corners);
            rect = new Rect(new Vector2(corners[0].x, corners[0].y), corners[2] - corners[0]);
            Vector2 pivot = container.pivot;
            if (rect.yMin < 0)
            {
                pivot.y = 0;
                container.pivot = pivot;
                container.position = refPos;
            }
            if (rect.xMin < 0)
            {
                pivot.x = 0;
                container.pivot = pivot;

                container.position = refPos;
            }
        }
        public void Hide()
        {
            gameObject.SetActive(false);
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Destroy(container.GetChild(i).gameObject);
            }

        }

    }
}