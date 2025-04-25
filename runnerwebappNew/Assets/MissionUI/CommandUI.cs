using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public abstract class CommandUI : MonoBehaviour {
    public MissionCommand _command;
    public abstract void Decompile(MissionCommand cmd);
    public abstract MissionCommand Compile();

}
public abstract class CommandUI<T> : CommandUI where T : MissionCommand{
    public T crommad { get { return _command as T; } set { _command = value; } } 

}
