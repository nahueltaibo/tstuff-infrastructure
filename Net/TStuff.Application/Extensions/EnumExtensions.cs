using System.ComponentModel;
using System.Reflection;

namespace TStuff.Application.Extensions
{
    public static class EnumExtensions
    {
        public static T ToEnum<T>(this int value) where T : Enum
        {
            return (T)Enum.ToObject(typeof(T), value);
        }

        public static T ToEnum<T>(this string value) where T : Enum
        {
            return (T)Enum.Parse(typeof(T), value, true);
        }

        public static int ToInt<T>(this T value) where T : Enum
        {
            return (int)(object)value;
        }

        public static string ToDescription<T>(this T value) where T : Enum
        {
            FieldInfo field = value.GetType().GetField(value.ToString());
            DescriptionAttribute attribute = field.GetCustomAttribute<DescriptionAttribute>();
            return attribute?.Description ?? value.ToString();
        }

        public static T FromDescription<T>(this string description) where T : Enum
        {
            foreach (var field in typeof(T).GetFields())
            {
                if (Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) is DescriptionAttribute attribute)
                {
                    if (attribute.Description == description)
                        return (T)field.GetValue(null);
                }
                else if (field.Name == description)
                    return (T)field.GetValue(null);
            }
            throw new ArgumentException($"'{description}' is not a valid description for enum {typeof(T).Name}.");
        }
    }
}
