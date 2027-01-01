using System;
using UnityEngine;

/// <summary>What the benchmark program can stand up, by name: -template mill.</summary>
public sealed class BenchScenes : MonoBehaviour
{
    [SerializeField] GameObject[] all = Array.Empty<GameObject>();

    /// <summary>The prefabs, each under its own name.</summary>
    public GameObject[] All { set => all = value; }

    /// <summary>The one of that name.</summary>
    /// <param name="name">Its name.</param>
    public GameObject Of(string name) => Array.Find(all, one => one && one.name == name) ?? throw new ArgumentException($"no scene {name} in this program");
}
