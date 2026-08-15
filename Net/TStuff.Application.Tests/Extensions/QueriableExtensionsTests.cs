using TStuff.Application.Extensions;
using TStuff.Application.Tests.Model;
using TStuff.Domain.Exceptions;
using TStuff.Domain.Queries;

namespace TStuff.Application.Tests.Extensions
{
    [TestFixture]
    public class QueriableExtensionsTests
    {
        private static List<TestEntity> GetEntities()
        {
            return new List<TestEntity>
            {
                new TestEntity { Name = "Beta", Description = "second" },
                new TestEntity { Name = "Alpha", Description = "third" },
                new TestEntity { Name = "Beta", Description = "first" },
            };
        }

        [Test]
        public void ApplySorting_UnknownSortProperty_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var sorts = new[] { new Sort { Property = "DoesNotExist", Order = "asc" } };

            var ex = Assert.Throws<BadRequestException>(() => query.ApplySorting(sorts));

            Assert.That(ex.Message, Does.Contain("DoesNotExist"));
        }

        [Test]
        public void ApplySorting_InvalidSortOrder_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var sorts = new[] { new Sort { Property = "Name", Order = "sideways" } };

            var ex = Assert.Throws<BadRequestException>(() => query.ApplySorting(sorts));

            Assert.That(ex.Message, Does.Contain("sideways"));
        }

        [Test]
        public void ApplySorting_NullSortProperty_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var sorts = new[] { new Sort { Property = null, Order = "asc" } };

            Assert.Throws<BadRequestException>(() => query.ApplySorting(sorts));
        }

        [Test]
        public void ApplySorting_EmptySortProperty_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var sorts = new[] { new Sort { Property = string.Empty, Order = "asc" } };

            Assert.Throws<BadRequestException>(() => query.ApplySorting(sorts));
        }

        [Test]
        public void ApplySorting_MixedCaseOrders_SortsSuccessfully()
        {
            var query = GetEntities().AsQueryable();
            var sorts = new[]
            {
                new Sort { Property = "Name", Order = "ASC" },
                new Sort { Property = "Description", Order = "Desc" },
            };

            var result = query.ApplySorting(sorts).ToList();

            Assert.That(result, Has.Count.EqualTo(3));
            Assert.That(result[0].Name, Is.EqualTo("Alpha"));
            Assert.That(result[1].Description, Is.EqualTo("second"));
            Assert.That(result[2].Description, Is.EqualTo("first"));
        }

        [Test]
        public void ApplySorting_MultipleValidSorts_ReturnsSortedResults()
        {
            var query = GetEntities().AsQueryable();
            var sorts = new[]
            {
                new Sort { Property = "name", Order = "asc" },
                new Sort { Property = "description", Order = "desc" },
            };

            var result = query.ApplySorting(sorts).ToList();

            Assert.That(result, Has.Count.EqualTo(3));
            Assert.That(result[0].Name, Is.EqualTo("Alpha"));
            Assert.That(result[1].Description, Is.EqualTo("second"));
            Assert.That(result[2].Description, Is.EqualTo("first"));
        }

        [Test]
        public void ApplyFiltering_UnknownFilterProperty_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var filters = new[] { new Filter { Property = "DoesNotExist", Operation = "eq", Value = "Alpha" } };

            var ex = Assert.Throws<BadRequestException>(() => query.ApplyFiltering(filters));

            Assert.That(ex.Message, Does.Contain("DoesNotExist"));
        }

        [Test]
        public void ApplyFiltering_NullFilterProperty_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var filters = new[] { new Filter { Property = null, Operation = "eq", Value = "Alpha" } };

            Assert.Throws<BadRequestException>(() => query.ApplyFiltering(filters));
        }

        [Test]
        public void ApplyFiltering_EmptyFilterProperty_ThrowsBadRequestException()
        {
            var query = GetEntities().AsQueryable();
            var filters = new[] { new Filter { Property = string.Empty, Operation = "eq", Value = "Alpha" } };

            Assert.Throws<BadRequestException>(() => query.ApplyFiltering(filters));
        }

        [Test]
        public void ApplyFiltering_ValidEqualityFilter_ReturnsFilteredResults()
        {
            var query = GetEntities().AsQueryable();
            var filters = new[] { new Filter { Property = "Name", Operation = "eq", Value = "Alpha" } };

            var result = query.ApplyFiltering(filters).ToList();

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo("Alpha"));
        }

        [Test]
        public void ApplyFiltering_ValidContainsFilter_ReturnsFilteredResults()
        {
            var query = GetEntities().AsQueryable();
            var filters = new[] { new Filter { Property = "Name", Operation = "contains", Value = "ph" } };

            var result = query.ApplyFiltering(filters).ToList();

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo("Alpha"));
        }

        [Test]
        public void ApplyFiltering_MixedCaseFilterProperty_ReturnsFilteredResults()
        {
            var query = GetEntities().AsQueryable();
            var filters = new[] { new Filter { Property = "name", Operation = "eq", Value = "Alpha" } };

            var result = query.ApplyFiltering(filters).ToList();

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo("Alpha"));
        }
    }
}
