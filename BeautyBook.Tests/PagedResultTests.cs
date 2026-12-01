using BeautyBook.Services.Core.Models;
using NUnit.Framework;

namespace BeautyBook.Tests
{
    [TestFixture]
    public class PagedResultTests
    {
        [TestCase(0, 10, 1)]
        [TestCase(1, 10, 1)]
        [TestCase(10, 10, 1)]
        [TestCase(11, 10, 2)]
        [TestCase(25, 10, 3)]
        public void CalculateTotalPages_ReturnsExpectedValue(
            int totalItems,
            int pageSize,
            int expected)
        {
            var result = PagedResult<int>.CalculateTotalPages(totalItems, pageSize);

            Assert.That(result, Is.EqualTo(expected));
        }

        [TestCase(-3, 25, 10, 1)]
        [TestCase(0, 25, 10, 1)]
        [TestCase(2, 25, 10, 2)]
        [TestCase(3, 25, 10, 3)]
        [TestCase(99, 25, 10, 3)]
        [TestCase(5, 0, 10, 1)]
        public void ClampPage_KeepsPageInsideValidRange(
            int page,
            int totalItems,
            int pageSize,
            int expected)
        {
            var result = PagedResult<int>.ClampPage(page, totalItems, pageSize);

            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void Constructor_SetsProperties()
        {
            var items = new List<int> { 1, 2, 3 };

            var result = new PagedResult<int>(items, 2, 3, 7);

            Assert.That(result.Items, Is.EqualTo(items));
            Assert.That(result.Page, Is.EqualTo(2));
            Assert.That(result.PageSize, Is.EqualTo(3));
            Assert.That(result.TotalItems, Is.EqualTo(7));
            Assert.That(result.TotalPages, Is.EqualTo(3));
        }
    }
}