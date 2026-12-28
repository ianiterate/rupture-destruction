using System;

namespace Unity.Collections;

[AttributeUsage(AttributeTargets.Field)] public class ReadOnlyAttribute : Attribute { }
[AttributeUsage(AttributeTargets.Field)] public class WriteOnlyAttribute : Attribute { }
[AttributeUsage(AttributeTargets.Field)] public class NativeDisableParallelForRestrictionAttribute : Attribute { }
