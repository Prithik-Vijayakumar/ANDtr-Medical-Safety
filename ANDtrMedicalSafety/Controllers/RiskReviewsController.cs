using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ANDtrMedicalSafety.Controllers
{
    public class RiskReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RiskReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }
      
        [HttpGet("/RiskReviews/GenerateReport")]
        public async Task<IActionResult> SelectReview()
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

            var reviews = await _context.RiskReviews
                .Where(r => r.EmployeeID == employeeId)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync();

            return View(reviews);
        }

        [HttpGet]
        public async Task<IActionResult> GenerateReport(int id)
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
                    r.ReviewID == id &&
                    r.EmployeeID == employeeId);

            if (review == null)
            {
                return NotFound();
            }

            var findings = await (
                from f in _context.Findings
                join n in _context.SafetyNotices
                    on f.NoticeID equals n.NoticeID
                where f.ReviewID == id
                orderby f.CreatedDate descending
                select new ReportFindingViewModel
                {
                    FindingID = f.FindingID,
                    NoticeTitle = n.Title,
                    DeviceName = n.DeviceName,
                    Manufacturer = n.Manufacturer,
                    FindingDetails = f.FindingDetails,
                    CreatedDate = f.CreatedDate
                }
            ).ToListAsync();

            var report = new RiskReviewReportViewModel
            {
                ReviewID = review.ReviewID,
                ReviewTitle = review.ReviewTitle,
                ReviewDate = review.ReviewDate,
                ReviewStatus = review.ReviewStatus,
                Findings = findings
            };

            return View(report);
        }
    }
}
