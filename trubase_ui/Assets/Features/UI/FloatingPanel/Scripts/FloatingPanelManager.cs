using System.Collections.Generic;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.FloatingPanels
{
    public class FloatingPanelManager : MonoBehaviour
    {
        private static FloatingPanelManager _instance;
        public static FloatingPanelManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindFirstObjectByType<FloatingPanelManager>();
                return _instance;
            }
        }

        [SerializeField]
        private WC_FloatingPanel _panelPrefab;

        [SerializeField]
        private RectTransform _panelParent;

        [SerializeField]
        private int _preloadCount = 2;

        private readonly Stack<WC_FloatingPanel> _pool = new();
        private readonly HashSet<WC_FloatingPanel> _active = new();

        #region Unity Lifecycle

        private void Awake()
        {
            for (int i = 0; i < _preloadCount; i++)
                _pool.Push(InstantiatePanel());
            _instance = this;
        }

        void OnDestroy()
        {
            _instance = null;
        }

        #endregion

        #region Public Methods

        public WC_FloatingPanel RequestPanel(string title, RectTransform content)
        {
            WC_FloatingPanel panel = _pool.Count > 0 ? _pool.Pop() : InstantiatePanel();
            panel.gameObject.SetActive(true);
            panel.Initialize(title, content);
            _active.Add(panel);
            return panel;
        }

        public void ReturnPanel(WC_FloatingPanel panel)
        {
            if (panel == null || !_active.Remove(panel))
                return;

            panel.ClearContent(false);
            panel.gameObject.SetActive(false);
            _pool.Push(panel);
        }

        #endregion

        #region Private Methods

        private WC_FloatingPanel InstantiatePanel()
        {
            WC_FloatingPanel instance = Instantiate(_panelPrefab, _panelParent);
            instance.gameObject.SetActive(false);
            return instance;
        }

        #endregion
    }
}
