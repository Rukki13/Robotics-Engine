using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class StyledElement : MonoBehaviour
{
    public List<string> styles = new List<string>();

    
    public void OnEnable() {
        for (int i = 0; i < styles.Count; i++) {
            var style = GlobalStyle.main.styles.FirstOrDefault(val => val.name == styles[i]);
            if(style != null) {
                if (style.setImageColor) {
                    TryGetComponent<Image>(out var image);
                    image.color = style.imageColor;
                }
            }
        }
    }
}
