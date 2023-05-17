using System;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace Extensions
{
    public static class Extensions
    {
        public static string ToDescription(this Enum value)
        {
            if (value != null)
            {
                FieldInfo field = value.GetType().GetField(value.ToString());
                DescriptionAttribute attribute = Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) as DescriptionAttribute;
                return attribute == null ? value.ToString() : attribute.Description;
            }
            return string.Empty;
        }
    }
}

