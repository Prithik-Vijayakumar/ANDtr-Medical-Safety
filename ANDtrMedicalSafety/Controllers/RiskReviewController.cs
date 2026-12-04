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
    }
}