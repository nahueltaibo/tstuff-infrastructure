using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TStuff.WebApi.Controllers;
using TStuff.WebApi.Tests.Model;

namespace TStuff.WebApi.Tests.Controllers
{
    [TestFixture]
    public class EnumControllerTests
    {
        private TestEnumController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _controller = new TestEnumController();
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
        }

        [Test]
        public void GetAll_ReturnsAllEnumValues()
        {
            // Act
            var result = _controller.GetAll();

            // Assert
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var okResult = result.Result as OkObjectResult;
            var items = okResult!.Value as IEnumerable<EnumItem>;
            
            Assert.That(items, Is.Not.Null);
            Assert.That(items!.Count(), Is.EqualTo(3));
            
            var enumValues = items.ToList();
            Assert.Multiple(() =>
            {
                Assert.That(enumValues[0].Value, Is.EqualTo("Value1"));
                Assert.That(enumValues[0].Id, Is.EqualTo(0));
                
                Assert.That(enumValues[1].Value, Is.EqualTo("Value2"));
                Assert.That(enumValues[1].Id, Is.EqualTo(1));
                
                Assert.That(enumValues[2].Value, Is.EqualTo("Value3"));
                Assert.That(enumValues[2].Id, Is.EqualTo(2));
            });

            // Verify X-Total-Count header
            var totalCountHeader = _controller.Response.Headers["X-Total-Count"].ToString();
            Assert.That(totalCountHeader, Is.EqualTo("3"));
        }

        private class TestEnumController : EnumController<TestEnum>
        {
        }
    }
} 