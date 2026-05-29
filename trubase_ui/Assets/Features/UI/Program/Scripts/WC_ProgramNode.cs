using System;
using System.Collections.Generic;
using TruOS.Features.AppData;
using UnityEngine;

namespace TruOS.Features.UI.Program
{
    public abstract class WC_ProgramNode : MonoBehaviour
    {
        protected static readonly Type TYPE_FLOAT = typeof(float);
        protected static readonly Type TYPE_INT = typeof(int);
        protected static readonly Type TYPE_STRING = typeof(string);
        protected const string STR_COMMA_SPACE = ", ";

        [Header("Program Node")]
        [SerializeField] private RectTransform _contentParent;

        #region Public Properties
        public ProgramNode Node { get; private set; }
        protected WidgetGrid Grid { get; private set; }
        #endregion

        private bool _isSetup = false;

        public void Bind(ProgramNode node)
        {
            EnsureSetup();
            Node = node;
            BuildWidget();
        }

        protected void BuildWidget()
        {
            EnsureSetup();
            Grid.Clear();
            BuildWidgetInternal();
        }

        /// <summary>
        /// Never call this directly. Instead, call BuildWidget()
        /// </summary>
        protected abstract void BuildWidgetInternal();

        protected void UpdateContentParent()
        {
            EnsureSetup();
            _contentParent.sizeDelta = new Vector2(Grid.Width, Grid.Height);
        }

        protected void EnsureSetup()
        {
            if (_isSetup) return;

            Node = null;
            Grid ??= new WidgetGrid(_contentParent);
            Grid.Initialize(ProgramNodeWidgetBuilder.Instance.NodeHeight);
            Setup();
            _isSetup = true;
        }

        /// <summary>
        /// Never call this method directly. Instead, call EnsureInitialized()
        /// </summary>
        protected abstract void Setup();
    }
}
