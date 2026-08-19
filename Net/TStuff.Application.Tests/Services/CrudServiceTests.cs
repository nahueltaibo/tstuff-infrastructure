using Moq;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Tests.Model;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Queries;

namespace TStuff.Application.Tests.Services
{
    public class CrudServiceTests
    {
        private static Mock<IRepository<TestDocument>> repositoryMock = new();
        private IService<TestDocument> service;

        private static List<TestDocument> Documents() => new()
        {
            new TestDocument { Id = "1", Name = "Alpha", Value = 30 },
            new TestDocument { Id = "2", Name = "Bravo", Value = 10 },
            new TestDocument { Id = "3", Name = "Charlie", Value = 50 },
            new TestDocument { Id = "4", Name = "Delta", Value = 20 },
            new TestDocument { Id = "5", Name = "Echo", Value = 40 }
        };

        [SetUp]
        public void Setup()
        {
            repositoryMock = new Mock<IRepository<TestDocument>>();
            service = new Service<TestDocument>(repositoryMock.Object);
        }

        // The paged read moved from a synchronous Count()/ToList() to awaited repository members. These
        // cases pin the query semantics that must not have changed: ordering, page contents, and all
        // four metadata values. The loose mock also exercises the null-sentinel fallback, since Moq
        // intercepts the new default interface members and returns null for them.

        [Test]
        public async Task GetAllAsync_Paged_ReturnsRequestedPageAndMetadata()
        {
            repositoryMock.Setup(r => r.GetAll()).Returns(Documents().AsQueryable());

            var response = await service.GetAllAsync(new QueryParameters { Page = 2, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(d => d.Id), Is.EqualTo(new[] { "3", "4" }));
                Assert.That(response.Metadata.Page, Is.EqualTo(2));
                Assert.That(response.Metadata.PageSize, Is.EqualTo(2));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(3));
            });
        }

        [Test]
        public async Task GetAllAsync_Paged_SortsBeforePaging()
        {
            repositoryMock.Setup(r => r.GetAll()).Returns(Documents().AsQueryable());

            var response = await service.GetAllAsync(new QueryParameters
            {
                Sort = "[{\"property\":\"Value\",\"order\":\"asc\"}]",
                Page = 1,
                PageSize = 3
            });

            Assert.That(response.Data.Select(d => d.Value), Is.EqualTo(new[] { 10, 20, 30 }));
        }

        [Test]
        public async Task GetAllAsync_Paged_CountsTheFilteredSetBeforePaging()
        {
            repositoryMock.Setup(r => r.GetAll()).Returns(Documents().AsQueryable());

            var response = await service.GetAllAsync(new QueryParameters
            {
                Filter = "[{\"property\":\"Name\",\"value\":\"Alpha\",\"operation\":\"contains\"}]",
                Page = 1,
                PageSize = 2
            });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(d => d.Id), Is.EqualTo(new[] { "1" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(1), "the count must reflect the filter, not the whole set");
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GetAllAsync_Paged_WithNoParameters_UsesTheDefaultPageAndSize()
        {
            repositoryMock.Setup(r => r.GetAll()).Returns(Documents().AsQueryable());

            // Explicit null rather than an empty argument list, which would bind to the non-paged overload.
            var response = await service.GetAllAsync((QueryParameters?)null);

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Count(), Is.EqualTo(5));
                Assert.That(response.Metadata.Page, Is.EqualTo(QueryParameters.DefaultPage));
                Assert.That(response.Metadata.PageSize, Is.EqualTo(QueryParameters.DefaultPageSize));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(1));
            });
        }
    }
}