using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using UnityEngine;
using System;

public class LayoutElement : MonoBehaviour {
    public RectTransform rectTransform { get { return transform as RectTransform; } }

    public bool breakpoint;
    // Start is called before the first frame update
    void Start() {

    }

    // Update is called once per frame
    void Update() {
       
        if (position == Position.Layout) {
            rectTransform.pivot = new Vector2(0, 1);
            rectTransform.anchorMin = new Vector2(0, 1);
            rectTransform.anchorMax = new Vector2(0, 1);
        }
    }

    public Vector2 size;
    public Vector2 innerSize;
    public Vector2 outerSize;
    public Vector2 localPos;

    public Size sizeHorizontal;
    public Size sizeVertical;
    public Offset padding;
    public Offset margin;

    public float minWidth = 0;
    public float minHeight = 0;
    public float maxWidth = float.MaxValue;
    public float maxHeight = float.MaxValue;
    public Flow flow;
    public Position position;
    public enum Flow {
        Inline,
        Break,
    }
    public enum Position {
        Relative,
        Layout,
    }
    [Serializable]
    public struct Offset {
        public float top;
        public float left;
        public float right;
        public float bottom;
        public float horizontal { get { return left + right; } }
        public float vertical { get { return top + bottom; } }
    }
    public enum Size {
        Static,
        Expand,
        Content,
    }



    class LayoutRow {
        public Vector2 pos;
        public Vector2 size;
        public List<LayoutElement> elements = new List<LayoutElement>();
        public List<LayoutElement> expandHorizontal = new List<LayoutElement>();
        public List<LayoutElement> expandVertical = new List<LayoutElement>();
        public Vector2 availableExpandSize;
        public Vector2 expandSum;

    }

    public void CalcLayout(Offset parentPadding, Vector2 parentTempInnerSize) {
       
        if (!gameObject.activeSelf) {
            return;
        }

        if (breakpoint) {
            breakpoint = breakpoint;
        }
        //rectTransform.sizeDelta = fixedRect.size;
        //rectTransform.anchoredPosition = new Vector2(fixedRect.position.x, -fixedRect.position.y);
        if (position == Position.Layout) {
            rectTransform.pivot = new Vector2(0, 1);
            rectTransform.anchorMin = new Vector2(0, 1);
            rectTransform.anchorMax = new Vector2(0, 1);
        }
        List<LayoutElement> layoutChildren = new List<LayoutElement>();
        List<LayoutElement> relativeChildren = new List<LayoutElement>();


        for (int i = 0; i < transform.childCount; i++) {
            var child = transform.GetChild(i);
            var layoutChild = child.GetComponent<LayoutElement>();

            if (layoutChild == null) {
                layoutChild = child.gameObject.AddComponent<LayoutElement>();
            }
            if (layoutChild.position == Position.Layout) {
                layoutChildren.Add(layoutChild);
            } else {
                relativeChildren.Add(layoutChild);
            }
        }

        for (int i = 0; i < layoutChildren.Count; i++) {
            var child = layoutChildren[i];
            child.size = new Vector2(child.minWidth, child.minHeight);
            child.innerSize = new Vector2(child.minWidth, child.minHeight);
            child.outerSize = new Vector2(child.minWidth, child.minHeight);
        }

        if (sizeHorizontal == Size.Static) {
            size.x = Mathf.Max(rectTransform.rect.size.x, minWidth);
            outerSize.x = size.x + margin.horizontal;
        }
        if (sizeVertical == Size.Static) {
            size.y = Mathf.Max(rectTransform.rect.size.y, minHeight); 
            outerSize.y = size.y + margin.vertical;

        }
        innerSize = new Vector2(size.x - padding.horizontal, size.y - padding.vertical);


        float maxLineWidth = maxWidth - padding.horizontal;
        if (sizeHorizontal == Size.Static) {
            maxLineWidth = innerSize.x;
        }

        //Calculate Layout

        if (breakpoint) {
            breakpoint = breakpoint;
        }
        for (int i = 0; i < layoutChildren.Count; i++) {
            var child = layoutChildren[i];


            if (child.sizeHorizontal != Size.Expand && child.sizeVertical != Size.Expand) {
                child.CalcLayout(padding, innerSize);
            } else {
                child.outerSize.x = child.margin.horizontal;

                if (child.sizeVertical == Size.Static) {
                    child.size.y = Mathf.Max(child.minHeight, child.rectTransform.rect.size.y);
                    child.outerSize.y = child.size.y + child.margin.vertical;
                }

                if (child.sizeHorizontal == Size.Static) {
                    child.size.x = Mathf.Max(child.minWidth, child.rectTransform.rect.size.x);
                    child.outerSize.x = child.size.x + child.margin.horizontal;
                }
            }
        }
        if (breakpoint) {
            breakpoint = breakpoint;
        }
        List<LayoutRow> layoutRows = new List<LayoutRow>();
        LayoutRow currentRow = new LayoutRow();
        layoutRows.Add(currentRow);

        for (int i = 0; i < layoutChildren.Count; i++) {
            LayoutElement child = layoutChildren[i];
            if (!child.gameObject.activeSelf) {
                continue;
            }
            if (child.flow == Flow.Break && currentRow.elements.Count > 0) {
                currentRow = new LayoutRow();
                layoutRows.Add(currentRow);
            }
            if (currentRow.size.x + child.outerSize.x > maxLineWidth && currentRow.elements.Count > 0) {
                currentRow = new LayoutRow();
                layoutRows.Add(currentRow);
            }
            if (child.sizeHorizontal == Size.Expand) {
                currentRow.expandHorizontal.Add(child);
            }
            if (child.sizeVertical == Size.Expand) {
                currentRow.expandVertical.Add(child);
            }
            currentRow.elements.Add(child);
            currentRow.size.x += child.outerSize.x;
            currentRow.size.y = Mathf.Max(currentRow.size.y, child.outerSize.y);

            
        }

        float yOffset = 0;
        float realMaxRowWidth = 0;
        float availableSpaceY = Mathf.Max(0, innerSize.y - layoutRows.Sum(val => val.size.y));
        float expandSpaceY = availableSpaceY / layoutRows.Where(val => val.expandVertical.Count > 0).Count();

        for (int i = 0; i < layoutRows.Count; i++) {
            var row = layoutRows[i];
            row.pos.y = yOffset;

            float availableSpaceX = Mathf.Max(0, innerSize.x - row.size.x);
            //expand Horizontal
            float expandSpaceX = availableSpaceX / row.expandHorizontal.Count;
            for (int j = 0; j < row.expandHorizontal.Count; j++) {
                var current = row.expandHorizontal[j];
                current.size.x = Mathf.Max(current.minWidth, expandSpaceX);
                current.outerSize.x = current.size.x + current.margin.horizontal;
                current.innerSize.x = current.size.x - current.padding.horizontal;

                if (current.sizeVertical != Size.Expand) {
                    current.CalcLayout(padding, innerSize);
                }
            }



            //Row height 
            for (int j = 0; j < row.elements.Count; j++) {
                var element = row.elements[j];
                row.size.y = Mathf.Max(row.size.y, element.outerSize.y);
            }
            if (row.expandVertical.Count > 0) {
                row.size.y += expandSpaceY;
            }

            //expandVertical
            for (int j = 0; j < row.expandVertical.Count; j++) {
                var current = row.expandVertical[j];
                current.outerSize.y = Mathf.Max(current.minHeight, row.size.y);
                current.size.y = current.outerSize.y - current.margin.vertical;
                current.innerSize.y = current.size.y - current.padding.vertical;

                current.CalcLayout(padding, innerSize);
            }

            float xOffset = 0;
            for (int j = 0; j < row.elements.Count; j++) {
                var element = row.elements[j];
                element.localPos = new Vector2(xOffset, yOffset);
                xOffset += element.outerSize.x;
            }

            yOffset += row.size.y;

            realMaxRowWidth = Mathf.Max(realMaxRowWidth, row.size.x);
        }

        if (sizeHorizontal == Size.Content) {
            size.x = Mathf.Max(Mathf.Min(realMaxRowWidth + padding.horizontal, maxWidth), minWidth);
            innerSize.x = size.x - padding.horizontal;
            outerSize.x = size.x + margin.horizontal;
        }
        if (sizeVertical == Size.Content) {
            size.y = Mathf.Max(Mathf.Min(yOffset + padding.vertical, maxHeight), minHeight);
            innerSize.y = size.y - padding.vertical;
            outerSize.y = size.y + margin.vertical;
        }


        for (int i = 0; i < relativeChildren.Count; i++) {
            relativeChildren[i].CalcLayout(margin, innerSize);
        }

        if(sizeVertical != Size.Static &&
            rectTransform.pivot == new Vector2(0, 1) &&
            rectTransform.anchorMin == new Vector2(0, 1)) {
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, size.y);
        }

        if (sizeHorizontal != Size.Static &&
            rectTransform.pivot == new Vector2(0, 1) &&
            rectTransform.anchorMax == new Vector2(0, 1)) {
            rectTransform.sizeDelta = new Vector2(size.x, rectTransform.sizeDelta.y);
        }
        if (position == Position.Layout) {
            rectTransform.anchoredPosition = new Vector2(localPos.x + margin.left + parentPadding.left, -localPos.y - margin.top - parentPadding.top);
        }
        if (breakpoint) {
            breakpoint = false;
        }
    }

}
