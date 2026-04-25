using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TruOS.TrubaseUI.Features.UI.FloatingPanels
{
    /// <summary>
    /// Lightweight listener that fires an event when the RectTransform's dimensions change.
    /// Attach to content injected into a WC_FloatingPanel.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ContentSizeListener : UIBehaviour
    {
        public event Action OnSizeChanged;

        protected override void OnRectTransformDimensionsChange()
        {
            OnSizeChanged?.Invoke();
        }
    }
}
