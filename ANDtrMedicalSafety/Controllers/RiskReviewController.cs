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
    }
}