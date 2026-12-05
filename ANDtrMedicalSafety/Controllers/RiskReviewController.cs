using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    public class RiskReviewController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RiskReviewController(ApplicationDbContext context)
        {
            _context = context;
        }

        // US07 - Retrieve safety notices
        [HttpGet]
        public async Task<IActionResult> SelectNotices()
        {
            var notices = await _context.SafetyNotices
                .OrderByDescending(n => n.NoticeDate)
                .ToListAsync();

            return View(notices);
        }

        // US07 - Receive selected safety notices
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSelectedNotices(
            string reviewTitle, int[] selectedNoticeIds)
        {
            if (string.IsNullOrWhiteSpace(reviewTitle))
            {
                return BadRequest("Please enter a risk review title.");
            }

            if (selectedNoticeIds == null || selectedNoticeIds.Length == 0)
            {
                return BadRequest("Please select at least one safety notice.");
            }

            var selectedNotices = await _context.SafetyNotices
                .Where(n => selectedNoticeIds.Contains(n.NoticeID))
                .ToListAsync();

            if (selectedNotices.Count != selectedNoticeIds.Distinct().Count())
            {
                return BadRequest("Invalid safety notice selection.");
            }

            ViewBag.ReviewTitle = reviewTitle.Trim();

            return View("SelectedNotices", selectedNotices);
        }
// US08 - Add comments to selected safety notices
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AddComments(
    string reviewTitle,
    int[] selectedNoticeIds,
    Dictionary<int, string> comments)
{
    if (string.IsNullOrWhiteSpace(reviewTitle))
    {
        return BadRequest("Please enter a risk review title.");
    }

    if (selectedNoticeIds == null || selectedNoticeIds.Length == 0)
    {
        return BadRequest("No safety notices were selected.");
    }

    var selectedNotices = await _context.SafetyNotices
        .Where(n => selectedNoticeIds.Contains(n.NoticeID))
        .ToListAsync();

    if (selectedNotices.Count != selectedNoticeIds.Distinct().Count())
    {
        return BadRequest("Invalid safety notice selection.");
    }

    var noticeComments = new Dictionary<int, string>();

    foreach (var notice in selectedNotices)
    {
        string comment = string.Empty;

        if (comments != null &&
            comments.TryGetValue(notice.NoticeID, out var text))
        {
            comment = text?.Trim() ?? string.Empty;
        }

        if (comment.Length > 2000)
        {
            return BadRequest("Comments cannot exceed 2000 characters.");
        }

        noticeComments[notice.NoticeID] = comment;
    }

    ViewBag.ReviewTitle = reviewTitle.Trim();
    ViewBag.Comments = noticeComments;

    return View("ReviewSummary", selectedNotices);
}

        // US09 - Save risk-review findings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveReview(
            string reviewTitle,
            int[] selectedNoticeIds,
            Dictionary<int, string> comments)
        {
            if (string.IsNullOrWhiteSpace(reviewTitle))
            {
                return BadRequest("Please enter a risk review title.");
            }

            if (selectedNoticeIds == null ||
                selectedNoticeIds.Length == 0)
            {
                return BadRequest("No safety notices were selected.");
            }

            var selectedNotices = await _context.SafetyNotices
                .Where(n => selectedNoticeIds.Contains(n.NoticeID))
                .ToListAsync();

            if (selectedNotices.Count !=
                selectedNoticeIds.Distinct().Count())
            {
                return BadRequest("Invalid safety notice selection.");
            }

            foreach (var notice in selectedNotices)
            {
                if (comments != null &&
                    comments.TryGetValue(notice.NoticeID, out var text)
                    && text != null && text.Trim().Length > 2000)
                {
                    return BadRequest(
                        "Comments cannot exceed 2000 characters.");
                }
            }
// Temporary employee identification for local testing
var employee = await _context.Users
    .FirstOrDefaultAsync(u =>
        u.Email == "test.employee@example.com");

if (!HttpContext.RequestServices
    .GetRequiredService<IWebHostEnvironment>().IsDevelopment())
{
    return StatusCode(403);
}

if (employee == null)
{
    return BadRequest("Test employee account not found.");
}

using var transaction =
    await _context.Database.BeginTransactionAsync();

// Create risk review
var review = new RiskReview
{
    ReviewTitle = reviewTitle.Trim(),
    ReviewDate = DateTime.Now,
    EmployeeID = employee.UserID,
    ReviewStatus = "Saved"
};

_context.RiskReviews.Add(review);
await _context.SaveChangesAsync();

// Save findings and comments
foreach (var notice in selectedNotices)
{
    var finding = new Finding
    {
        ReviewID = review.ReviewID,
        NoticeID = notice.NoticeID,
        FindingDetails = notice.Description,
        CreatedDate = DateTime.Now
    };

    _context.Findings.Add(finding);
    await _context.SaveChangesAsync();

    if (comments != null &&
        comments.TryGetValue(notice.NoticeID, out var text)
        && !string.IsNullOrWhiteSpace(text))
    {
        var comment = new Comment
        {
            FindingID = finding.FindingID,
            UserID = employee.UserID,
            CommentText = text.Trim(),
            CommentDate = DateTime.Now
        };

        _context.Comments.Add(comment);
    }
}

await _context.SaveChangesAsync();
await transaction.CommitAsync();

TempData["SuccessMessage"] =
    "Risk review saved successfully.";

return RedirectToAction("SelectNotices");

        }
// US09 - Retrieve saved risk reviews
[HttpGet]
public async Task<IActionResult> SavedReviews()
{
    // Temporary employee ID for local testing only
if (!HttpContext.RequestServices
    .GetRequiredService<IWebHostEnvironment>().IsDevelopment())
{
    return StatusCode(403);
}
    int employeeId = 1;

    var reviews = await _context.RiskReviews
        .Where(r => r.EmployeeID == employeeId
                 && r.ReviewStatus == "Saved")
        .OrderByDescending(r => r.ReviewDate)
        .ToListAsync();

    return View(reviews);
}
// US09 - View saved findings and comments
[HttpGet]
public async Task<IActionResult> ViewFindings(int id)
{
    if (!HttpContext.RequestServices
        .GetRequiredService<IWebHostEnvironment>().IsDevelopment())
    {
        return StatusCode(403);
    }

    // Temporary employee ID for local testing only
    int employeeId = 1;

    var review = await _context.RiskReviews
        .FirstOrDefaultAsync(r => r.ReviewID == id
            && r.EmployeeID == employeeId
            && r.ReviewStatus == "Saved");

    if (review == null)
    {
        return NotFound();
    }

    var findings = await _context.Findings
        .Where(f => f.ReviewID == id)
        .ToListAsync();

    var noticeIds = findings
        .Select(f => f.NoticeID)
        .ToList();

    var notices = await _context.SafetyNotices
        .Where(n => noticeIds.Contains(n.NoticeID))
        .ToListAsync();

    var findingIds = findings
        .Select(f => f.FindingID)
        .ToList();

    var comments = await _context.Comments
        .Where(c => findingIds.Contains(c.FindingID)
            && c.UserID == employeeId)
        .ToListAsync();

    ViewBag.Review = review;
    ViewBag.Findings = findings;
    ViewBag.Notices = notices;
    ViewBag.Comments = comments;

    return View();
}
    }
}