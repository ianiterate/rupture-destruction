namespace UnityEngine;

public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; } public Vector3 GetPoint(float t) => origin + direction * t; }
