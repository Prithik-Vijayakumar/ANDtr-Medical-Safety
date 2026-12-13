using System.Security.Claims;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> ReviewComments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var employeeId))
            {
                return Forbid();
            }

            var comments = await (
                from comment in _context.Comments
                join customer in _context.Users
                    on comment.UserID equals customer.UserID
                join role in _context.Roles
                    on customer.RoleID equals role.RoleID
                join finding in _context.Findings
                    on comment.FindingID equals finding.FindingID
                join review in _context.RiskReviews
                    on finding.ReviewID equals review.ReviewID
                where review.EmployeeID == employeeId
                    && role.RoleName == "Customer"
                    && _context.SharedFindings.Any(shared =>
                        shared.FindingID == finding.FindingID
                        && shared.CustomerID == customer.UserID)
                orderby comment.CommentDate descending
                select new CustomerCommentViewModel
                {
                    CommentID = comment.CommentID,
                    FindingID = finding.FindingID,
                    ReviewID = review.ReviewID,
                    CustomerName = customer.FullName,
                    ReviewTitle = review.ReviewTitle,
                    FindingDetails = finding.FindingDetails,
                    CommentText = comment.CommentText,
                    CommentDate = comment.CommentDate
                }
            ).ToListAsync();

            return View(comments);
        }

        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> SharedFindings()
        {
            if (!TryGetCurrentUserId(out var customerId))
            {
                return Forbid();
            }

            var findings = await _context.Findings
                .Where(finding => _context.SharedFindings.Any(shared =>
                    shared.FindingID == finding.FindingID
                    && shared.CustomerID == customerId))
                .OrderByDescending(finding => finding.CreatedDate)
                .ToListAsync();

            return View(findings);
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int findingId, string commentText)
        {
            if (!TryGetCurrentUserId(out var customerId))
            {
                return Forbid();
            }

            var isSharedWithCustomer = await _context.SharedFindings.AnyAsync(shared =>
                shared.FindingID == findingId
                && shared.CustomerID == customerId);

            if (!isSharedWithCustomer)
            {
                return NotFound();
            }

            var normalizedComment = commentText?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedComment))
            {
                TempData["ErrorMessage"] = "Please enter a comment.";
                return RedirectToAction(nameof(SharedFindings));
            }

            if (normalizedComment.Length > 2000)
            {
                TempData["ErrorMessage"] = "Comments cannot exceed 2000 characters.";
                return RedirectToAction(nameof(SharedFindings));
            }

            _context.Comments.Add(new Comment
            {
                FindingID = findingId,
                UserID = customerId,
                CommentText = normalizedComment,
                CommentDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Comment submitted successfully.";

            return RedirectToAction(nameof(SharedFindings));
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claimValue, out userId);
        }
    }
}