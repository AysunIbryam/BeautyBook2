using BeautyBook.Data.Models;
using BeautyBook.Data.Repositories.Contracts;
using BeautyBook.Services.Core.Services;
using Moq;
using NUnit.Framework;

namespace BeautyBook.Tests
{
    [TestFixture]
    public class CategoryServiceTests
    {
        private Mock<ICategoryRepository> categoryRepository = null!;
        private CategoryService service = null!;

        [SetUp]
        public void SetUp()
        {
            categoryRepository = new Mock<ICategoryRepository>();
            service = new CategoryService(categoryRepository.Object);
        }

        [Test]
        public async Task GetAllAsync_ReturnsCategoriesFromRepository()
        {
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Първа" },
                new Category { Id = 2, Name = "Втора" }
            };

            categoryRepository
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(categories);

            var result = await service.GetAllAsync();

            Assert.That(result, Is.EqualTo(categories));
        }

        [Test]
        public async Task GetByIdAsync_ExistingCategory_ReturnsCategoryWithServices()
        {
            var category = new Category { Id = 5, Name = "Масаж" };

            categoryRepository
                .Setup(r => r.GetByIdWithServicesAsync(5))
                .ReturnsAsync(category);

            var result = await service.GetByIdAsync(5);

            Assert.That(result, Is.SameAs(category));
        }

        [Test]
        public async Task GetByIdAsync_MissingCategory_ReturnsNull()
        {
            categoryRepository
                .Setup(r => r.GetByIdWithServicesAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.GetByIdAsync(9999);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task NameExistsAsync_TrimsNameAndPassesExcludedId()
        {
            categoryRepository
                .Setup(r => r.NameExistsAsync("Масаж", It.Is<int?>(x => x == 3)))
                .ReturnsAsync(true);

            var result = await service.NameExistsAsync("  Масаж  ", 3);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task CreateAsync_ValidName_AddsTrimmedCategoryAndSaves()
        {
            Category? added = null;

            categoryRepository
                .Setup(r => r.NameExistsAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync(false);
            categoryRepository
                .Setup(r => r.AddAsync(It.IsAny<Category>()))
                .Callback<Category>(c => added = c)
                .Returns(Task.CompletedTask);

            var result = await service.CreateAsync("  Масаж  ");

            Assert.That(result, Is.True);
            Assert.That(added, Is.Not.Null);
            Assert.That(added!.Name, Is.EqualTo("Масаж"));
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task CreateAsync_DuplicateName_ReturnsFalseAndDoesNotSave()
        {
            categoryRepository
                .Setup(r => r.NameExistsAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync(true);

            var result = await service.CreateAsync("Масаж");

            Assert.That(result, Is.False);
            categoryRepository.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Never());
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_UniqueName_UpdatesNameAndSaves()
        {
            var category = new Category { Id = 1, Name = "Стара" };

            categoryRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(category);
            categoryRepository
                .Setup(r => r.NameExistsAsync("Нова", It.Is<int?>(x => x == 1)))
                .ReturnsAsync(false);

            var result = await service.EditAsync(1, "  Нова  ");

            Assert.That(result, Is.True);
            Assert.That(category.Name, Is.EqualTo("Нова"));
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task EditAsync_NameUsedByAnotherCategory_ReturnsFalseAndKeepsName()
        {
            var category = new Category { Id = 2, Name = "Втора" };

            categoryRepository
                .Setup(r => r.GetTrackedByIdAsync(2))
                .ReturnsAsync(category);
            categoryRepository
                .Setup(r => r.NameExistsAsync("Първа", It.Is<int?>(x => x == 2)))
                .ReturnsAsync(true);

            var result = await service.EditAsync(2, "Първа");

            Assert.That(result, Is.False);
            Assert.That(category.Name, Is.EqualTo("Втора"));
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_MissingCategory_ReturnsFalse()
        {
            categoryRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.EditAsync(9999, "Нова");

            Assert.That(result, Is.False);
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task HasDependenciesAsync_ReturnsRepositoryResult()
        {
            categoryRepository
                .Setup(r => r.HasDependenciesAsync(4))
                .ReturnsAsync(true);

            var result = await service.HasDependenciesAsync(4);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task DeleteAsync_CategoryWithoutDependencies_DeletesAndSaves()
        {
            var category = new Category { Id = 1, Name = "Масаж" };

            categoryRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(category);
            categoryRepository
                .Setup(r => r.HasDependenciesAsync(1))
                .ReturnsAsync(false);

            var result = await service.DeleteAsync(1);

            Assert.That(result, Is.True);
            categoryRepository.Verify(r => r.Delete(category), Times.Once());
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task DeleteAsync_CategoryWithDependencies_ReturnsFalseAndDoesNotDelete()
        {
            var category = new Category { Id = 1, Name = "Масаж" };

            categoryRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(category);
            categoryRepository
                .Setup(r => r.HasDependenciesAsync(1))
                .ReturnsAsync(true);

            var result = await service.DeleteAsync(1);

            Assert.That(result, Is.False);
            categoryRepository.Verify(r => r.Delete(It.IsAny<Category>()), Times.Never());
            categoryRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task DeleteAsync_MissingCategory_ReturnsFalse()
        {
            categoryRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.DeleteAsync(9999);

            Assert.That(result, Is.False);
            categoryRepository.Verify(r => r.Delete(It.IsAny<Category>()), Times.Never());
        }
    }
}