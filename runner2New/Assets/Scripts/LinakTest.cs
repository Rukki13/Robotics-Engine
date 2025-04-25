using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LinakTest : MonoBehaviour
{
    [SerializeField] MicontrolLifter _lifter;

    [SerializeField] Button _setLengthButton;
    [SerializeField] Button _homeButton;
    [SerializeField] Button _gotoGoalButton;

    [SerializeField] TMP_InputField _lifterLengthInput;
    [SerializeField] TMP_InputField _goalPositionInput;

    [SerializeField] TMP_Text _positionOutput;

    private void Start()
    {
        _positionOutput.text = string.Empty;

        _lifterLengthInput.contentType = TMP_InputField.ContentType.DecimalNumber;
        _goalPositionInput.contentType = TMP_InputField.ContentType.DecimalNumber;

        _setLengthButton.onClick.AddListener(() =>
        {
            bool succ = float.TryParse(_lifterLengthInput.text, out float length);
            if (succ)
            {
                //_lifter.SetLifterLength(length);
            }
        });

        _homeButton.onClick.AddListener(() =>
        {
           // StartCoroutine(_lifter.HomeLifter(MiControl.ReferenceSwitch.NegativeLimitSwitch, 500.0f, 100.0f, 10.0f));
        });

        _gotoGoalButton.onClick.AddListener(() =>
        {
            bool succ = float.TryParse(_goalPositionInput.text, out float height);
            if (succ)
            {
                StartCoroutine(_lifter.SetLifterHeight(height, null));
            }
        });

        StartCoroutine(ShowPosition());
    }

    private IEnumerator ShowPosition()
    {
        while (true)
        {
            _positionOutput.text = _lifter.GetLifterHeight().ToString("F2");
            yield return new WaitForSecondsRealtime(0.1f);
        }
    }
}
