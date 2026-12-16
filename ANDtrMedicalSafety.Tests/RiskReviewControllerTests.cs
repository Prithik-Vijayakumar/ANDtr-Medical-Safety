using ANDtrMedicalSafety.Controllers;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Tests
{
    public class RiskReviewControllerTests
    {
        [Fact]
        public async Task SelectNotices_AppliesSearchAndSelectedFilters()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            context.SafetyNotices.AddRange(
                new SafetyNotice
                {
                    Title = "Infusion pump battery recall",
                    Description = "Battery replacement is required.",
                    DeviceName = "Pump 360",
                    Manufacturer = "ICU Medical",
                    NoticeDate = new DateTime(2026, 1, 10),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "Infusion pump software correction",
                    Description = "Install the corrected software.",
                    DeviceName = "Pump 500",
                    Manufacturer = "ICU Medical",
                    NoticeDate = new DateTime(2026, 1, 9),
                    RecallType = "Class II Recall"
                },
                new SafetyNotice
                {
                    Title = "Monitor battery recall",
                    Description = "Replace the battery.",
                    DeviceName = "Patient Monitor",
                    Manufacturer = "Other Medical",
                    NoticeDate = new DateTime(2026, 1, 8),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "Archived pump recall",
                    Description = "This notice is archived.",
                    DeviceName = "Pump 360",
                    Manufacturer = "ICU Medical",
                    NoticeDate = new DateTime(2026, 1, 7),
                    RecallType = "Class I Recall",
                    IsArchived = true
                });
            await context.SaveChangesAsync();

            var controller = new RiskReviewController(context);
            var result = await controller.SelectNotices(
                "pump",
                "Class I Recall",
                "icu medical");

            var view = Assert.IsType<ViewResult>(result);
            var notices = Assert.IsAssignableFrom<IEnumerable<SafetyNotice>>(view.Model);
            var notice = Assert.Single(notices);
            Assert.Equal("Infusion pump battery recall", notice.Title);
        }
    }
}