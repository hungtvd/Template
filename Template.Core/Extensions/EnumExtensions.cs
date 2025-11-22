using System.ComponentModel;
using System.Reflection;

namespace Template.Core.Extensions;

public static class EnumExtensions
{
    public static string GetDescription(this Enum value)
    {
        var fi = value.GetType().GetField(value.ToString());
        if (fi != null)
        {
            var attr = fi.GetCustomAttribute<DescriptionAttribute>();
            if (attr != null) return attr.Description;
        }
        return value.ToString();
    }
}
