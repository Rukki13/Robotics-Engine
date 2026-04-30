using TruOS.Shared.Features.AppData;
using UnityEngine;

namespace TruOS.TrubaseUI.Features.UI.Program
{
    public abstract class WC_ProgramNode : MonoBehaviour
    {
        public ProgramNode Node { get; private set; }

        public void Initialize(ProgramNode programNode)
        {
            Node = programNode;
            InitializeInternal();
        }

        protected abstract void InitializeInternal();
    }
}