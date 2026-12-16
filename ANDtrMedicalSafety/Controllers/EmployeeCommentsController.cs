using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ANDtrMedicalSafety.Controllers
{
    [Authorize]
    [RequireFunction(AppFunctions.EmployeeComments)]
    public class EmployeeCommentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmployeeCommentsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int customerId))
            {
                return Forbid();
            }

            var comments = await (
                from c in _context.Comments
                join f in _context.Findings
                    on c.FindingID equals f.FindingID
                join u in _context.Users
                    on c.UserID equals u.UserID
                join r in _context.Roles
                    on u.RoleID equals r.RoleID

                where r.RoleName == "Employee"
                    && _context.SharedFindings.Any(s =>
                        s.FindingID == f.FindingID &&
                        s.CustomerID == customerId)

                orderby c.CommentDate descending

                select new EmployeeCommentViewModel
                {
                    CommentID = c.CommentID,
                    FindingID = f.FindingID,
                    FindingDetails = f.FindingDetails,
                    EmployeeName = u.FullName,
                    CommentText = c.CommentText,
                    CommentDate = c.CommentDate
                }
            ).ToListAsync();

            return View(comments);
        }
    }
}