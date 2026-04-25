using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingPanels
{
    public class WC_FPW_Connection : WC_FPW
    {
        [Header("Connection Widget")]
        [SerializeField] private TMP_Text _text;

        [Header("Animation")]
        [SerializeField] private float _frameDuration = 0.2f;
        [SerializeField] private GraphicState[] _connectingGraphics;
        [SerializeField] private GraphicState[] _connectedGraphics;
        [SerializeField] private GraphicState[] _disconnectedGraphics;
        [SerializeField] private GraphicState[] _reconnectingGraphics;
        private GraphicState[] _currentGraphics;
        public State CurrentState;
        private float _timer;
        private bool _isAnimating = false;

        void Update()
        {
            if (!_isAnimating)
                return;
            AnimateGraphics();

            SetState(State.Connecting);
        }

        public void SetState(State state)
        {
            // Reset old Graphics
            if (_currentGraphics != null)
            {
                for (var i = 0; i < _currentGraphics.Length; i++)
                {
                    _currentGraphics[i].CurrentFrame = 0;
                }
            }
            // Set new state
            CurrentState = state;
            // Text
            UpdateText();
            // Init Graphics
            switch (CurrentState)
            {
                case State.Connecting:
                    _currentGraphics = _connectingGraphics;
                    break;
                case State.Connected:
                    _currentGraphics = _connectedGraphics;
                    break;
                case State.Disconnected:
                    _currentGraphics = _disconnectedGraphics;
                    break;
                case State.Reconnecting:
                    _currentGraphics = _reconnectingGraphics;
                    break;
            }
            if (_currentGraphics != null)
            {
                for (var i = 0; i < _currentGraphics.Length; i++)
                {
                    _currentGraphics[i].Graphic.enabled = _currentGraphics[i].IsEnabled;
                }
            }

            _timer = 0f;
            if (_currentGraphics.Length > 1)
                _isAnimating = true;
            else
                _isAnimating = false;
            UpdateGraphics();
        }

        private void UpdateGraphics()
        {
            if (_currentGraphics == null)
                return;

            for (var i = 0; i < _currentGraphics.Length; i++)
            {
                if (_currentGraphics[i].IsEnabled)
                    _currentGraphics[i].Graphic.enabled = true;

                if (_currentGraphics[i].Frames.Length > 0)
                {
                    _currentGraphics[i].CurrentFrame = (_currentGraphics[i].CurrentFrame + 1) % _currentGraphics[i].Frames.Length;
                    _currentGraphics[i].Graphic.color = _currentGraphics[i].Frames[_currentGraphics[i].CurrentFrame];
                }
            }
        }

        private void AnimateGraphics()
        {
            _timer += Time.deltaTime;
            if (_timer < _frameDuration)
                return;

            _timer = 0f;
            UpdateGraphics();
            // Increment frames
            for (int i = 0; i < _currentGraphics.Length; i++)
            {
                _currentGraphics[i].CurrentFrame = (_currentGraphics[i].CurrentFrame + 1) % _currentGraphics[i].Frames.Length;
            }
        }

        private void UpdateText()
        {
            switch (CurrentState)
            {
                case State.Connecting:
                    _text.text = "Connecting";
                    break;
                case State.Connected:
                    _text.text = "Connected";
                    break;
                case State.Disconnected:
                    _text.text = "Disconnected";
                    break;
                case State.Reconnecting:
                    _text.text = "Reconnecting";
                    break;
            }
        }

        [System.Serializable]
        private struct GraphicState
        {
            public Graphic Graphic;
            public Color[] Frames;
            public bool IsEnabled;
            [HideInInspector] public int CurrentFrame;
        }

        public enum State
        {
            Connecting,
            Connected,
            Disconnected,
            Reconnecting,
        }
    }
}
