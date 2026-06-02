using TMPro;
using TruOS.Features.AppData;
using TruOS.Utilities.UI.Listing;
using UnityEngine;

namespace TruOS.Features.UI.Program
{
    public class WC_Component : MonoBehaviour
    {
        #region Serialized Fields
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private WC_Lister<WC_ComponentItem> _lister;
        [SerializeField] private WC_Lister<WC_ComponentItem> _fieldLister;
        #endregion

        #region Public Methods
        public void Initialize(ProgramExportedComponent componentEntry)
        {
            _titleText.text = $"{componentEntry.Name}.{componentEntry.Type.Name}";
            _lister.Set(componentEntry.Methods.Count, (item, index) =>
            {
                item.Initialize(componentEntry.Methods[index]);
            });
            _lister.Add(componentEntry.Fields.Count, (item, index) =>
            {
                item.Initialize(componentEntry.Fields[index]);
            });
        }
        #endregion
    }
}