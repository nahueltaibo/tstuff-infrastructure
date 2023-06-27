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
	}

}
