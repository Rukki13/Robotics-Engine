using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.Features.UI.Utilities.Buttons.PlayButton
{
    public class WC_PlayButton : MonoBehaviour
    {
        #region Serialized Fields
        [SerializeField] private PointerPressEvent _pressEvent;
        [SerializeField] private GraphicConfig[] _playingStateGraphics;
        [SerializeField] private GraphicConfig[] _pausedStateGraphics;
        [SerializeField] private GraphicConfig[] _stoppedStateGraphics;
        [SerializeField] private GraphicConfig[] _disabledStateGraphics;
        #endregion

        #region Public Methods
        public void SetState(State state)
        {
            switch (state)
            {
                case State.Playing:
                    ApplyGraphicConfig(_playingStateGraphics);
                    break;
                case State.Paused:
                    ApplyGraphicConfig(_pausedStateGraphics);
                    break;
                case State.Stopped:
                    ApplyGraphicConfig(_stoppedStateGraphics);
                    break;
                case State.Disabled:
                    ApplyGraphicConfig(_disabledStateGraphics);
                    break;
            }
        }

        public void SubscribeOnClick(UnityAction<PointerEventData> callback)
        {
            _pressEvent.SubscribeOnPointerDown(callback);
        }

        public void UnsubscribeOnClick(UnityAction<PointerEventData> callback)
        {
            _pressEvent.UnsubscribeOnPointerDown(callback);
        }
        #endregion

        #region Private Methods
        private void ApplyGraphicConfig(GraphicConfig[] configs)
        {
            foreach (var config in configs)
            {
                if (config.Graphic)
                {
                    config.Graphic.color = config.Color;
                    config.Graphic.gameObject.SetActive(config.isEnabled);
                }
            }
        }
        #endregion

        #region Types
        [System.Serializable]
        private struct GraphicConfig
        {
            public Graphic Graphic;
            public Color Color;
            public bool isEnabled;
        }

        public enum State
        {
            Playing,
            Paused,
            Stopped,
            Disabled
        }
        #endregion
    }
}