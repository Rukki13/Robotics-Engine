using TMPro;
using TruOS.Features.UI.FloatingPanels;
using UnityEngine;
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

        public State CurrentState { get; private set; }

        private float _timer;
        private bool _isAnimating;
        private bool _stateSet;

        private void Start()
        {
            if (!_stateSet)
                SetState(State.Disconnected);
        }

        private void Update()
        {
            if (!_isAnimating || _currentGraphics == null)
                return;

            _timer += Time.deltaTime;

            if (_timer < _frameDuration)
                return;

            _timer = 0f;

            AdvanceFrames();
            ApplyGraphics();
        }

        public void SetState(State state)
        {
            _stateSet = true;

            // Ignore redundant state changes
            if (CurrentState == state && _currentGraphics != null)
                return;

            // Reset previous animation frames
            ResetCurrentFrames();

            CurrentState = state;

            UpdateText();

            // Select graphics set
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

                default:
                    _currentGraphics = null;
                    break;
            }

            _timer = 0f;

            _isAnimating = HasAnimatedGraphics(_currentGraphics);

            ApplyGraphics();
        }

        private void ApplyGraphics()
        {
            if (_currentGraphics == null)
                return;

            for (int i = 0; i < _currentGraphics.Length; i++)
            {
                GraphicState graphicState = _currentGraphics[i];

                if (graphicState.Graphic == null)
                    continue;

                graphicState.Graphic.enabled = graphicState.IsEnabled;

                if (!graphicState.IsEnabled)
                    continue;

                if (graphicState.Frames != null && graphicState.Frames.Length > 0)
                {
                    graphicState.Graphic.color =
                        graphicState.Frames[graphicState.CurrentFrame];
                }
            }
        }

        private void AdvanceFrames()
        {
            if (_currentGraphics == null)
                return;

            for (int i = 0; i < _currentGraphics.Length; i++)
            {
                GraphicState graphicState = _currentGraphics[i];

                if (graphicState.Frames == null || graphicState.Frames.Length <= 1)
                    continue;

                graphicState.CurrentFrame =
                    (graphicState.CurrentFrame + 1) %
                    graphicState.Frames.Length;
            }
        }

        private void ResetCurrentFrames()
        {
            if (_currentGraphics == null)
                return;

            for (int i = 0; i < _currentGraphics.Length; i++)
            {
                _currentGraphics[i].CurrentFrame = 0;
            }
        }

        private bool HasAnimatedGraphics(GraphicState[] graphics)
        {
            if (graphics == null)
                return false;

            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i].Frames != null &&
                    graphics[i].Frames.Length > 1)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateText()
        {
            if (_text == null)
                return;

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
        private class GraphicState
        {
            public Graphic Graphic;
            public Color[] Frames;
            public bool IsEnabled;

            [HideInInspector]
            public int CurrentFrame;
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