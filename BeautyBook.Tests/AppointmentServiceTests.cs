using BeautyBook.Data.Models;
using BeautyBook.Data.Models.Models;
using BeautyBook.Data.Repositories.Contracts;
using BeautyBook.Services.Core.Services;
using BeautyBook.Tests.Helpers;
using Moq;
using NUnit.Framework;

namespace BeautyBook.Tests
{
    [TestFixture]
    public class AppointmentServiceTests
    {
        private const string UserId = "user-1";
        private const int ServiceId = 1;
        private const int EmployeeId = 2;
        private const int CategoryId = 3;

        private Mock<IAppointmentRepository> appointmentRepository = null!;
        private Mock<IServiceRepository> serviceRepository = null!;
        private Mock<IEmployeeRepository> employeeRepository = null!;
        private AppointmentService service = null!;

        private Service salonService = null!;
        private Employee employee = null!;
        private Appointment? addedAppointment;

        [SetUp]
        public void SetUp()
        {
            appointmentRepository = new Mock<IAppointmentRepository>();
            serviceRepository = new Mock<IServiceRepository>();
            employeeRepository = new Mock<IEmployeeRepository>();

            salonService = new Service
            {
                Id = ServiceId,
                Name = "Подстригване",
                DurationMinutes = 60,
                CategoryId = CategoryId
            };

            employee = new Employee
            {
                Id = EmployeeId,
                FirstName = "Мария",
                LastName = "Иванова",
                Position = "Фризьор",
                CategoryId = CategoryId
            };

            addedAppointment = null;

            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(ServiceId))
                .ReturnsAsync(salonService);
            employeeRepository
                .Setup(r => r.GetByIdReadOnlyAsync(EmployeeId))
                .ReturnsAsync(employee);
            appointmentRepository
                .Setup(r => r.HasConflictAsync(
                    It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<int>(),
                    It.IsAny<int?>()))
                .ReturnsAsync(false);
            appointmentRepository
                .Setup(r => r.AddAsync(It.IsAny<Appointment>()))
                .Callback<Appointment>(a => addedAppointment = a)
                .Returns(Task.CompletedTask);
            appointmentRepository
                .Setup(r => r.SaveChangesAsync())
                .ReturnsAsync(1);

            service = new AppointmentService(
                appointmentRepository.Object,
                serviceRepository.Object,
                employeeRepository.Object);
        }

        private Task<bool> BookAsync(DateTime date, string time)
        {
            return service.CreateAsync(ServiceId, EmployeeId, date, time, "Бележка", UserId);
        }

        private void SetupConflict(bool hasConflict)
        {
            appointmentRepository
                .Setup(r => r.HasConflictAsync(
                    It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<int>(),
                    It.IsAny<int?>()))
                .ReturnsAsync(hasConflict);
        }

        private static Appointment CreateAppointment(int id, DateTime date)
        {
            return new Appointment
            {
                Id = id,
                UserId = UserId,
                ServiceId = ServiceId,
                EmployeeId = EmployeeId,
                Status = "Confirmed",
                StartTime = date.AddHours(10),
                EndTime = date.AddHours(11)
            };
        }

        // ---------- CreateAsync ----------

        [Test]
        public async Task CreateAsync_ValidData_CreatesPendingAppointment()
        {
            var date = TestDates.NextWorkday();

            var result = await BookAsync(date, "10:00");

            Assert.That(result, Is.True);
            Assert.That(addedAppointment, Is.Not.Null);
            Assert.That(addedAppointment!.Status, Is.EqualTo("Pending"));
            Assert.That(addedAppointment.StartTime, Is.EqualTo(date.AddHours(10)));
            Assert.That(addedAppointment.EndTime, Is.EqualTo(date.AddHours(11)));
            Assert.That(addedAppointment.EmployeeId, Is.EqualTo(EmployeeId));
            Assert.That(addedAppointment.ServiceId, Is.EqualTo(ServiceId));
            Assert.That(addedAppointment.UserId, Is.EqualTo(UserId));
            Assert.That(addedAppointment.Notes, Is.EqualTo("Бележка"));
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task CreateAsync_ChecksConflictForTheSelectedEmployeeAndTimeRange()
        {
            var date = TestDates.NextWorkday();

            await BookAsync(date, "10:00");

            appointmentRepository.Verify(
                r => r.HasConflictAsync(
                    date.AddHours(10),
                    date.AddHours(11),
                    EmployeeId,
                    It.IsAny<int?>()),
                Times.Once());
        }

        [TestCase("")]
        [TestCase("abc")]
        [TestCase("25:00")]
        [TestCase("10-00")]
        public async Task CreateAsync_InvalidTimeFormat_ReturnsFalse(string time)
        {
            var result = await BookAsync(TestDates.NextWorkday(), time);

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
        }

        [Test]
        public async Task CreateAsync_Sunday_ReturnsFalse()
        {
            var result = await BookAsync(TestDates.NextSunday(), "10:00");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
        }

        [Test]
        public async Task CreateAsync_DateInThePast_ReturnsFalse()
        {
            var result = await BookAsync(DateTime.Today.AddDays(-1), "10:00");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
        }

        [TestCase("08:45")]
        [TestCase("17:15")]
        [TestCase("18:00")]
        public async Task CreateAsync_OutsideWorkingHours_ReturnsFalse(string time)
        {
            var result = await BookAsync(TestDates.NextWorkday(), time);

            Assert.That(result, Is.False);
        }

        [TestCase("09:00")]
        [TestCase("17:00")]
        public async Task CreateAsync_AtWorkingHoursBoundaries_ReturnsTrue(string time)
        {
            var result = await BookAsync(TestDates.NextWorkday(), time);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task CreateAsync_TimeNotOnQuarterHour_ReturnsFalse()
        {
            var result = await BookAsync(TestDates.NextWorkday(), "10:10");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task CreateAsync_UnknownService_ReturnsFalse()
        {
            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(9999))
                .ReturnsAsync((Service?)null);

            var result = await service.CreateAsync(
                9999, EmployeeId, TestDates.NextWorkday(), "10:00", null, UserId);

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
        }

        [Test]
        public async Task CreateAsync_UnknownEmployee_ReturnsFalse()
        {
            employeeRepository
                .Setup(r => r.GetByIdReadOnlyAsync(9999))
                .ReturnsAsync((Employee?)null);

            var result = await service.CreateAsync(
                ServiceId, 9999, TestDates.NextWorkday(), "10:00", null, UserId);

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
        }

        [Test]
        public async Task CreateAsync_EmployeeFromAnotherCategory_ReturnsFalse()
        {
            employee.CategoryId = 99;

            var result = await BookAsync(TestDates.NextWorkday(), "10:00");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
        }

        [Test]
        public async Task CreateAsync_SlotAlreadyTaken_ReturnsFalseAndDoesNotSave()
        {
            SetupConflict(true);

            var result = await BookAsync(TestDates.NextWorkday(), "10:00");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never());
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        // ---------- IsAvailableAsync ----------

        [Test]
        public async Task IsAvailableAsync_NoConflict_ReturnsTrue()
        {
            SetupConflict(false);

            var result = await service.IsAvailableAsync(
                TestDates.NextWorkday(), TimeSpan.FromHours(10), ServiceId, EmployeeId);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task IsAvailableAsync_Conflict_ReturnsFalse()
        {
            SetupConflict(true);

            var result = await service.IsAvailableAsync(
                TestDates.NextWorkday(), TimeSpan.FromHours(10), ServiceId, EmployeeId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task IsAvailableAsync_UnknownService_ReturnsFalseWithoutCheckingConflicts()
        {
            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(9999))
                .ReturnsAsync((Service?)null);

            var result = await service.IsAvailableAsync(
                TestDates.NextWorkday(), TimeSpan.FromHours(10), 9999, EmployeeId);

            Assert.That(result, Is.False);
            appointmentRepository.Verify(
                r => r.HasConflictAsync(
                    It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<int>(),
                    It.IsAny<int?>()),
                Times.Never());
        }

        // ---------- EditAsync ----------

        [Test]
        public async Task EditAsync_ByOwner_UpdatesAppointmentAndResetsStatusToPending()
        {
            var date = TestDates.NextWorkday();
            var appointment = CreateAppointment(10, date);

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(appointment);

            var result = await service.EditAsync(
                10, ServiceId, EmployeeId, date, "14:00", "Нова бележка", UserId);

            Assert.That(result, Is.True);
            Assert.That(appointment.StartTime, Is.EqualTo(date.AddHours(14)));
            Assert.That(appointment.EndTime, Is.EqualTo(date.AddHours(15)));
            Assert.That(appointment.Notes, Is.EqualTo("Нова бележка"));
            Assert.That(appointment.Status, Is.EqualTo("Pending"));
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task EditAsync_ExcludesTheEditedAppointmentFromConflictCheck()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(CreateAppointment(10, date));

            await service.EditAsync(10, ServiceId, EmployeeId, date, "10:00", null, UserId);

            appointmentRepository.Verify(
                r => r.HasConflictAsync(
                    date.AddHours(10),
                    date.AddHours(11),
                    EmployeeId,
                    It.Is<int?>(x => x == 10)),
                Times.Once());
        }

        [Test]
        public async Task EditAsync_AppointmentOfAnotherUser_ReturnsFalse()
        {
            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, "stranger"))
                .ReturnsAsync((Appointment?)null);

            var result = await service.EditAsync(
                10, ServiceId, EmployeeId, TestDates.NextWorkday(), "14:00", null, "stranger");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_SlotTakenByAnotherAppointment_ReturnsFalseAndKeepsData()
        {
            var date = TestDates.NextWorkday();
            var appointment = CreateAppointment(10, date);

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(appointment);
            SetupConflict(true);

            var result = await service.EditAsync(
                10, ServiceId, EmployeeId, date, "14:00", null, UserId);

            Assert.That(result, Is.False);
            Assert.That(appointment.StartTime, Is.EqualTo(date.AddHours(10)));
            Assert.That(appointment.Status, Is.EqualTo("Confirmed"));
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task EditAsync_EmployeeFromAnotherCategory_ReturnsFalse()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(CreateAppointment(10, date));
            employee.CategoryId = 99;

            var result = await service.EditAsync(
                10, ServiceId, EmployeeId, date, "14:00", null, UserId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task EditAsync_InvalidTime_ReturnsFalse()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(CreateAppointment(10, date));

            var result = await service.EditAsync(
                10, ServiceId, EmployeeId, date, "abc", null, UserId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task EditAsync_UnknownService_ReturnsFalse()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(CreateAppointment(10, date));
            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(9999))
                .ReturnsAsync((Service?)null);

            var result = await service.EditAsync(
                10, 9999, EmployeeId, date, "14:00", null, UserId);

            Assert.That(result, Is.False);
        }

        // ---------- DeleteAsync ----------

        [Test]
        public async Task DeleteAsync_ByOwner_DeletesAndSaves()
        {
            var appointment = CreateAppointment(10, TestDates.NextWorkday());

            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, UserId))
                .ReturnsAsync(appointment);

            var result = await service.DeleteAsync(10, UserId);

            Assert.That(result, Is.True);
            appointmentRepository.Verify(r => r.Delete(appointment), Times.Once());
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task DeleteAsync_AppointmentOfAnotherUser_ReturnsFalse()
        {
            appointmentRepository
                .Setup(r => r.GetTrackedByIdForUserAsync(10, "stranger"))
                .ReturnsAsync((Appointment?)null);

            var result = await service.DeleteAsync(10, "stranger");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.Delete(It.IsAny<Appointment>()), Times.Never());
        }

        // ---------- Reading ----------

        [Test]
        public async Task GetUserAppointmentsAsync_ReturnsAppointmentsFromRepository()
        {
            var appointments = new List<Appointment>
            {
                CreateAppointment(1, TestDates.NextWorkday()),
                CreateAppointment(2, TestDates.NextWorkday())
            };

            appointmentRepository
                .Setup(r => r.GetByUserAsync(UserId))
                .ReturnsAsync(appointments);

            var result = await service.GetUserAppointmentsAsync(UserId);

            Assert.That(result, Is.EqualTo(appointments));
        }

        [Test]
        public async Task GetByIdAsync_ReturnsAppointmentForTheUser()
        {
            var appointment = CreateAppointment(10, TestDates.NextWorkday());

            appointmentRepository
                .Setup(r => r.GetByIdForUserAsync(10, UserId))
                .ReturnsAsync(appointment);

            var result = await service.GetByIdAsync(10, UserId);

            Assert.That(result, Is.SameAs(appointment));
        }

        [Test]
        public async Task GetByIdAsync_AppointmentOfAnotherUser_ReturnsNull()
        {
            appointmentRepository
                .Setup(r => r.GetByIdForUserAsync(10, "stranger"))
                .ReturnsAsync((Appointment?)null);

            var result = await service.GetByIdAsync(10, "stranger");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAllServicesAsync_ReturnsServicesFromRepository()
        {
            var services = new List<Service>
            {
                new Service { Id = 1, Name = "Боядисване" },
                new Service { Id = 2, Name = "Сешоар" }
            };

            serviceRepository
                .Setup(r => r.GetAllOrderedByNameAsync())
                .ReturnsAsync(services);

            var result = await service.GetAllServicesAsync();

            Assert.That(result, Is.EqualTo(services));
        }

        // ---------- GetAvailableSlotsAsync ----------

        [Test]
        public async Task GetAvailableSlotsAsync_FreeDay_ReturnsAllQuarterHourSlots()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetByDateAsync(It.IsAny<DateTime>(), EmployeeId))
                .ReturnsAsync(new List<Appointment>());

            var slots = await service.GetAvailableSlotsAsync(date, ServiceId, EmployeeId);

            // 09:00 .. 17:00 every 15 minutes (the last 60 minute slot ends at 18:00).
            Assert.That(slots, Has.Count.EqualTo(33));
            Assert.That(slots.First(), Is.EqualTo("09:00"));
            Assert.That(slots.Last(), Is.EqualTo("17:00"));
        }

        [Test]
        public async Task GetAvailableSlotsAsync_BookedSlot_RemovesOverlappingSlots()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetByDateAsync(It.IsAny<DateTime>(), EmployeeId))
                .ReturnsAsync(new List<Appointment> { CreateAppointment(1, date) });

            var slots = await service.GetAvailableSlotsAsync(date, ServiceId, EmployeeId);

            Assert.That(slots, Does.Contain("09:00"));      // ends when the booking starts
            Assert.That(slots, Does.Contain("11:00"));      // starts when the booking ends
            Assert.That(slots, Does.Not.Contain("09:15"));
            Assert.That(slots, Does.Not.Contain("10:00"));
            Assert.That(slots, Does.Not.Contain("10:45"));
            Assert.That(slots, Has.Count.EqualTo(26));
        }

        [Test]
        public async Task GetAvailableSlotsAsync_UsesAppointmentsOfTheSelectedEmployeeOnly()
        {
            var date = TestDates.NextWorkday();

            appointmentRepository
                .Setup(r => r.GetByDateAsync(It.IsAny<DateTime>(), EmployeeId))
                .ReturnsAsync(new List<Appointment>());

            await service.GetAvailableSlotsAsync(date, ServiceId, EmployeeId);

            appointmentRepository.Verify(
                r => r.GetByDateAsync(It.IsAny<DateTime>(), EmployeeId),
                Times.Once());
        }

        [Test]
        public async Task GetAvailableSlotsAsync_Sunday_ReturnsEmpty()
        {
            var slots = await service.GetAvailableSlotsAsync(
                TestDates.NextSunday(), ServiceId, EmployeeId);

            Assert.That(slots, Is.Empty);
        }

        [Test]
        public async Task GetAvailableSlotsAsync_PastDate_ReturnsEmpty()
        {
            var slots = await service.GetAvailableSlotsAsync(
                DateTime.Today.AddDays(-1), ServiceId, EmployeeId);

            Assert.That(slots, Is.Empty);
        }

        [Test]
        public async Task GetAvailableSlotsAsync_UnknownService_ReturnsEmpty()
        {
            serviceRepository
                .Setup(r => r.GetByIdReadOnlyAsync(9999))
                .ReturnsAsync((Service?)null);

            var slots = await service.GetAvailableSlotsAsync(
                TestDates.NextWorkday(), 9999, EmployeeId);

            Assert.That(slots, Is.Empty);
        }

        [Test]
        public async Task GetAvailableSlotsAsync_EmployeeFromAnotherCategory_ReturnsEmpty()
        {
            employee.CategoryId = 99;

            var slots = await service.GetAvailableSlotsAsync(
                TestDates.NextWorkday(), ServiceId, EmployeeId);

            Assert.That(slots, Is.Empty);
        }

        // ---------- Admin ----------

        [Test]
        public async Task SetStatusAsync_ExistingAppointment_ChangesStatusAndSaves()
        {
            var appointment = CreateAppointment(5, TestDates.NextWorkday());
            appointment.Status = "Pending";

            appointmentRepository
                .Setup(r => r.GetTrackedByIdAsync(5))
                .ReturnsAsync(appointment);

            var result = await service.SetStatusAsync(5, "Confirmed");

            Assert.That(result, Is.True);
            Assert.That(appointment.Status, Is.EqualTo("Confirmed"));
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task SetStatusAsync_MissingAppointment_ReturnsFalse()
        {
            appointmentRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Appointment?)null);

            var result = await service.SetStatusAsync(9999, "Confirmed");

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Never());
        }

        [Test]
        public async Task DeleteAsAdminAsync_ExistingAppointment_DeletesAndSaves()
        {
            var appointment = CreateAppointment(5, TestDates.NextWorkday());

            appointmentRepository
                .Setup(r => r.GetTrackedByIdAsync(5))
                .ReturnsAsync(appointment);

            var result = await service.DeleteAsAdminAsync(5);

            Assert.That(result, Is.True);
            appointmentRepository.Verify(r => r.Delete(appointment), Times.Once());
            appointmentRepository.Verify(r => r.SaveChangesAsync(), Times.Once());
        }

        [Test]
        public async Task DeleteAsAdminAsync_MissingAppointment_ReturnsFalse()
        {
            appointmentRepository
                .Setup(r => r.GetTrackedByIdAsync(9999))
                .ReturnsAsync((Appointment?)null);

            var result = await service.DeleteAsAdminAsync(9999);

            Assert.That(result, Is.False);
            appointmentRepository.Verify(r => r.Delete(It.IsAny<Appointment>()), Times.Never());
        }

        [Test]
        public async Task GetAllForAdminAsync_ReturnsAppointmentsFromRepository()
        {
            var appointments = new List<Appointment>
            {
                CreateAppointment(1, TestDates.NextWorkday()),
                CreateAppointment(2, TestDates.NextWorkday())
            };

            appointmentRepository
                .Setup(r => r.GetAllWithDetailsAsync())
                .ReturnsAsync(appointments);

            var result = await service.GetAllForAdminAsync();

            Assert.That(result, Is.EqualTo(appointments));
        }

        [Test]
        public async Task GetPageForAdminAsync_ReturnsPagedResult()
        {
            var page = new List<Appointment>
            {
                CreateAppointment(1, TestDates.NextWorkday())
            };

            appointmentRepository
                .Setup(r => r.CountForAdminAsync("Confirmed"))
                .ReturnsAsync(12);
            appointmentRepository
                .Setup(r => r.GetPageForAdminAsync("Confirmed", 5, 5))
                .ReturnsAsync(page);

            var result = await service.GetPageForAdminAsync("Confirmed", 2, 5);

            Assert.That(result.Items, Is.EqualTo(page));
            Assert.That(result.TotalItems, Is.EqualTo(12));
            Assert.That(result.TotalPages, Is.EqualTo(3));
            Assert.That(result.Page, Is.EqualTo(2));
        }

        [Test]
        public async Task GetPageForAdminAsync_PageBeyondLastPage_IsClamped()
        {
            appointmentRepository
                .Setup(r => r.CountForAdminAsync(null))
                .ReturnsAsync(12);
            appointmentRepository
                .Setup(r => r.GetPageForAdminAsync(null, 10, 5))
                .ReturnsAsync(new List<Appointment>());

            var result = await service.GetPageForAdminAsync(null, 99, 5);

            Assert.That(result.Page, Is.EqualTo(3));
            appointmentRepository.Verify(
                r => r.GetPageForAdminAsync(null, 10, 5),
                Times.Once());
        }
    }
}