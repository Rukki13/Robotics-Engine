using TMPro;
using TruOS.Shared.Features.AppData;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.ProjectManagement.UI
{
    /// <summary>Popup for renaming an existing project.</summary>
    public class WC_RenameProjectPopup : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Popup")]
        [SerializeField] private GameObject _popupRoot;

        [Header("Inputs")]
        [SerializeField] private TMP_InputField _nameInput;

        [Header("Buttons")]
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _cancelButton;

        #endregion

        #region Private Fields

        private string _projectId;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _confirmButton.onClick.AddListener(OnConfirm);
            _cancelButton.onClick.AddListener(OnCancel);
        }

        private void OnDestroy()
        {
            _confirmButton.onClick.RemoveListener(OnConfirm);
            _cancelButton.onClick.RemoveListener(OnCancel);
        }

        #endregion

        #region Public Methods

        /// <summary>Pre-populates the name field with <paramref name="currentName"/> and shows the popup.</summary>
        public void Show(string projectId, string currentName)
        {
            _projectId = projectId;
            _nameInput.text = currentName;
            _popupRoot.SetActive(true);
        }

        public void Hide()
        {
            _popupRoot.SetActive(false);
        }

        #endregion

        #region Private Methods

        private void OnConfirm()
        {
            if (string.IsNullOrWhiteSpace(_nameInput.text))
                return;

            AppPersistentData.Project.RenameProject(_projectId, _nameInput.text);
            Hide();
        }

        private void OnCancel()
        {
            Hide();
        }

        #endregion
    }
}
