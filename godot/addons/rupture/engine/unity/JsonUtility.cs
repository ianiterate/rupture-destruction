using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace UnityEngine;

/// <summary>What something holds, as a text: enough to see whether it changed, not to read it back.</summary>
static class JsonUtility
{
    internal static string ToJson(object of)
    {
        var text = new StringBuilder();
        Write(text, of);
        return text.ToString();
    }

    static void Write(StringBuilder text, object of)
    {
        switch (of)
        {
            case null: text.Append("null"); break;
            case string or Enum or bool: text.Append(of); break;
            case IFormattable number: text.Append(number.ToString(null, CultureInfo.InvariantCulture)); break;
            case IEnumerable list:
                text.Append('[');
                foreach (var one in list) { Write(text, one); text.Append(','); }
                text.Append(']');
                break;
            default:
                text.Append('{');
                foreach (var field in of.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)) { text.Append(field.Name).Append(':'); Write(text, field.GetValue(of)); text.Append(','); }
                text.Append('}');
                break;
        }
    }
}
