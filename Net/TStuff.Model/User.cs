#nullable disable warnings

using TStuff.Model.Data;

namespace TStuff.Model
{
	public class User : Document
	{
		public string Name { get; set; }

		public string Email { get; set; }
	}
}
