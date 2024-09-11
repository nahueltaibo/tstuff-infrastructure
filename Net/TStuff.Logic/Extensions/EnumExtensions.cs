using System.ComponentModel;
using System.Reflection;

namespace TStuff.Logic.Extensions
{
	public static class EnumExtensions
	{
		public static T ToEnum<T>(this int value) where T : Enum
		{
			return (T)Enum.ToObject(typeof(T), value);
		}

		public static int ToInt<T>(this T value) where T : Enum
		{
			return (int)(object)value;
		}

		public static string GetDescription<T>(this T value) where T : Enum
		{
			FieldInfo field = value.GetType().GetField(value.ToString());
			DescriptionAttribute attribute = field.GetCustomAttribute<DescriptionAttribute>();
			return attribute?.Description ?? value.ToString();
		}
	}
}
