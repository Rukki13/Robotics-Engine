using System;
using System.IO;
using SFB;
using TMPro;
using TruOS.Shared.Features.AppData;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>Popup for creating a new project with title, directory, and description fields.</summary>
    public class WC_NewProjectPopup : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Popup")]
        [SerializeField] private GameObject _popupRoot;

        [Header("Inputs")]
        [SerializeField] private TMP_InputField _titleInput;
        [SerializeField] private TMP_InputField _directoryInput;
        [SerializeField] private TMP_InputField _descriptionInput;

        [Header("Buttons")]
        [SerializeField] private Button _browseButton;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _cancelButton;

        #endregion

        #region Private Fields

        private static readonly string FallbackDirectory =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _directoryInput.interactable = false;
            _browseButton.onClick.AddListener(OnBrowse);
            _confirmButton.onClick.AddListener(OnConfirm);
            _cancelButton.onClick.AddListener(OnCancel);
        }

        private void OnDestroy()
        {
            _browseButton.onClick.RemoveListener(OnBrowse);
            _confirmButton.onClick.RemoveListener(OnConfirm);
            _cancelButton.onClick.RemoveListener(OnCancel);
        }

        #endregion

        #region Public Methods

        public void Show()
        {
            _titleInput.text = string.Empty;
            _directoryInput.text = string.Empty;
            _descriptionInput.text = string.Empty;
            _popupRoot.SetActive(true);
        }

        public void Hide()
        {
            _popupRoot.SetActive(false);
        }

        #endregion

        #region Private Methods

        private void OnBrowse()
        {
            string startPath = string.IsNullOrEmpty(_directoryInput.text)
                ? FallbackDirectory
                : _directoryInput.text;

            StandaloneFileBrowser.OpenFolderPanelAsync("Select Project Directory", startPath, false, OnFolderSelected);
        }

        private void OnFolderSelected(string[] paths)
        {
            if (paths.Length > 0 && !string.IsNullOrEmpty(paths[0]))
                _directoryInput.text = paths[0];
        }

        private void OnConfirm()
        {
            if (string.IsNullOrWhiteSpace(_titleInput.text))
                return;

            string directory = string.IsNullOrWhiteSpace(_directoryInput.text)
                ? FallbackDirectory
                : _directoryInput.text;

            AppPersistentData.Project.CreateProject(directory, _titleInput.text.Trim(), _descriptionInput.text.Trim());
            Hide();
        }

        private void OnCancel()
        {
            Hide();
        }

        #endregion
    }
}
