namespace TStuff.Domain.Attributes
{
    /// <summary>
    /// Mark properties of your model with this attribute to expose the property on quick search
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class QuickSearchableAttribute : Attribute
    {
    }
}
