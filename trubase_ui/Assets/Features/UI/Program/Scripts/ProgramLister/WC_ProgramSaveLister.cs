using System.Collections.Generic;
using TMPro;
using TruOS.Features.AppData;
using TruOS.Utilities.UI.Listing;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TruOS.Features.UI.Program
{
    public class WC_ProgramSaveLister : MonoBehaviour
    {
        [SerializeField] private WC_Lister<Transform> _lister;
        public UnityAction<ProgramSave> OnProgramSheetSelected;
        [SerializeField] private GameObject _noItemsPlaceholder;

        public void Initialize(IReadOnlyList<ProgramSave> programSheets)
        {
            if (programSheets.Count == 0)
            {
                _noItemsPlaceholder.SetActive(true);
            }
            else
            {
                _noItemsPlaceholder.SetActive(false);
                _lister.Set(programSheets.Count, (item, index) =>
                {
                    item.GetComponentInChildren<TMP_Text>().text = programSheets[index].Name;
                    Button button = item.GetComponent<Button>();
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => OnProgramSheetSelected?.Invoke(programSheets[index]));
                });
            }
        }
    }
}