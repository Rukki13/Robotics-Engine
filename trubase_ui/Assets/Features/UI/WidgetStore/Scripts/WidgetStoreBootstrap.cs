using TruOS.Features.UI.Jogging;
using TruOS.Features.UI.Joints;
using TruOS.Features.UI.Messages;
using UnityEngine;

namespace TruOS.Features.UI.WidgetStores
{
    public class WidgetStoreBootstrap : MonoBehaviour
    {
        [SerializeField] private WidgetStore _widgetStore;

        [Header("Widgets")]
        [SerializeField] private WC_JogController _jogControllerPrefab;
        [SerializeField] private WC_JointGroup _jointGroupPrefab;
        [SerializeField] private WC_MessageList _messageListPrefab;

        void Awake()
        {
            _widgetStore.Register(_jogControllerPrefab);
            _widgetStore.Register(_jointGroupPrefab);
            _widgetStore.Register(_messageListPrefab);
        }
    }
}