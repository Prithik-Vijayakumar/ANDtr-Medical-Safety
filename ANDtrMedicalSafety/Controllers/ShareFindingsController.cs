using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ANDtrMedicalSafety.Controllers
{
    public class ShareFindingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShareFindingsController(ApplicationDbContext context)
        {
            _context = context;
        }


        [HttpGet]
        public async Task<IActionResult> Index(int reviewId)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            if (!User.IsInRole("Employee"))
            {
                return StatusCode(403);
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int employeeId))
            {
                return Unauthorized();
            }

            var review = await _context.RiskReviews
                .FirstOrDefaultAsync(r =>
                    r.ReviewID == reviewId &&
                    r.EmployeeID == employeeId &&
                    r.ReviewStatus == "Saved");

            if (review == null)
            {
                return NotFound();
            }

            var findings = await _context.Findings
                .Where(f => f.ReviewID == reviewId)
                .ToListAsync();

            var noticeIds = findings
                .Select(f => f.NoticeID)
                .ToList();

            var notices = await _context.SafetyNotices
                .Where(n => noticeIds.Contains(n.NoticeID))
                .ToListAsync();

            var customers = await _context.Users
                .Where(u => _context.Roles.Any(r =>
                    r.RoleID == u.RoleID &&
                    r.RoleName == "Customer"))
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var model = new ShareFindingsViewModel
            {
                ReviewID = review.ReviewID,
                ReviewTitle = review.ReviewTitle,
                Findings = findings,
                Customers = customers,
                Notices = notices
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Share(
            int reviewId,
            int customerId,
            List<int> selectedFindingIds)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            if (!User.IsInRole("Employee"))
            {
                return StatusCode(403);
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int employeeId))
            {
                return Unauthorized();
            }

            var reviewExists = await _context.RiskReviews
                .AnyAsync(r =>
                    r.ReviewID == reviewId &&
                    r.EmployeeID == employeeId &&
                    r.ReviewStatus == "Saved");

            if (!reviewExists)
            {
                return NotFound();
            }

            var validCustomer = await _context.Users
                .AnyAsync(u =>
                    u.UserID == customerId &&
                    _context.Roles.Any(r =>
                        r.RoleID == u.RoleID &&
                        r.RoleName == "Customer"));

            if (!validCustomer)
            {
                TempData["ErrorMessage"] =
                    "Please select a valid customer.";

                return RedirectToAction(
                    nameof(Index), new { reviewId });
            }

            if (selectedFindingIds == null ||
                !selectedFindingIds.Any())
            {
                TempData["ErrorMessage"] =
                    "Please select at least one finding.";

                return RedirectToAction(
                    nameof(Index), new { reviewId });
            }

            var requestedIds = selectedFindingIds
                .Distinct()
                .ToList();

            var validFindingIds = await _context.Findings
                .Where(f =>
                    f.ReviewID == reviewId &&
                    requestedIds.Contains(f.FindingID))
                .Select(f => f.FindingID)
                .ToListAsync();

            if (validFindingIds.Count != requestedIds.Count)
            {
                return BadRequest("Invalid findings selected.");
            }

            int sharedCount = 0;

            foreach (var findingId in validFindingIds)
            {
                var alreadyShared =
                    await _context.SharedFindings.AnyAsync(sf =>
                        sf.FindingID == findingId &&
                        sf.CustomerID == customerId);

                if (!alreadyShared)
                {
                    var sharedFinding = new SharedFinding
                    {
                        FindingID = findingId,
                        CustomerID = customerId,
                        SharedDate = DateTime.UtcNow
                    };

                    _context.SharedFindings.Add(sharedFinding);
                    sharedCount++;
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = sharedCount > 0
                ? $"{sharedCount} finding(s) shared successfully."
                : "Selected findings are already shared.";

            return RedirectToAction(
                nameof(Index), new { reviewId });
        }
    }
}