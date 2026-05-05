using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace TruOS.Shared
{
    public class Tooltip : Attribute
    {
        public string tooltip;
        public Tooltip(string tooltip)
        {
            this.tooltip = tooltip;
        }
    }
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Parameter)]
    public class DisplayAs : Attribute
    {
        public string name;
        public ValueDisplayType displayType;
        public string minValueFieldName;
        public string maxValueFieldName;
        public DisplayAs(string name, ValueDisplayType display = ValueDisplayType.Default, string minValueFieldName = null, string maxValueFieldName = null)
        {
            this.name = name;
            this.displayType = display;
        }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class Configurable : Attribute
    {
        public PermissionLevel permissionLevel;
        public int order = 0;
        public enum PermissionLevel
        {
            Developer,
            Admin,
            User,
        }
        public Configurable() { this.permissionLevel = PermissionLevel.Admin; }
        public Configurable(PermissionLevel permissionLevel) { this.permissionLevel = permissionLevel; }
    }



    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class EnvironmentObjectCreateMenuAttr : Attribute
    {
        public int order;
        public string menuPath;
        public EnvironmentObjectCreateMenuAttr(string menuPath, int order = 0)
        {
            this.order = order;
            this.menuPath = menuPath;
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class Persistent : Attribute
    {

    }

    // Do not change order of this.
    public enum ValueDisplayType
    {
        Default,
        Joystick,
        Toggle,
        Slider,


        None,
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class RealtimeControll : Attribute
    {
        public string name;
        public ValueDisplayType displayType;
        public float delayCutoff;
        public RealtimeControll(string name, ValueDisplayType displayType, float delayCutoff = -1)
        {
            this.name = name;
            this.displayType = displayType;
            this.delayCutoff = delayCutoff;
        }
    }
    //TODO still load from old missions but dont show for new creation
    [AttributeUsage(AttributeTargets.Method)]
    public class Depreceated : Attribute
    {

    }


    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class Realtime : Attribute
    {
        public enum RealtimeLevel
        {
            Always,
            Timed,
            OnChange,
            OnRequest,
            Streamed,
            StreamedOnRequest,
        }
        public RealtimeLevel level;
        public float interval;
        public string[] ask;
        public string changeDatetimeField;
        public Realtime(RealtimeLevel level, float interval = 0, string[] ask = null, string changeDatetimeField = null)
        {
            this.level = level;
            this.interval = interval;
            this.ask = ask;
            this.changeDatetimeField = changeDatetimeField;
            if (level == RealtimeLevel.OnChange && changeDatetimeField == null)
            {
                throw new Exception("Onchange realtime level needs datetime field!");
            }
        }

    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ExportFunction : Attribute
    {
        public string name;
        public int order;

        public Type customDisplay;
        public string tooltip;
        public ExportFunction(string name, Type returnType = null)
        {
            this.name = name;
        }
    }

    [AttributeUsage(AttributeTargets.Parameter)]
    public class ExportParameter : System.Attribute
    {
        public string name;
        public bool detail;

        public string realtimeParameterName;
        //public Func<UIProgramBlock, bool> condition;
        public LayoutElement.Flow flow;

        public Type variableType;


        public object defaultValue;

        public ExportParameter(string name, DisplayType d = DisplayType.Default)
        {
            this.name = name;
        }



        //public ExportParameter(string name, Func<UIProgramBlock, bool> condition) {
        //    this.condition = condition;
        //    this.name = name;
        //}
        public enum DisplayType
        {
            Default,
            Range,
            Dropdown,
            SideBySideFunctionList,
            TopBottomFunctionList,
        }
    }
    [AttributeUsage(AttributeTargets.Field)]
    public class ExportEnumValue : System.Attribute
    {
        public string name;

        public ExportEnumValue(string name)
        {
            this.name = name;
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class ExportVariable : Attribute
    {
        public string name;
        public bool write;
        public bool read;
        public int order;
        public ExportVariable(string name, bool write = true, bool read = true)
        {
            this.name = name;
            this.write = write;
            this.read = read;
        }
    }
    public class RobotTooltip : Attribute
    {
        public string headder;
        public string text;

        public RobotTooltip(string headder, string text)
        {
            this.headder = headder;
            this.text = text;
        }
    }

}