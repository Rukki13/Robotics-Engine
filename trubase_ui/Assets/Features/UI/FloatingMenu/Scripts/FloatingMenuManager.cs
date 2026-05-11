using TruOS.Shared.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingMenu
{
    public class FloatingMenuManager : MonoBehaviourR3
    {
        private static FloatingMenuManager _instance;
        public static FloatingMenuManager Instance
        {
            get
            {
                if (!_instance)
                    _instance = FindFirstObjectByType<FloatingMenuManager>();
                return _instance;
            }
        }

        [SerializeField] private RectTransform _canvasRT;
        [SerializeField] private WC_FloatingMenu _wc_floatingPanel;
        [SerializeField] private WC_FloatingMenu _floatingPanelPrefab;

        private ObjectPool<WC_FloatingMenu> _floatingPanelPool;

        protected override void Initialize()
        {
            if (_instance)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            _floatingPanelPool = new(
                createFunc: () =>
                {
                    var panel = Instantiate(_floatingPanelPrefab, _canvasRT);
                    panel.gameObject.SetActive(false);
                    return panel;
                },
                actionOnGet: panel => panel.gameObject.SetActive(true),
                actionOnRelease: panel => panel.gameObject.SetActive(false),
                actionOnDestroy: panel => Destroy(panel.gameObject),
                collectionCheck: false,
                defaultCapacity: 3,
                maxSize: 6
            );
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_instance == this)
                _instance = null;
        }


        public void RequestFloatingMenu(WC_FloatingMenu.ItemData[] items, Vector2 screenPosition = default)
        {
            if (screenPosition != default)
            {
                var canvas = _canvasRT.GetComponentInParent<Canvas>();
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRT, screenPosition, cam, out Vector2 localPoint);
                ((RectTransform)_wc_floatingPanel.transform).anchoredPosition = localPoint;
            }
            _wc_floatingPanel.Initialize(items);
            _wc_floatingPanel.gameObject.SetActive(true);
        }

        public void ReleaseFloatingMenu()
        {
            _wc_floatingPanel.Reset();
            _wc_floatingPanel.gameObject.SetActive(false);
        }
    }
}