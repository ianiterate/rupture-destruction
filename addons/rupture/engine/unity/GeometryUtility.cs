namespace UnityEngine;

public static class GeometryUtility
{
    public static void CalculateFrustumPlanes(Camera c, Plane[] into)
    {
        var sides = c.Sides;
        for (int i = 0; i < 6; i++) into[i] = new Plane { normal = -Vector3.From(sides[i].Normal), distance = sides[i].D };
    }
    public static bool TestPlanesAABB(Plane[] planes, Bounds b)
    {
        foreach (var p in planes)
            if (p.GetDistanceToPoint(b.center) + Mathf.Abs(p.normal.x) * b.extents.x + Mathf.Abs(p.normal.y) * b.extents.y + Mathf.Abs(p.normal.z) * b.extents.z < 0f) return false;
        return true;
    }
}
