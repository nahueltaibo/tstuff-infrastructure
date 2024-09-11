using System.ComponentModel;
using NUnit.Framework;
using TStuff.Logic.Extensions;

namespace TStuff.Logic.Tests.Extensions
{
    [TestFixture]
    public class EnumExtensionsTests
    {
        private enum TestEnum
        {
            [System.ComponentModel.Description("First Option")]
            FirstOption = 1,

            [System.ComponentModel.Description("Second Option")]
            SecondOption = 2,

            ThirdOption = 3
        }

        [Test]
        public void ToEnum_ShouldConvertIntToEnum()
        {
            int value = 2;
            TestEnum result = value.ToEnum<TestEnum>();
            Assert.That(result, Is.EqualTo(TestEnum.SecondOption));
        }

        [Test]
        public void ToInt_ShouldConvertEnumToInt()
        {
            TestEnum value = TestEnum.FirstOption;
            int result = value.ToInt();
            Assert.That(result, Is.EqualTo(1));
        }

        [Test]
        public void GetDescription_ShouldReturnDescriptionAttribute()
        {
            TestEnum value = TestEnum.SecondOption;
            string result = value.GetDescription();
            Assert.That(result, Is.EqualTo("Second Option"));
        }

        [Test]
        public void GetDescription_ShouldReturnEnumNameWhenNoDescriptionAttribute()
        {
            TestEnum value = TestEnum.ThirdOption;
            string result = value.GetDescription();
            Assert.That(result, Is.EqualTo("ThirdOption"));
        }
    }
}
