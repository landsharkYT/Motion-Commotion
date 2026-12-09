using System;
using System.Reflection;

namespace MotionCommotion.Tests
{
    // Tests edit authoring fields without adding mutation APIs to production assets.
    internal static class ConfigurationAuthoring
    {
        internal static void Set(object owner, string fieldName, object value)
        {
            var field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new ArgumentException("Unknown authoring field: " + fieldName);
            field.SetValue(owner, value);
        }
    }
}
