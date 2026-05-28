using TruOS.Features.AppData;
using TruOS.Features.UI;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEngine;
using UnityEngine.UI;

public class WC_Emblem : MonoBehaviour
{
    [SerializeField] private Button emblemButton;
    [SerializeField] private GameObject settingsPopup;
    [SerializeField] private Theme _theme1;
    [SerializeField] private Theme _theme2;
    [SerializeField] private WC_Toggle _themeToggle;

    private void Start()
    {
        settingsPopup.SetActive(false);
        emblemButton.onClick.AddListener(OnEmblemClicked);

        if ( AppPersistentData.AppTheme != null)
        {
            _themeToggle.OnValueChanged += OnThemeToggleValueChanged;
            _themeToggle.SetValue(AppPersistentData.AppTheme.ActiveTheme == _theme1, notify: true, snap: true);
        }
    }

    private void OnEmblemClicked()
    {
        settingsPopup.SetActive(!settingsPopup.activeSelf);
    }

    private void OnThemeToggleValueChanged(bool isOn)
    {
        AppPersistentData.AppTheme.SetTheme(isOn ? _theme1 : _theme2);
    }

}
