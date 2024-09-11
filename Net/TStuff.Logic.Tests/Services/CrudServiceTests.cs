using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Tests.Model;

namespace TStuff.Logic.Tests
{
    public class CrudServiceTests
    {
        private static Mock<IRepository<TestDocument>> repositoryMock = new();
        private IService<TestDocument> service;

        [SetUp]
        public void Setup()
        {
            repositoryMock = new Mock<IRepository<TestDocument>>();
            service = new Service<TestDocument>(repositoryMock.Object);
        }
    }
}