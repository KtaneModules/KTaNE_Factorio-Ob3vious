using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;

public class WidgetReflectionTools
{
    public static Type FetchType(string type)
    {
        return Type.GetType(type + ", Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
    }

    public static IEnumerable<Component> GetAllWidgets(Component module)
    {
        Transform transform = module.transform;
        Transform parentTransform;
        KMBomb bomb = transform.GetComponentInParent<KMBomb>();
        if (bomb != null)
            parentTransform = bomb.transform;
        else
        {
            parentTransform = transform;
            while (parentTransform.transform.parent != null && parentTransform.GetComponent("Bomb") == null)
                parentTransform = parentTransform.parent;
        }
        return parentTransform.GetComponentsInChildren(FetchType("Widget"));
    }

    public static FactorioModule.WidgetType GetWidgetType(Component widget)
    {
        try
        {
            if (widget.GetType() == FetchType("SerialNumber") || widget.GetType().ToString() == "SerialNumberWidget")
                return FactorioModule.WidgetType.SerialNumber;

            if (widget.GetType() == FetchType("BatteryWidget"))
                return FactorioModule.WidgetType.Battery;

            if (widget.GetType() == FetchType("IndicatorWidget"))
                return FactorioModule.WidgetType.Indicator;

            if (widget.GetType() == FetchType("PortWidget"))
                return FactorioModule.WidgetType.Port;

            if (widget.GetType() == typeof(KMWidget))
                return FactorioModule.WidgetType.Modded;

            UnityEngine.Debug.Log("could not deal with: " + widget.GetType());
            return FactorioModule.WidgetType.Modded;
        }
        catch { return FactorioModule.WidgetType.Modded; }
    }

    public static Dictionary<Transform, FactorioModule.WidgetType> GetPortsMapped(Component module)
    {
        Dictionary<Transform, FactorioModule.WidgetType> widgetMap = new Dictionary<Transform, FactorioModule.WidgetType>();
        foreach (Component widget in GetAllWidgets(module))
            widgetMap.Add(widget.transform, GetWidgetType(widget));

        return widgetMap;
    }
}