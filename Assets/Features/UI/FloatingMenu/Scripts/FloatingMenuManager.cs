using TruOS.Features.Features.Utilities.R3;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace TruOS.Features.UI.FloatingMenu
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
        [SerializeField] private WC_FloatingMenu _floatingMenuPrefab;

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
                    var panel = Instantiate(_floatingMenuPrefab, _canvasRT);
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


        public WC_FloatingMenu RequestFloatingMenu(Vector2 screenPosition = default)
        {
            WC_FloatingMenu floatingMenu = _floatingPanelPool.Get();
            if (screenPosition != default)
            {
                // Calculate position
                var canvas = _canvasRT.GetComponentInParent<Canvas>();
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRT, screenPosition, cam, out Vector2 localPoint);

                ((RectTransform)floatingMenu.transform).anchoredPosition = localPoint;
            }
            floatingMenu.gameObject.SetActive(true);
            return floatingMenu;
        }

        public void ReleaseFloatingMenu()
        {
            _floatingMenuPrefab.Reset();
            _floatingMenuPrefab.gameObject.SetActive(false);
        }
    }
}