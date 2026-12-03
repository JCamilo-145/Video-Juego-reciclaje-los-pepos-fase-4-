using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// TEMPORARY debug helper. On Start it prints in the Console how many WasteItem objects
/// the scene has, grouped by WasteType. Delete this script once the count is checked.
/// </summary>
public class WasteCounter : MonoBehaviour
{
    private void Start()
    {
        WasteItem[] items = FindObjectsByType<WasteItem>();
        Dictionary<string, int> perType = new Dictionary<string, int>();

        foreach (WasteItem item in items)
        {
            string typeName = ReadWasteType(item);
            perType[typeName] = perType.TryGetValue(typeName, out int n) ? n + 1 : 1;
        }

        string report = "WasteCounter: " + items.Length + " WasteItem in total.";
        foreach (KeyValuePair<string, int> pair in perType)
        {
            report += "  " + pair.Key + " = " + pair.Value + ";";
        }

        Debug.Log(report, this);
    }

    // Finds the field or property of type WasteType inside WasteItem, whatever its name is.
    private static string ReadWasteType(WasteItem item)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        foreach (FieldInfo field in typeof(WasteItem).GetFields(flags))
        {
            if (field.FieldType.Name == "WasteType") return field.GetValue(item).ToString();
        }

        foreach (PropertyInfo property in typeof(WasteItem).GetProperties(flags))
        {
            if (property.PropertyType.Name == "WasteType" && property.CanRead)
            {
                return property.GetValue(item).ToString();
            }
        }

        return "unknown";
    }
}
