using System;

namespace UnityEngine;

[AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class PropertyAttribute : Attribute { }
public class TooltipAttribute : PropertyAttribute { public readonly string tooltip; public TooltipAttribute(string s) => tooltip = s; }
public class HeaderAttribute : PropertyAttribute { public readonly string header; public HeaderAttribute(string s) => header = s; }
public class SpaceAttribute : PropertyAttribute { public SpaceAttribute() { } public SpaceAttribute(float f) { } }
public class RangeAttribute : PropertyAttribute { public readonly float min, max; public RangeAttribute(float a, float b) { min = a; max = b; } }
public class MinAttribute : PropertyAttribute { public readonly float min; public MinAttribute(float a) => min = a; }
public class TextAreaAttribute : PropertyAttribute { public TextAreaAttribute() { } public TextAreaAttribute(int a, int b) { } }
public class ColorUsageAttribute : PropertyAttribute { public ColorUsageAttribute(bool a, bool b = false) { } }
public class SerializeField : PropertyAttribute { }
public class HideInInspector : PropertyAttribute { }
public class AddComponentMenu : PropertyAttribute { public AddComponentMenu(string s) { } }
public class DefaultExecutionOrder : PropertyAttribute { public readonly int order; public DefaultExecutionOrder(int o) => order = o; }
public class HelpURLAttribute : PropertyAttribute { public HelpURLAttribute(string s) { } }
public class DisallowMultipleComponent : PropertyAttribute { }
public class ExecuteAlways : PropertyAttribute { }
public class PreferBinarySerialization : PropertyAttribute { }
public class RequireComponent : PropertyAttribute { public RequireComponent(Type t) { } }
public class CreateAssetMenuAttribute : PropertyAttribute { public string menuName, fileName; public int order; }
public enum RuntimeInitializeLoadType { SubsystemRegistration, BeforeSceneLoad, AfterSceneLoad }
public class RuntimeInitializeOnLoadMethodAttribute : PropertyAttribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t = default) { } }
