
using ANDtrMedicalSafety.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ANDtrMedicalSafety.ViewModels;

namespace ANDtrMedicalSafety.Controllers
{
    public class CommentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommentsController(ApplicationDbContext context)
        {
            _context = context;
        }
        
        [HttpGet]
        public async Task<IActionResult> ReviewComments()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            if (!User.IsInRole("Employee"))
            {
                return StatusCode(403);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int employeeId))
            {
                return Unauthorized();
            }

            var comments = await (
                from c in _context.Comments
                join u in _context.Users
                    on c.UserID equals u.UserID
                join f in _context.Findings
                    on c.FindingID equals f.FindingID
                join r in _context.RiskReviews
                    on f.ReviewID equals r.ReviewID
                where r.EmployeeID == employeeId
                    && _context.SharedFindings.Any(sf =>
                        sf.FindingID == c.FindingID
                        && sf.CustomerID == c.UserID)
                orderby c.CommentDate descending
                select new CustomerCommentViewModel
                {
                    CommentID = c.CommentID,
                    FindingID = f.FindingID,
                    ReviewID = r.ReviewID,
                    CustomerName = u.FullName,
                    ReviewTitle = r.ReviewTitle,
                    FindingDetails = f.FindingDetails,
                    CommentText = c.CommentText,
                    CommentDate = c.CommentDate
                }
            ).ToListAsync();

            return View(comments);
        }
    }
}
