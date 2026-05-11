using System;
using System.IO;
using TMPro;
using TruOS.Shared.Features.AppData;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static TruOS.Shared.Features.AppData.Project;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>List item widget displaying metadata for a single project.</summary>
    public class WC_ProjectItem : MonoBehaviour, IPointerClickHandler
    {
        #region Serialized Fields

        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _lastModifiedText;
        [SerializeField] private TMP_Text _locationText;
        [SerializeField] private TMP_Text _sizeText;
        [SerializeField] private Button _optionsButton;

        #endregion

        #region Private Fields

        private ProjectSave _projectSave;
        private ProjectIndex_Entry _projectIndexEntry;
        private WC_ProjectOptionsMenu _optionsMenu;
        private Action _onChanged;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _optionsButton.onClick.AddListener(ShowOptionsMenu);
        }

        private void OnDestroy()
        {
            _optionsButton.onClick.RemoveListener(ShowOptionsMenu);
        }

        #endregion

        #region Public Methods

        public void Initialize(ProjectSave projectSave)
        {
            _projectSave = projectSave;
            _projectIndexEntry = null;
            Refresh();
        }

        /// <summary>Initializes the item from an index entry, used when the project save file cannot be found on disk.</summary>
        public void Initialize(ProjectIndex_Entry projectIndexEntry, bool nonExistent = false)
        {
            _projectIndexEntry = projectIndexEntry;
            _projectSave = null;
            Refresh();
        }

        public bool MatchesSearch(string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            string name = _projectSave?.Name ?? _projectIndexEntry?.Name ?? string.Empty;
            string id = _projectSave?.Id ?? _projectIndexEntry?.Id ?? string.Empty;
            return name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || id.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Provides the shared options menu and a callback invoked after any list-modifying action.</summary>
        public void SetContext(WC_ProjectOptionsMenu optionsMenu, Action onChanged)
        {
            _optionsMenu = optionsMenu;
            _onChanged = onChanged;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                ShowOptionsMenu();
        }

        #endregion

        #region Private Methods

        private string GetProjectId() => _projectSave?.Id ?? _projectIndexEntry?.Id;

        private void ShowOptionsMenu()
        {
            if (_optionsMenu == null)
            {
                Debug.LogError("WC_ProjectItem: _optionsMenu is null. Wire WC_ProjectOptionsMenu in WC_ProjectList.", this);
                return;
            }
            _optionsMenu.Show(GetProjectId(), _onChanged, (Vector2)UnityEngine.Input.mousePosition);
        }

        private void Refresh()
        {
            if (_projectSave != null)
            {
                _nameText.text = _projectSave.Name;
                if (_lastModifiedText)
                    _lastModifiedText.text = $"{_projectSave.LastModifiedAt.ToLocalTime():g}";
                if (_locationText)
                    _locationText.text = ShortenPath(_projectSave.DirectoryPath);
                if (_sizeText)
                    _sizeText.text = FormatSize(GetDirectorySize(_projectSave.DirectoryPath));
            }
            else
            {
                _nameText.text = _projectIndexEntry.Name;
                if (_lastModifiedText)
                    _lastModifiedText.text = "(Project data not found)";
                if (_locationText)
                    _locationText.text = ShortenPath(_projectIndexEntry.DirectoryPath);
                if (_sizeText)
                    _sizeText.text = "-";
            }
        }

        private static string ShortenPath(string path)
        {
            string parent = Path.GetFileName(Path.GetDirectoryName(path));
            string folder = Path.GetFileName(path);
            return $"...\\{parent}\\{folder}";
        }

        private static long GetDirectorySize(string path)
        {
            if (!Directory.Exists(path)) return 0;
            long size = 0;
            foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                size += new FileInfo(file).Length;
            return size;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
            return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
        }

        #endregion
    }
}
