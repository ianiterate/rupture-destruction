using System;

namespace UnityEngine;

public static class Debug
{
    public static bool isDebugBuild => true;
    public static void Log(object o, Object at = null) => Godot.GD.Print(o);
    public static void LogWarning(object o, Object at = null) => Godot.GD.PushWarning(o?.ToString());
    public static void LogError(object o, Object at = null) => Godot.GD.PushError(o?.ToString());
    public static void LogException(Exception e, Object at = null) => Godot.GD.PrintErr(e.ToString());
}
