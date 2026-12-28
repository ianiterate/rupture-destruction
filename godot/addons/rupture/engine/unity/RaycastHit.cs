namespace UnityEngine;

public struct RaycastHit { public Collider collider; public Vector3 point, normal; public float distance; public Rigidbody rigidbody => collider.attachedRigidbody; }
