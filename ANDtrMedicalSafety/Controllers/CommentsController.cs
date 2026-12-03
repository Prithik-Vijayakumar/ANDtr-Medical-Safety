using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace ANDtrMedicalSafety.Controllers
{
    public class CommentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<List<Finding>> GetSharedFindingsAsync(int customerId)
        {
            var findings = await _context.Findings
                .Where(f => _context.SharedFindings
                    .Any(sf => sf.FindingID == f.FindingID
                        && sf.CustomerID == customerId))
                .ToListAsync();

            return findings;
        }

        [HttpGet]
        public async Task<IActionResult> SharedFindings()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            if (!User.IsInRole("Customer"))
            {
                return StatusCode(403);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int customerId))
            {
                return Unauthorized();
            }

            var findings = await GetSharedFindingsAsync(customerId);

            return View(findings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(
            int findingId, string commentText)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            if (!User.IsInRole("Customer"))
            {
                return StatusCode(403);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int customerId))
            {
                return Unauthorized();
            }

            var isShared = await _context.SharedFindings
                .AnyAsync(sf => sf.FindingID == findingId
                    && sf.CustomerID == customerId);

            if (!isShared)
            {
                return StatusCode(403);
            }

            if (string.IsNullOrWhiteSpace(commentText))
            {
                return BadRequest("Please enter a comment.");
            }

            var comment = new Comment
            {
                FindingID = findingId,
                UserID = customerId,
                CommentText = commentText.Trim(),
                CommentDate = DateTime.UtcNow
            };

            _context.Comments.Add(comment);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Comment submitted successfully.";

            return RedirectToAction(nameof(SharedFindings));
        }
  
    }
}