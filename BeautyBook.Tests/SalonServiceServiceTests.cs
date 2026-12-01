using BeautyBook.Data.Models;
using BeautyBook.Data.Repositories.Contracts;
using BeautyBook.Services.Core.Services;
using Moq;
using NUnit.Framework;

namespace BeautyBook.Tests
{
    [TestFixture]
    public class SalonServiceServiceTests
    {
        private Mock<IServiceRepository> serviceRepository = null!;
        private Mock<ICategoryRepository> categoryRepository = null!;
        private SalonServiceService service = null!;

        [SetUp]
        public void SetUp()
        {
            serviceRepository = new Mock<IServiceRepository>();
            categoryRepository = new Mock<ICategoryRepository>();

            service = new SalonServiceService(
                serviceRepository.Object,
                categoryRepository.Object);
        }

        private void SetupExistingCategory(int id)
        {
            categoryRepository
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(new Category { Id = id, Name = "Категория" });
        }

        [Test]
        public async Task GetAllAsync_ReturnsServicesFromRepository()
        {
            var services = new List<Service>
            {
                new Service { Id = 1, Name = "Сешоар" },
                new Service { Id = 2, Name = "Боядисване" }
            };

            serviceRepository
                .Setup(r => r.GetAllWithCategoryAsync())
                .ReturnsAsync(services);

            var result = await service.GetAllAsync();

            Assert.That(result, Is.EqualTo(services));
        }

        [Test]
        public async Task GetByIdAsync_ReturnsServiceFromRepository()
        {
            var salonService = new Service { Id = 3, Name = "Гел лак" };

            serviceRepository
                .Setup(r => r.GetByIdWithCategoryAsync(3))
                .ReturnsAsync(salonService);

            var result = await service.GetByIdAsync(3);

            Assert.That(result, Is.SameAs(salonService));
        }

        [Test]
        public async Task CreateAsync_ValidData_AddsServiceWithTrimmedValues()
        {
            Service? added = null;
            SetupExistingCategory(5);
            serviceRepository
                .Setup(r => r.AddAsync(It.IsAny<Service>()))
                .Callback<Service>(s => added = s)
                .Returns(Task.CompletedTask);

            var result = await service.CreateAsync(
                "  Маска за лице  ",
                "  Хидратираща  ",
                45m,
                30,
                5);

            Assert.That(result, Is.True);
            Assert.That(added, Is.Not.Null);
            Assert.That(added!.Name, Is.EqualTo("Маска за лице"));
            Assert.That(added.Description, Is.EqualTo("Хидратираща"));
            Assert.That(added.Price, Is.EqualTo(45m));
            Assert.That(added.DurationMinutes, Is.EqualTo(30));
            Assert.That(added.CategoryId, Is.EqualTo(5));
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task CreateAsync_BlankDescription_StoresNull()
        {
            Service? added = null;
            SetupExistingCategory(5);
            serviceRepository
                .Setup(r => r.AddAsync(It.IsAny<Service>()))
                .Callback<Service>(s => added = s)
                .Returns(Task.CompletedTask);

            await service.CreateAsync("Услуга", "   ", 20m, 30, 5);

            Assert.That(added!.Description, Is.Null);
        }

        [Test]
        public async Task CreateAsync_MissingCategory_ReturnsFalseAndDoesNotAdd()
        {
            categoryRepository
                .Setup(r => r.GetByIdAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.CreateAsync("Услуга", null, 20m, 30, 9999);

            Assert.That(result, Is.False);
            serviceRepository.Verify(r => r.AddAsync(It.IsAny<Service>()), Times.Never());
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_ValidData_UpdatesServiceAndSaves()
        {
            var existing = new Service
            {
                Id = 1,
                Name = "Старо име",
                Description = "Старо описание",
                Price = 10m,
                DurationMinutes = 30,
                CategoryId = 1
            };

            serviceRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(existing);
            SetupExistingCategory(2);

            var result = await service.EditAsync(
                1,
                "  Ново име  ",
                "Ново описание",
                55m,
                90,
                2);

            Assert.That(result, Is.True);
            Assert.That(existing.Name, Is.EqualTo("Ново име"));
            Assert.That(existing.Description, Is.EqualTo("Ново описание"));
            Assert.That(existing.Price, Is.EqualTo(55m));
            Assert.That(existing.DurationMinutes, Is.EqualTo(90));
            Assert.That(existing.CategoryId, Is.EqualTo(2));
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task EditAsync_MissingService_ReturnsFalse()
        {
            serviceRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Service?)null);
            SetupExistingCategory(1);

            var result = await service.EditAsync(9999, "Име", null, 10m, 30, 1);

            Assert.That(result, Is.False);
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_MissingCategory_ReturnsFalseAndKeepsData()
        {
            var existing = new Service { Id = 1, Name = "Старо име", CategoryId = 1 };

            serviceRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(existing);
            categoryRepository
                .Setup(r => r.GetByIdAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.EditAsync(1, "Ново име", null, 10m, 30, 9999);

            Assert.That(result, Is.False);
            Assert.That(existing.Name, Is.EqualTo("Старо име"));
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task HasAppointmentsAsync_ReturnsRepositoryResult()
        {
            serviceRepository
                .Setup(r => r.HasAppointmentsAsync(7))
                .ReturnsAsync(true);

            var result = await service.HasAppointmentsAsync(7);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task DeleteAsync_ServiceWithoutAppointments_DeletesAndSaves()
        {
            var existing = new Service { Id = 1, Name = "Услуга" };

            serviceRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(existing);
            serviceRepository
                .Setup(r => r.HasAppointmentsAsync(1))
                .ReturnsAsync(false);

            var result = await service.DeleteAsync(1);

            Assert.That(result, Is.True);
            serviceRepository.Verify(r => r.Delete(existing), Times.Once());
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task DeleteAsync_ServiceWithAppointments_ReturnsFalseAndDoesNotDelete()
        {
            var existing = new Service { Id = 1, Name = "Услуга" };

            serviceRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(existing);
            serviceRepository
                .Setup(r => r.HasAppointmentsAsync(1))
                .ReturnsAsync(true);

            var result = await service.DeleteAsync(1);

            Assert.That(result, Is.False);
            serviceRepository.Verify(r => r.Delete(It.IsAny<Service>()), Times.Never());
            serviceRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task DeleteAsync_MissingService_ReturnsFalse()
        {
            serviceRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Service?)null);

            var result = await service.DeleteAsync(9999);

            Assert.That(result, Is.False);
            serviceRepository.Verify(r => r.Delete(It.IsAny<Service>()), Times.Never());
        }

        [Test]
        public async Task SearchAsync_FirstPage_ReturnsPagedResultWithCorrectOffset()
        {
            var page = new List<Service>
            {
                new Service { Id = 1, Name = "Първа" },
                new Service { Id = 2, Name = "Втора" },
                new Service { Id = 3, Name = "Трета" }
            };

            serviceRepository
                .Setup(r => r.CountFilteredAsync(null, null))
                .ReturnsAsync(7);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync(null, null, 0, 3))
                .ReturnsAsync(page);

            var result = await service.SearchAsync(null, null, 1, 3);

            Assert.That(result.Items, Is.EqualTo(page));
            Assert.That(result.TotalItems, Is.EqualTo(7));
            Assert.That(result.TotalPages, Is.EqualTo(3));
            Assert.That(result.Page, Is.EqualTo(1));
            Assert.That(result.PageSize, Is.EqualTo(3));
        }

        [Test]
        public async Task SearchAsync_SecondPage_SkipsPreviousItems()
        {
            serviceRepository
                .Setup(r => r.CountFilteredAsync(null, null))
                .ReturnsAsync(7);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync(null, null, 3, 3))
                .ReturnsAsync(new List<Service>());

            var result = await service.SearchAsync(null, null, 2, 3);

            Assert.That(result.Page, Is.EqualTo(2));
            serviceRepository.Verify(
                r => r.GetFilteredPageAsync(null, null, 3, 3),
                Times.Once());
        }

        [Test]
        public async Task SearchAsync_PageBeyondLastPage_IsClampedToLastPage()
        {
            serviceRepository
                .Setup(r => r.CountFilteredAsync(null, null))
                .ReturnsAsync(7);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync(null, null, 6, 3))
                .ReturnsAsync(new List<Service> { new Service { Id = 7 } });

            var result = await service.SearchAsync(null, null, 99, 3);

            Assert.That(result.Page, Is.EqualTo(3));
            Assert.That(result.Items, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task SearchAsync_PageBelowOne_IsClampedToFirstPage()
        {
            serviceRepository
                .Setup(r => r.CountFilteredAsync(null, null))
                .ReturnsAsync(7);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync(null, null, 0, 3))
                .ReturnsAsync(new List<Service>());

            var result = await service.SearchAsync(null, null, -5, 3);

            Assert.That(result.Page, Is.EqualTo(1));
        }

        [Test]
        public async Task SearchAsync_TrimsSearchTextAndPassesCategory()
        {
            serviceRepository
                .Setup(r => r.CountFilteredAsync("гел", 2))
                .ReturnsAsync(1);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync("гел", 2, 0, 6))
                .ReturnsAsync(new List<Service> { new Service { Id = 1, Name = "Гел лак" } });

            var result = await service.SearchAsync("  гел  ", 2, 1, 6);

            Assert.That(result.Items, Has.Count.EqualTo(1));
            serviceRepository.Verify(r => r.CountFilteredAsync("гел", 2), Times.Once());
        }

        [Test]
        public async Task SearchAsync_WhitespaceSearch_IsTreatedAsNoSearch()
        {
            serviceRepository
                .Setup(r => r.CountFilteredAsync(null, null))
                .ReturnsAsync(0);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync(null, null, 0, 6))
                .ReturnsAsync(new List<Service>());

            var result = await service.SearchAsync("   ", null, 1, 6);

            Assert.That(result.TotalItems, Is.EqualTo(0));
            serviceRepository.Verify(r => r.CountFilteredAsync(null, null), Times.Once());
        }

        [Test]
        public async Task SearchAsync_NoResults_ReturnsOnePageWithNoItems()
        {
            serviceRepository
                .Setup(r => r.CountFilteredAsync("няма", null))
                .ReturnsAsync(0);
            serviceRepository
                .Setup(r => r.GetFilteredPageAsync("няма", null, 0, 6))
                .ReturnsAsync(new List<Service>());

            var result = await service.SearchAsync("няма", null, 1, 6);

            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalPages, Is.EqualTo(1));
            Assert.That(result.Page, Is.EqualTo(1));
        }
    }
}