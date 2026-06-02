using System;
using R3;
using TMPro;
using TruOS.Features.AppData;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TruOS.Features.UI.Program
{
    [RequireComponent(typeof(Button))]
    public class WC_ProgramTab : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private GameObject _unsavedIcon;

        public ProgramSave ProgramSheet { get; private set; }
        private IDisposable _dirtySubscription;

        public void Initialize(ProgramSave programSheet, UnityAction<WC_ProgramTab> clickCallback)
        {
            _dirtySubscription?.Dispose();

            ProgramSheet = programSheet;
            _nameText.text = programSheet.Name;

            Button button = GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => clickCallback?.Invoke(this));

            if (_unsavedIcon)
                _unsavedIcon.SetActive(programSheet.IsDirty);

            _dirtySubscription = programSheet.IsDirtyChanged.Subscribe(OnDirtyChanged);
        }

        public void SetSelected(bool selected)
        {
            _nameText.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
        }

        private void OnDirtyChanged(bool isDirty)
        {
            if (_unsavedIcon)
                _unsavedIcon.SetActive(isDirty);
        }

        private void OnDestroy()
        {
            _dirtySubscription?.Dispose();
        }
    }
}
