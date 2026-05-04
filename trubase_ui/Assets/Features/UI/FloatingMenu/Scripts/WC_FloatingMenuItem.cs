using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingMenu
{
    public class WC_FloatingMenuItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Image _iconImage;
        [SerializeField] private Button _button;
        public WC_FloatingMenu.ItemData Data { get; private set; }
        private UnityAction<int> _onClick;

        void Awake()
        {
            _button.onClick.AddListener(UI_OnClick);
        }

        public void Initialize(int id, WC_FloatingMenu.ItemData data)
        {
            Data = data;
            _text.text = data.Label;
            _iconImage.sprite = data.Icon;
            _onClick = data.OnSelected;
        }

        private void UI_OnClick()
        {
            _onClick?.Invoke(Data.Id);
        }
    }
}