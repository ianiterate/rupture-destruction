namespace UnityEngine;

public struct Rect
{
    public float xMin, yMin, xMax, yMax;
    public Rect(Vector2 at, Vector2 size) { xMin = at.x; yMin = at.y; xMax = at.x + size.x; yMax = at.y + size.y; }
    public Rect(float x, float y, float width, float height) { xMin = x; yMin = y; xMax = x + width; yMax = y + height; }
    public static Rect MinMaxRect(float a, float b, float c, float d) => new() { xMin = a, yMin = b, xMax = c, yMax = d };
    public float x => xMin;
    public float y => yMin;
    public Vector2 position => min;
    public Vector2 size => new(width, height);
    public float width => xMax - xMin;
    public float height => yMax - yMin;
    public Vector2 center => new((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
    public Vector2 min => new(xMin, yMin);
    public Vector2 max => new(xMax, yMax);
    public bool Overlaps(Rect o) => o.xMax > xMin && o.xMin < xMax && o.yMax > yMin && o.yMin < yMax;
    public bool Contains(Vector2 p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax;
}
