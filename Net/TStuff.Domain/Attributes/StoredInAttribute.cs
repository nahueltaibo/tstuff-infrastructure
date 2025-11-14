namespace TStuff.Domain.Attributes
{
    /// <summary>
    /// Use this attribute on your model classes to speficy the name of the table / collection in which the entities of this type will be stored.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class StoredInAttribute : Attribute
    {
        public string Name { get; }

        public StoredInAttribute(string name)
        {
            Name = name;
        }
    }
}
