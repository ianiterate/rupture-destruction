using System;

namespace UnityEngine;

public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
public enum CollisionDetectionMode { Discrete, Continuous, ContinuousDynamic, ContinuousSpeculative }
public enum ForceMode { Force, Impulse, VelocityChange, Acceleration }
public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
[Flags] public enum MeshColliderCookingOptions { None = 0, CookForFasterSimulation = 2, EnableMeshCleaning = 4, WeldColocatedVertices = 8, UseFastMidphase = 16 }
public enum MeshTopology { Triangles, Quads, Lines }
[Flags] public enum HideFlags { None = 0, HideAndDontSave = 61, DontSave = 52, HideInHierarchy = 1, NotEditable = 8 }
public enum FindObjectsInactive { Exclude, Include }
