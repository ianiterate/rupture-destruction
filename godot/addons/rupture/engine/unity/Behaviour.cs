namespace UnityEngine;

public class Behaviour : Component
{
    bool on = true;
    public virtual bool enabled { get => on; set { if (on == value) return; on = value; OnShown(); } }
    public bool isActiveAndEnabled => !isGone && on && gameObject.activeInHierarchy;
}
