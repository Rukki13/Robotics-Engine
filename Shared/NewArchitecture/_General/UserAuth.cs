using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UserAuth : MonoBehaviour {
    private static UserAuth _main; 
    public static UserAuth main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<UserAuth>();
            }
            return _main;
        }
    }
    public string name = "truuser";
    public string password = "";
   
    
    public IEnumerator Initialize() {
        yield return null;
    }
    public bool IsAuthorized(string name, string password) {
        return name == this.name && password == this.password;
    }

    public string GetAuth() {
        return "";
        //return string.IsNullOrWhiteSpace(name) ? "" : $"{name}:{password}@"; //AUTHDISABLE
    }
}
