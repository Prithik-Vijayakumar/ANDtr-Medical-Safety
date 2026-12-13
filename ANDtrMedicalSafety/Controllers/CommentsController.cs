
using ANDtrMedicalSafety.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ANDtrMedicalSafety.ViewModels;
﻿using ANDtrMedicalSafety.Data;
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
        
        [HttpGet]
        public async Task<IActionResult> ReviewComments()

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
