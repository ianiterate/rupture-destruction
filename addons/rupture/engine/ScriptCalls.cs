using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace UnityEngine;

/// <summary>What the engine calls of one kind of script, found by its name once. The shared code keeps these methods private, as is usual there.</summary>
sealed class ScriptCalls
{
    static readonly Dictionary<Type, ScriptCalls> all = new();
    internal readonly Action<MonoBehaviour> awake, enable, start, step, update, late, disable, destroy;
    internal readonly Action<MonoBehaviour, Collision> enter, stay, exit;
    internal readonly Action<MonoBehaviour, Collider> goesIn, isIn, comesOut;
    internal readonly int order;

    ScriptCalls(Type of)
    {
        awake = Call(of, "Awake");
        enable = Call(of, "OnEnable");
        start = Call(of, "Start");
        step = Call(of, "FixedUpdate");
        update = Call(of, "Update");
        late = Call(of, "LateUpdate");
        disable = Call(of, "OnDisable");
        destroy = Call(of, "OnDestroy");
        enter = CallWith<Collision>(of, "OnCollisionEnter");
        stay = CallWith<Collision>(of, "OnCollisionStay");
        exit = CallWith<Collision>(of, "OnCollisionExit");
        goesIn = CallWith<Collider>(of, "OnTriggerEnter");
        isIn = CallWith<Collider>(of, "OnTriggerStay");
        comesOut = CallWith<Collider>(of, "OnTriggerExit");
        order = of.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;
    }

    internal static ScriptCalls Of(Type script)
    {
        if (!all.TryGetValue(script, out var calls)) all[script] = calls = new ScriptCalls(script);
        return calls;
    }

#pragma warning disable S3011 // On purpose: Unity calls these whether they are public or not, and so must this.
    const BindingFlags AsUnityFindsThem = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
#pragma warning restore S3011

    static MethodInfo Find(Type script, string name)
    {
        for (var t = script; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            if (t.GetMethod(name, AsUnityFindsThem) is { } method) return method;
        return null;
    }

    static Action<MonoBehaviour> Call(Type script, string name)
    {
        var method = Find(script, name);
        if (method == null || method.ReturnType != typeof(void)) return null;
        var it = Expression.Parameter(typeof(MonoBehaviour));
        return Expression.Lambda<Action<MonoBehaviour>>(Expression.Call(Expression.Convert(it, method.DeclaringType), method), it).Compile();
    }

    static Action<MonoBehaviour, T> CallWith<T>(Type script, string name)
    {
        var method = Find(script, name);
        return method == null ? null : (it, touch) => method.Invoke(it, new object[] { touch });
    }
}
