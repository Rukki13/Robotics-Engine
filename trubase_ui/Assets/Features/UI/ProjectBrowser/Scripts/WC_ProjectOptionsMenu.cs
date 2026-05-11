using System;
using System.Collections.Generic;
using TMPro;
using TruOS.Shared.Features.AppData;
using TruOS.TrubaseUI.Features.AppRouters;
using TruOS.TrubaseUI.Features.AppRouters.TruOS;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>Context menu with actions for a selected project (open, rename, delete, etc.).</summary>
    public class WC_ProjectOptionsMenu : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Menu")]
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Button _itemTemplate;
        [SerializeField] private GameObject _separatorTemplate;

        [Header("Popups")]
        [SerializeField] private WC_RenameProjectPopup _renamePopup;

        #endregion

        #region Private Fields

        private readonly List<Button> _items = new();
        private string _currentProjectId;
        private Action _onListChanged;
        private Camera _uiCamera;
        private int _showFrame = -1;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _itemTemplate.gameObject.SetActive(false);
            _separatorTemplate.SetActive(false);
            _panel.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_panel.gameObject.activeSelf) return;
            if (Time.frameCount <= _showFrame) return;
            if (!UnityEngine.Input.GetMouseButtonDown(0) && !UnityEngine.Input.GetMouseButtonDown(1)) return;

            var pointerData = new PointerEventData(EventSystem.current) { position = UnityEngine.Input.mousePosition };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);

            foreach (var result in results)
            {
                if (result.gameObject.transform.IsChildOf(_panel))
                    return;
            }
            Hide();
        }

        #endregion

        #region Public API

        /// <summary>Shows the menu anchored at <paramref name="screenPosition"/> for the given project.</summary>
        /// <param name="projectId">ID of the project to act on.</param>
        /// <param name="onListChanged">Invoked after any action that modifies the project list.</param>
        /// <param name="screenPosition">Screen-space position at which to anchor the panel.</param>
        public void Show(string projectId, Action onListChanged, Vector2 screenPosition)
        {
            _currentProjectId = projectId;
            _onListChanged = onListChanged;
            _showFrame = Time.frameCount;

            EnsureBuilt();
            PositionPanel(screenPosition);
            _panel.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _panel.gameObject.SetActive(false);
        }

        #endregion

        #region Private Methods

        private void EnsureBuilt()
        {
            if (_items.Count > 0) return;

            var canvas = _panel.GetComponentInParent<Canvas>().rootCanvas;
            _uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            var container = _itemTemplate.transform.parent;

            // Group 1
            AddItem(container, "Open",                  OnOpen);
            AddSeparator(container);
            // Group 2
            AddItem(container, "Rename",                OnRename);
            AddItem(container, "Copy Project ID",       OnCopyProjectId);
            AddItem(container, "Show in File Explorer", OnShowInFileExplorer);
            AddSeparator(container);
            // Group 3
            AddItem(container, "Remove from List",      OnRemoveFromList);
            AddItem(container, "Delete from Device",    OnDeleteFromDevice);
        }

        private void AddItem(Transform container, string label, Action action)
        {
            var btn = Instantiate(_itemTemplate, container);
            btn.GetComponentInChildren<TMP_Text>().text = label;
            btn.onClick.AddListener(() => action());
            btn.gameObject.SetActive(true);
            _items.Add(btn);
        }

        private void AddSeparator(Transform container)
        {
            Instantiate(_separatorTemplate, container).SetActive(true);
        }

        private void PositionPanel(Vector2 screenPosition)
        {
            var canvas = _panel.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var panelParentRT = _panel.parent as RectTransform;
            if (panelParentRT == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panelParentRT, screenPosition, cam, out Vector2 localPoint);
            _panel.localPosition = localPoint;
        }

        private void OnOpen()
        {
            Hide();
            AppPersistentData.Project.OpenProject(_currentProjectId);
            AppRouter.Push(AppRoutes.Home).Execute();
        }

        private void OnRename()
        {
            Hide();
            if (!AppPersistentData.Project.GetById(_currentProjectId, out ProjectSave project)) return;
            _renamePopup.Show(_currentProjectId, project.Name);
        }

        private void OnCopyProjectId()
        {
            Hide();
            GUIUtility.systemCopyBuffer = _currentProjectId;
        }

        private void OnShowInFileExplorer()
        {
            Hide();
            if (!AppPersistentData.Project.GetById(_currentProjectId, out ProjectSave project)) return;
            Application.OpenURL("file://" + project.DirectoryPath);
        }

        private void OnRemoveFromList()
        {
            Hide();
            AppPersistentData.Project.RemoveProjectFromIndex(_currentProjectId);
            _onListChanged?.Invoke();
        }

        private void OnDeleteFromDevice()
        {
            Hide();
            AppPersistentData.Project.DeleteProject(_currentProjectId);
            _onListChanged?.Invoke();
        }

        #endregion
    }
}
