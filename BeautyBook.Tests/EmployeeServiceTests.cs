using BeautyBook.Data.Models;
using BeautyBook.Data.Models.Models;
using BeautyBook.Data.Repositories.Contracts;
using BeautyBook.Services.Core.Services;
using Moq;
using NUnit.Framework;

namespace BeautyBook.Tests
{
    [TestFixture]
    public class EmployeeServiceTests
    {
        private Mock<IEmployeeRepository> employeeRepository = null!;
        private Mock<IServiceRepository> serviceRepository = null!;
        private Mock<ICategoryRepository> categoryRepository = null!;
        private EmployeeService service = null!;

        [SetUp]
        public void SetUp()
        {
            employeeRepository = new Mock<IEmployeeRepository>();
            serviceRepository = new Mock<IServiceRepository>();
            categoryRepository = new Mock<ICategoryRepository>();

            service = new EmployeeService(
                employeeRepository.Object,
                serviceRepository.Object,
                categoryRepository.Object);
        }

        private void SetupExistingCategory(int id)
        {
            categoryRepository
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(new Category { Id = id, Name = "Категория" });
        }

        private static Employee CreateEmployee(int id, int categoryId)
        {
            return new Employee
            {
                Id = id,
                FirstName = "Мария",
                LastName = "Иванова",
                Position = "Фризьор",
                CategoryId = categoryId
            };
        }

        [Test]
        public async Task GetAllAsync_ReturnsEmployeesFromRepository()
        {
            var employees = new List<Employee>
            {
                CreateEmployee(1, 1),
                CreateEmployee(2, 2)
            };

            employeeRepository
                .Setup(r => r.GetAllWithCategoryAsync())
                .ReturnsAsync(employees);

            var result = await service.GetAllAsync();

            Assert.That(result, Is.EqualTo(employees));
        }

        [Test]
        public async Task GetByIdAsync_ReturnsEmployeeFromRepository()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetByIdWithCategoryAsync(1))
                .ReturnsAsync(employee);

            var result = await service.GetByIdAsync(1);

            Assert.That(result, Is.SameAs(employee));
        }

        [Test]
        public async Task GetByServiceAsync_ExistingService_ReturnsEmployeesOfItsCategory()
        {
            var employees = new List<Employee>
            {
                CreateEmployee(1, 2),
                CreateEmployee(2, 2)
            };

            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(4))
                .ReturnsAsync(new Service { Id = 4, CategoryId = 2 });
            employeeRepository
                .Setup(r => r.GetByCategoryAsync(2))
                .ReturnsAsync(employees);

            var result = await service.GetByServiceAsync(4);

            Assert.That(result, Is.EqualTo(employees));
        }

        [Test]
        public async Task GetByServiceAsync_UnknownService_ReturnsEmpty()
        {
            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(9999))
                .ReturnsAsync((Service?)null);

            var result = await service.GetByServiceAsync(9999);

            Assert.That(result, Is.Empty);
            employeeRepository.Verify(
                r => r.GetByCategoryAsync(It.IsAny<int>()),
                Times.Never());
        }

        [Test]
        public async Task CreateAsync_ValidData_AddsTrimmedEmployee()
        {
            Employee? added = null;
            SetupExistingCategory(3);
            employeeRepository
                .Setup(r => r.AddAsync(It.IsAny<Employee>()))
                .Callback<Employee>(e => added = e)
                .Returns(Task.CompletedTask);

            var result = await service.CreateAsync(
                "  Ана  ",
                "  Петрова  ",
                "  Фризьор  ",
                "  Опитен специалист  ",
                3);

            Assert.That(result, Is.True);
            Assert.That(added, Is.Not.Null);
            Assert.That(added!.FirstName, Is.EqualTo("Ана"));
            Assert.That(added.LastName, Is.EqualTo("Петрова"));
            Assert.That(added.Position, Is.EqualTo("Фризьор"));
            Assert.That(added.Bio, Is.EqualTo("Опитен специалист"));
            Assert.That(added.CategoryId, Is.EqualTo(3));
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task CreateAsync_BlankBio_StoresNull()
        {
            Employee? added = null;
            SetupExistingCategory(3);
            employeeRepository
                .Setup(r => r.AddAsync(It.IsAny<Employee>()))
                .Callback<Employee>(e => added = e)
                .Returns(Task.CompletedTask);

            await service.CreateAsync("Ана", "Петрова", "Фризьор", "   ", 3);

            Assert.That(added!.Bio, Is.Null);
        }

        [Test]
        public async Task CreateAsync_MissingCategory_ReturnsFalseAndDoesNotAdd()
        {
            categoryRepository
                .Setup(r => r.GetByIdAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.CreateAsync("Ана", "Петрова", "Фризьор", null, 9999);

            Assert.That(result, Is.False);
            employeeRepository.Verify(r => r.AddAsync(It.IsAny<Employee>()), Times.Never());
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_ValidData_UpdatesEmployeeAndSaves()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(employee);
            SetupExistingCategory(1);

            var result = await service.EditAsync(
                1,
                "  Нина  ",
                "  Колева  ",
                "Колорист",
                "Ново описание",
                1);

            Assert.That(result, Is.True);
            Assert.That(employee.FirstName, Is.EqualTo("Нина"));
            Assert.That(employee.LastName, Is.EqualTo("Колева"));
            Assert.That(employee.Position, Is.EqualTo("Колорист"));
            Assert.That(employee.Bio, Is.EqualTo("Ново описание"));
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task EditAsync_MissingEmployee_ReturnsFalse()
        {
            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Employee?)null);
            SetupExistingCategory(1);

            var result = await service.EditAsync(9999, "Нина", "Колева", "Колорист", null, 1);

            Assert.That(result, Is.False);
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_MissingCategory_ReturnsFalse()
        {
            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(CreateEmployee(1, 1));
            categoryRepository
                .Setup(r => r.GetByIdAsync(9999))
                .ReturnsAsync((Category?)null);

            var result = await service.EditAsync(1, "Нина", "Колева", "Колорист", null, 9999);

            Assert.That(result, Is.False);
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_CategoryChangeWithoutAppointments_ReturnsTrue()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(employee);
            employeeRepository
                .Setup(r => r.HasAppointmentsAsync(1))
                .ReturnsAsync(false);
            SetupExistingCategory(2);

            var result = await service.EditAsync(1, "Мария", "Иванова", "Фризьор", null, 2);

            Assert.That(result, Is.True);
            Assert.That(employee.CategoryId, Is.EqualTo(2));
        }

        [Test]
        public async Task EditAsync_CategoryChangeWithAppointments_ReturnsFalseAndKeepsCategory()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(employee);
            employeeRepository
                .Setup(r => r.HasAppointmentsAsync(1))
                .ReturnsAsync(true);
            SetupExistingCategory(2);

            var result = await service.EditAsync(1, "Мария", "Иванова", "Фризьор", null, 2);

            Assert.That(result, Is.False);
            Assert.That(employee.CategoryId, Is.EqualTo(1));
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_SameCategory_DoesNotCheckAppointments()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(employee);
            SetupExistingCategory(1);

            var result = await service.EditAsync(1, "Нина", "Колева", "Колорист", null, 1);

            Assert.That(result, Is.True);
            employeeRepository.Verify(
                r => r.HasAppointmentsAsync(It.IsAny<int>()),
                Times.Never());
        }

        [Test]
        public async Task HasAppointmentsAsync_ReturnsRepositoryResult()
        {
            employeeRepository
                .Setup(r => r.HasAppointmentsAsync(5))
                .ReturnsAsync(true);

            var result = await service.HasAppointmentsAsync(5);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task DeleteAsync_EmployeeWithoutAppointments_DeletesAndSaves()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(employee);
            employeeRepository
                .Setup(r => r.HasAppointmentsAsync(1))
                .ReturnsAsync(false);

            var result = await service.DeleteAsync(1);

            Assert.That(result, Is.True);
            employeeRepository.Verify(r => r.Delete(employee), Times.Once());
            employeeRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task DeleteAsync_EmployeeWithAppointments_ReturnsFalseAndDoesNotDelete()
        {
            var employee = CreateEmployee(1, 1);

            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(1))
                .ReturnsAsync(employee);
            employeeRepository
                .Setup(r => r.HasAppointmentsAsync(1))
                .ReturnsAsync(true);

            var result = await service.DeleteAsync(1);

            Assert.That(result, Is.False);
            employeeRepository.Verify(r => r.Delete(It.IsAny<Employee>()), Times.Never());
        }

        [Test]
        public async Task DeleteAsync_MissingEmployee_ReturnsFalse()
        {
            employeeRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Employee?)null);

            var result = await service.DeleteAsync(9999);

            Assert.That(result, Is.False);
            employeeRepository.Verify(r => r.Delete(It.IsAny<Employee>()), Times.Never());
        }
    }
}