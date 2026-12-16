using System.Security.Claims;
using System.Text;
using ANDtrMedicalSafety.Controllers;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ANDtrMedicalSafety.Tests
{
    public class AdminToolsTests
    {
        // ---------- helpers ----------

        private sealed class NullTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

            public void SaveTempData(HttpContext context, IDictionary<string, object> values)
            {
            }
        }

        private static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static T WithHttp<T>(T controller) where T : Controller
        {
            var httpContext = new DefaultHttpContext();
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, new NullTempDataProvider());
            return controller;
        }

        private static (int adminId, int employeeId) SeedRoles(ApplicationDbContext context)
        {
            var admin = new Role { RoleName = AppFunctions.AdministratorRole };
            var employee = new Role { RoleName = "Employee" };
            context.Roles.AddRange(admin, employee);
            context.SaveChanges();
            return (admin.RoleID, employee.RoleID);
        }

        private static SafetyNotice NewNotice(string title = "Pump alarm", string device = "Pump X") => new()
        {
            Title = title,
            Description = "Description",
            DeviceName = device,
            Manufacturer = "Acme",
            NoticeDate = new DateTime(2025, 1, 15),
            RecallType = "Class I Recall"
        };

        // ---------- US4: roles & permissions ----------

        [Fact]
        public async Task GetAllowedFunctions_ReturnsOnlyFunctionsGrantedToTheUsersRole()
        {
            using var context = CreateContext();
            var (adminId, employeeId) = SeedRoles(context);
            context.RolePermissions.AddRange(
                new RolePermission { RoleID = employeeId, FunctionKey = AppFunctions.RiskReviews },
                new RolePermission { RoleID = adminId, FunctionKey = AppFunctions.UserManagement });
            context.SaveChanges();

            var service = new PermissionService(context);
            var employee = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Role, "Employee")
            }, "TestAuth"));

            var allowed = await service.GetAllowedFunctionsAsync(employee);

            Assert.Contains(AppFunctions.RiskReviews, allowed);
            Assert.DoesNotContain(AppFunctions.UserManagement, allowed);
            Assert.True(await service.HasAccessAsync(employee, AppFunctions.RiskReviews));
            Assert.False(await service.HasAccessAsync(employee, AppFunctions.RoleManagement));
        }

        [Fact]
        public async Task GetAllowedFunctions_ForAnonymousUser_ReturnsNothing()
        {
            using var context = CreateContext();
            SeedRoles(context);

            var service = new PermissionService(context);
            var allowed = await service.GetAllowedFunctionsAsync(new ClaimsPrincipal(new ClaimsIdentity()));

            Assert.Empty(allowed);
        }

        [Fact]
        public async Task Save_ForEmployee_ReplacesPermissionsWithTheSelection()
        {
            using var context = CreateContext();
            var (_, employeeId) = SeedRoles(context);
            context.RolePermissions.Add(new RolePermission { RoleID = employeeId, FunctionKey = AppFunctions.RiskReviews });
            context.SaveChanges();

            var controller = WithHttp(new RolesController(context));

            var result = await controller.Save(employeeId, new[] { AppFunctions.CustomerFeedback, "NotARealFunction" });

            Assert.IsType<RedirectToActionResult>(result);
            var keys = context.RolePermissions.Where(p => p.RoleID == employeeId).Select(p => p.FunctionKey).ToList();
            Assert.Single(keys);
            Assert.Equal(AppFunctions.CustomerFeedback, keys[0]);
        }

        [Fact]
        public async Task Save_ForAdministrator_AlwaysKeepsLockedFunctions()
        {
            using var context = CreateContext();
            var (adminId, _) = SeedRoles(context);

            var controller = WithHttp(new RolesController(context));

            await controller.Save(adminId, Array.Empty<string>());

            var keys = context.RolePermissions.Where(p => p.RoleID == adminId).Select(p => p.FunctionKey).ToList();
            foreach (var locked in AppFunctions.All.Where(f => f.AdminLocked))
            {
                Assert.Contains(locked.Key, keys);
            }
        }

        // ---------- US6: add / update / remove notices ----------

        [Fact]
        public async Task Create_WithValidNotice_SavesItAndRedirects()
        {
            using var context = CreateContext();
            var controller = WithHttp(new SafetyNoticesController(context));

            var result = await controller.Create(new SafetyNoticeFormViewModel
            {
                Title = "New recall",
                Description = "Details",
                DeviceName = "Device",
                Manufacturer = "Maker",
                NoticeDate = new DateTime(2025, 3, 1),
                RecallType = "Class II Recall"
            });

            Assert.IsType<RedirectToActionResult>(result);
            var saved = Assert.Single(context.SafetyNotices);
            Assert.Equal("New recall", saved.Title);
            Assert.NotNull(saved.LastModified);
        }

        [Fact]
        public async Task Create_WithDuplicateNotice_ReturnsFormWithError()
        {
            using var context = CreateContext();
            context.SafetyNotices.Add(NewNotice());
            context.SaveChanges();
            var controller = WithHttp(new SafetyNoticesController(context));

            var result = await controller.Create(new SafetyNoticeFormViewModel
            {
                Title = "pump alarm",
                Description = "Details",
                DeviceName = "PUMP X",
                Manufacturer = "Acme",
                NoticeDate = new DateTime(2025, 1, 15),
                RecallType = "Class I Recall"
            });

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
            Assert.Single(context.SafetyNotices);
        }

        [Fact]
        public async Task Create_WithFutureDate_IsRejected()
        {
            using var context = CreateContext();
            var controller = WithHttp(new SafetyNoticesController(context));

            var result = await controller.Create(new SafetyNoticeFormViewModel
            {
                Title = "Future",
                Description = "Details",
                DeviceName = "Device",
                Manufacturer = "Maker",
                NoticeDate = DateTime.Today.AddDays(5),
                RecallType = "Class I Recall"
            });

            Assert.IsType<ViewResult>(result);
            Assert.Empty(context.SafetyNotices);
        }

        [Fact]
        public async Task Edit_ChangesTheStoredNotice()
        {
            using var context = CreateContext();
            var notice = NewNotice();
            context.SafetyNotices.Add(notice);
            context.SaveChanges();
            var controller = WithHttp(new SafetyNoticesController(context));

            var result = await controller.Edit(notice.NoticeID, new SafetyNoticeFormViewModel
            {
                NoticeID = notice.NoticeID,
                Title = "Pump alarm (updated)",
                Description = "Updated",
                DeviceName = "Pump X",
                Manufacturer = "Acme",
                NoticeDate = notice.NoticeDate,
                RecallType = "Class I Recall"
            });

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Pump alarm (updated)", context.SafetyNotices.Single().Title);
        }

        [Fact]
        public async Task DeleteConfirmed_WhenNoticeIsUnused_RemovesIt()
        {
            using var context = CreateContext();
            var notice = NewNotice();
            context.SafetyNotices.Add(notice);
            context.SaveChanges();
            var controller = WithHttp(new SafetyNoticesController(context));

            await controller.DeleteConfirmed(notice.NoticeID);

            Assert.Empty(context.SafetyNotices);
        }

        [Fact]
        public async Task DeleteConfirmed_WhenNoticeHasFindings_KeepsIt()
        {
            using var context = CreateContext();
            var notice = NewNotice();
            context.SafetyNotices.Add(notice);
            context.SaveChanges();
            context.Findings.Add(new Finding
            {
                ReviewID = 1,
                NoticeID = notice.NoticeID,
                FindingDetails = "Used in a review",
                CreatedDate = DateTime.UtcNow
            });
            context.SaveChanges();
            var controller = WithHttp(new SafetyNoticesController(context));

            await controller.DeleteConfirmed(notice.NoticeID);

            Assert.Single(context.SafetyNotices);
            Assert.NotNull(controller.TempData["ErrorMessage"]);
        }

        // ---------- US5: data set ----------

        [Fact]
        public async Task BulkAction_Archive_ThenRestore_TogglesIsArchived()
        {
            using var context = CreateContext();
            var notice = NewNotice();
            context.SafetyNotices.Add(notice);
            context.SaveChanges();
            var controller = WithHttp(new DeviceDataSetController(context));

            await controller.BulkAction(new[] { notice.NoticeID }, "archive", null, null, null, "all");
            Assert.True(context.SafetyNotices.Single().IsArchived);

            await controller.BulkAction(new[] { notice.NoticeID }, "restore", null, null, null, "all");
            Assert.False(context.SafetyNotices.Single().IsArchived);
        }

        [Fact]
        public async Task Index_ReportsCountsAndDataQualityProblems()
        {
            using var context = CreateContext();
            context.SafetyNotices.AddRange(
                NewNotice("A", "Device 1"),
                NewNotice("A", "Device 1"),
                new SafetyNotice { Title = "B", Description = "", DeviceName = "D", Manufacturer = "M", NoticeDate = DateTime.Today, RecallType = "Safety Notice", IsArchived = true });
            context.SaveChanges();
            var controller = WithHttp(new DeviceDataSetController(context));

            var result = await controller.Index(null, null, null, "all");

            var model = Assert.IsType<DataSetIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.Equal(3, model.TotalCount);
            Assert.Equal(1, model.ArchivedCount);
            Assert.Equal(1, model.IncompleteCount);
            Assert.Equal(2, model.DuplicateCount);
        }

        [Fact]
        public async Task Import_ValidFile_AddsNewNoticesAndSkipsDuplicates()
        {
            using var context = CreateContext();
            context.SafetyNotices.Add(NewNotice("Existing", "Dev"));
            context.SaveChanges();
            var controller = WithHttp(new DeviceDataSetController(context));

            var csv = "Title,Description,DeviceName,Manufacturer,NoticeDate,RecallType\n" +
                      "Existing,Text,Dev,Acme,2025-01-15,Class I Recall\n" +
                      "\"Brand new, with comma\",Text,Dev 2,Acme,2025-02-01,Class II Recall\n";

            var result = await controller.Import(CreateFormFile(csv));

            var model = Assert.IsType<ImportResultViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.True(model.Completed);
            Assert.Equal(1, model.ImportedCount);
            Assert.Equal(1, model.SkippedDuplicateCount);
            Assert.Equal(2, context.SafetyNotices.Count());
        }

        [Fact]
        public async Task Import_WithInvalidRow_ImportsNothing()
        {
            using var context = CreateContext();
            var controller = WithHttp(new DeviceDataSetController(context));

            var csv = "Title,Description,DeviceName,Manufacturer,NoticeDate,RecallType\n" +
                      "Good,Text,Dev,Acme,2025-01-15,Class I Recall\n" +
                      "Bad,Text,Dev,Acme,not-a-date,Class I Recall\n";

            var result = await controller.Import(CreateFormFile(csv));

            var model = Assert.IsType<ImportResultViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.False(model.Completed);
            Assert.Contains(model.Errors, e => e.StartsWith("Row 3"));
            Assert.Empty(context.SafetyNotices);
        }

        [Fact]
        public async Task Import_WithMissingColumn_IsRejected()
        {
            using var context = CreateContext();
            var controller = WithHttp(new DeviceDataSetController(context));

            var result = await controller.Import(CreateFormFile("Title,Description\nA,B\n"));

            var model = Assert.IsType<ImportResultViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.False(model.Completed);
            Assert.Empty(context.SafetyNotices);
        }

        // ---------- CSV helper ----------

        [Fact]
        public void CsvParser_HandlesQuotedCommasEscapedQuotesAndLineBreaks()
        {
            var text = "a,\"b,c\",\"say \"\"hi\"\"\"\n\"multi\nline\",x,y\n";

            var rows = CsvParser.Parse(new StringReader(text));

            Assert.Equal(2, rows.Count);
            Assert.Equal(new[] { "a", "b,c", "say \"hi\"" }, rows[0]);
            Assert.Equal(new[] { "multi\nline", "x", "y" }, rows[1]);
        }

        [Fact]
        public void CsvParser_Escape_ProtectsAgainstFormulaInjection()
        {
            Assert.StartsWith("'", CsvParser.Escape("=SUM(A1:A9)"));
            Assert.Equal("\"a,b\"", CsvParser.Escape("a,b"));
        }

        private static IFormFile CreateFormFile(string content)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);
            return new FormFile(stream, 0, bytes.Length, "csvFile", "notices.csv");
        }
    }
}
