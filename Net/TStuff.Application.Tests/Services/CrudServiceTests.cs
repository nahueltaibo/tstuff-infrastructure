using Moq;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Tests.Model;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;

namespace TStuff.Application.Tests.Services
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