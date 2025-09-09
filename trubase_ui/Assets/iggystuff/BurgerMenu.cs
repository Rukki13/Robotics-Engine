using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BurgerMenu : MonoBehaviour
{
    public void Toggle()
    {
        gameObject.SetActive(!gameObject.activeSelf);
    }    
}
