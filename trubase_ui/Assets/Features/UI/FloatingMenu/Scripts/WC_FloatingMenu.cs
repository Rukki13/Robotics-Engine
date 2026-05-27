using TMPro;
using TruOS.Utilities.UI.Listing;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TruOS.Features.UI.FloatingMenu
{
    public class WC_FloatingMenu : MonoBehaviour
    {
        [SerializeField] private WC_Lister<Transform> _itemLister;

        public void Initialize(int count, UnityAction<Transform, int> initializeCallback)
        {
            _itemLister.Set(count, initializeCallback);
        }

        public void Reset()
        {
            _itemLister.Clear();
        }
    }
}