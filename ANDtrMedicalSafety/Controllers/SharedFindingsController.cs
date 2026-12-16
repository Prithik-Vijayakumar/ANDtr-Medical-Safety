using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ANDtrMedicalSafety.Controllers
{
    [Authorize]
    [RequireFunction(AppFunctions.SharedFindings)]
    public class SharedFindingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SharedFindingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int customerId))
            {
                return Unauthorized();
            }

            var sharedFindings = await (
                from sf in _context.SharedFindings

                join f in _context.Findings
                    on sf.FindingID equals f.FindingID

                join n in _context.SafetyNotices
                    on f.NoticeID equals n.NoticeID

                where sf.CustomerID == customerId

                orderby sf.SharedDate descending

                select new
                {
                    Finding = f,
                    NoticeTitle = n.Title,
                    DeviceName = n.DeviceName,
                    Manufacturer = n.Manufacturer,
                    SharedDate = sf.SharedDate
                }
            ).ToListAsync();

            var findingIds = sharedFindings.Select(x => x.Finding.FindingID).ToList();
            var employeeComments = await (
                from comment in _context.Comments
                join reviewFinding in _context.Findings on comment.FindingID equals reviewFinding.FindingID
                join review in _context.RiskReviews on reviewFinding.ReviewID equals review.ReviewID
                join employee in _context.Users on comment.UserID equals employee.UserID
                join role in _context.Roles on employee.RoleID equals role.RoleID
                where findingIds.Contains(comment.FindingID)
                    && review.EmployeeID == comment.UserID
                    && role.RoleName == "Employee"
                orderby comment.CommentDate descending
                select new
                {
                    comment.FindingID,
                    Comment = new SharedFindingCommentViewModel
                    {
                        EmployeeName = employee.FullName,
                        CommentText = comment.CommentText,
                        CommentDate = comment.CommentDate
                    }
                }
            ).ToListAsync();

            var findings = sharedFindings.Select(x => new SharedFindingViewModel
            {
                FindingID = x.Finding.FindingID,
                NoticeTitle = x.NoticeTitle,
                DeviceName = x.DeviceName,
                Manufacturer = x.Manufacturer,
                FindingDetails = x.Finding.FindingDetails,
                SharedDate = x.SharedDate,
                EmployeeComments = employeeComments
                    .Where(c => c.FindingID == x.Finding.FindingID)
                    .Select(c => c.Comment)
                    .ToList()
            }).ToList();

            return View(findings);
        }
    }
}
