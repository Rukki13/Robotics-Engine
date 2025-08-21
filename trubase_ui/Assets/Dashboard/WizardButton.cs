using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class WizardButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public ButtonData data;
    public TMPro.TMP_Text NameText;

    private RectTransform rectTransform;
    private Canvas canvas;
    private Vector2 offset;
    public RuntimeButtonEditor editor;

    List<Vector2> lastPositions = new List<Vector2>();
    private void Start()
    {
        editor = RuntimeButtonEditor.main; 
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
    }

    public void Init(ButtonData data)
    {
        this.data = data;

        RectTransform rt = this.GetComponent<RectTransform>();
        rt.anchoredPosition = data.position;
        rt.sizeDelta = data.size;
        NameText.text = data.name;

        Image img = this.GetComponent<Image>();
        if (img != null) img.color = data.color;
    }

    public void LoadProgram()
    {
        if (editor.editMode)
        {
            if (!dragged)
                editor.OpenButtonPanel(data);
            return;
        }
        else
        {
            Debug.Log("Load Program " + data.functionData);
            editor.MoveImageYToButton(rectTransform.localPosition.y);
            (EnvironmentManager.main.activeEnvironment.GetComponentInChildren<ProgramController>() as IProgramControll).AddProgramToQueueByName(data.functionData);

            Debug.Log(data.picturepath);
            UIManager.main.ShowPicture(data.picturepath);
            //TODO
        }
    }

    Vector2 startpos;
    bool dragged = false;
    public void OnBeginDrag(PointerEventData eventData)
    {
        if(editor.editMode)
        {
            editor.currentButtonId = data.id;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out offset
            );
            startpos = rectTransform.anchoredPosition;
            lastPositions.Add(startpos);
            offset = rectTransform.anchoredPosition - offset;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (editor.editMode)
        {
            Vector2 pos;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out pos))
            {
                if(!dragged && Vector2.Distance(startpos, pos + offset) < 15)
                {
                    //avoid small drag on click
                    return;
                }
                else
                {
                    rectTransform.anchoredPosition = pos + offset;
                    //startpos = Vector2.negativeInfinity;
                    dragged = true;
                }
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (editor.editMode)
        {
            editor.UpdatePositionFromDrag(data.id, rectTransform.anchoredPosition);
            data.position = rectTransform.anchoredPosition;
            dragged = false;
            editor.undoButton.gameObject.SetActive(true);
        }
    }

    public void BackToLastPosition()
    {
        int lastindex = lastPositions.Count - 1;
        if (lastindex >= 0)
        {
            rectTransform.anchoredPosition = lastPositions[lastindex];
            editor.UpdatePositionFromDrag(data.id, rectTransform.anchoredPosition);
            lastPositions.RemoveAt(lastindex);
            if(lastPositions.Count < 1)
            {
                editor.undoButton.gameObject.SetActive(false);
            }
        }
    }
}
