using ANDtrMedicalSafety.Services;
using System.Security.Claims;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    [Authorize]
    [RequireFunction(AppFunctions.RiskReviews)]
    public class RiskReviewController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RiskReviewController(ApplicationDbContext context)
        {
            _context = context;
        }

        // US07 - Retrieve safety notices
        [HttpGet]
        public async Task<IActionResult> SelectNotices(
            string? searchTerm,
            string? recallType,
            string? manufacturer)
        {
            var noticesQuery = _context.SafetyNotices
                .AsNoTracking()
                .Where(notice => !notice.IsArchived);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearch = searchTerm.Trim().ToLowerInvariant();
                noticesQuery = noticesQuery.Where(notice =>
                    notice.Title.ToLower().Contains(normalizedSearch) ||
                    notice.DeviceName.ToLower().Contains(normalizedSearch) ||
                    notice.Manufacturer.ToLower().Contains(normalizedSearch));
            }

            if (!string.IsNullOrWhiteSpace(recallType))
            {
                noticesQuery = noticesQuery.Where(notice => notice.RecallType == recallType);
            }

            if (!string.IsNullOrWhiteSpace(manufacturer))
            {
                var normalizedManufacturer = manufacturer.Trim().ToLowerInvariant();
                noticesQuery = noticesQuery.Where(notice =>
                    notice.Manufacturer.ToLower() == normalizedManufacturer);
            }

            var notices = await noticesQuery
                .OrderByDescending(notice => notice.NoticeDate)
                .ThenBy(notice => notice.Title)
                .ToListAsync();

            ViewData["SearchTerm"] = searchTerm;
            ViewData["RecallType"] = recallType;
            ViewData["Manufacturer"] = manufacturer;
            ViewBag.RecallTypes = NoticeRules.RecallTypes;
            ViewBag.Manufacturers = await _context.SafetyNotices
                .AsNoTracking()
                .Where(notice => !notice.IsArchived)
                .Select(notice => notice.Manufacturer)
                .Distinct()
                .OrderBy(name => name)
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

            var selectedNotices = await GetSelectedNoticesAsync(selectedNoticeIds);

            if (!IsValidNoticeSelection(selectedNoticeIds, selectedNotices))
            {
                return BadRequest("Invalid safety notice selection.");
            }

            return RedirectToAction(nameof(AddComments), new
            {
                reviewTitle = reviewTitle.Trim(),
                selectedNoticeIds
            });
        }

        // US08 - Add comments to selected safety notices
        [HttpGet]
        public async Task<IActionResult> AddComments(
            string reviewTitle,
            int[] selectedNoticeIds)
        {
            if (string.IsNullOrWhiteSpace(reviewTitle))
            {
                return BadRequest("Please enter a risk review title.");
            }

            if (selectedNoticeIds == null || selectedNoticeIds.Length == 0)
            {
                return BadRequest("No safety notices were selected.");
            }

            var selectedNotices = await GetSelectedNoticesAsync(selectedNoticeIds);

            if (!IsValidNoticeSelection(selectedNoticeIds, selectedNotices))
            {
                return BadRequest("Invalid safety notice selection.");
            }

            ViewBag.ReviewTitle = reviewTitle.Trim();
            return View("SelectedNotices", selectedNotices);
        }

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

            var selectedNotices = await GetSelectedNoticesAsync(selectedNoticeIds);

            if (!IsValidNoticeSelection(selectedNoticeIds, selectedNotices))
            {
                return BadRequest("Invalid safety notice selection.");
            }

            var noticeComments = NormalizeComments(selectedNotices, comments);
            if (noticeComments.Values.Any(comment => comment.Length > 2000))
            {
                return BadRequest("Comments cannot exceed 2000 characters.");
            }

            ViewBag.ReviewTitle = reviewTitle.Trim();
            ViewBag.Comments = noticeComments;

            return View("SelectedNotices", selectedNotices);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewSummary(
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

            var selectedNotices = await GetSelectedNoticesAsync(selectedNoticeIds);

            if (!IsValidNoticeSelection(selectedNoticeIds, selectedNotices))
            {
                return BadRequest("Invalid safety notice selection.");
            }

            var noticeComments = NormalizeComments(selectedNotices, comments);
            if (noticeComments.Values.Any(comment => comment.Length > 2000))
            {
                return BadRequest("Comments cannot exceed 2000 characters.");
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

            var selectedNotices = await GetSelectedNoticesAsync(selectedNoticeIds);

            if (!IsValidNoticeSelection(selectedNoticeIds, selectedNotices))
            {
                return BadRequest("Invalid safety notice selection.");
            }

            var noticeComments = NormalizeComments(selectedNotices, comments);
            if (noticeComments.Values.Any(comment => comment.Length > 2000))
            {
                return BadRequest("Comments cannot exceed 2000 characters.");
            }

            if (!TryGetCurrentEmployeeId(out var employeeId))
            {
                return Forbid();
            }

            using var transaction =
                await _context.Database.BeginTransactionAsync();

            // Create risk review
            var review = new RiskReview
            {
                ReviewTitle = reviewTitle.Trim(),
                ReviewDate = DateTime.Now,
                EmployeeID = employeeId,
                ReviewStatus = "Saved"
            };

            _context.RiskReviews.Add(review);
            await _context.SaveChangesAsync();

            var findings = selectedNotices
                .Select(notice => new Finding
                {
                    ReviewID = review.ReviewID,
                    NoticeID = notice.NoticeID,
                    FindingDetails = notice.Description,
                    CreatedDate = DateTime.Now
                })
                .ToList();

            _context.Findings.AddRange(findings);
            await _context.SaveChangesAsync();

            foreach (var finding in findings)
            {
                var commentText = noticeComments[finding.NoticeID];
                if (!string.IsNullOrWhiteSpace(commentText))
                {
                    _context.Comments.Add(new Comment
                    {
                        FindingID = finding.FindingID,
                        UserID = employeeId,
                        CommentText = commentText,
                        CommentDate = DateTime.Now
                    });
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
            if (!TryGetCurrentEmployeeId(out var employeeId))
            {
                return Forbid();
            }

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
            if (!TryGetCurrentEmployeeId(out var employeeId))
            {
                return Forbid();
            }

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

        // US15 - Generate a downloadable CSV report for a saved risk review
        [HttpGet]
        public async Task<IActionResult> GenerateReport(int id)
        {
            if (!TryGetCurrentEmployeeId(out var employeeId))
            {
                return Forbid();
            }

            var review = await _context.RiskReviews
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.ReviewID == id
                    && r.EmployeeID == employeeId
                    && r.ReviewStatus == "Saved");

            if (review == null)
            {
                return NotFound();
            }

            var rows = await (
                from finding in _context.Findings.AsNoTracking()
                join notice in _context.SafetyNotices.AsNoTracking()
                    on finding.NoticeID equals notice.NoticeID
                where finding.ReviewID == review.ReviewID
                orderby finding.FindingID
                select new
                {
                    Finding = finding,
                    Notice = notice
                }
            ).ToListAsync();

            var findingIds = rows.Select(row => row.Finding.FindingID).ToList();
            var employeeComments = await _context.Comments
                .AsNoTracking()
                .Where(comment => findingIds.Contains(comment.FindingID)
                    && comment.UserID == employeeId)
                .OrderBy(comment => comment.CommentDate)
                .ToListAsync();

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Risk Review Report");
            csv.AppendLine($"Review Title,{EscapeCsv(review.ReviewTitle)}");
            csv.AppendLine($"Review ID,{review.ReviewID}");
            csv.AppendLine($"Saved Date,{EscapeCsv(review.ReviewDate.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture))}");
            csv.AppendLine($"Status,{EscapeCsv(review.ReviewStatus)}");
            csv.AppendLine($"Finding Count,{rows.Count}");
            csv.AppendLine();
            csv.AppendLine("Finding ID,Notice Title,Device,Manufacturer,Published Date,Recall Type,Finding Details,Employee Analysis");

            foreach (var row in rows)
            {
                var analysis = string.Join(" | ", employeeComments
                    .Where(comment => comment.FindingID == row.Finding.FindingID)
                    .Select(comment => comment.CommentText));

                csv.AppendLine(string.Join(",", new[]
                {
                    row.Finding.FindingID.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    EscapeCsv(row.Notice.Title),
                    EscapeCsv(row.Notice.DeviceName),
                    EscapeCsv(row.Notice.Manufacturer),
                    EscapeCsv(row.Notice.NoticeDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
                    EscapeCsv(row.Notice.RecallType),
                    EscapeCsv(row.Finding.FindingDetails),
                    EscapeCsv(analysis)
                }));
            }

            var fileName = $"risk-review-{review.ReviewID}-report.csv";
            var bytes = System.Text.Encoding.UTF8.GetPreamble()
                .Concat(System.Text.Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        private Task<List<SafetyNotice>> GetSelectedNoticesAsync(int[] selectedNoticeIds)
        {
            return _context.SafetyNotices
                .Where(notice => selectedNoticeIds.Contains(notice.NoticeID) && !notice.IsArchived)
                .ToListAsync();
        }

        private static bool IsValidNoticeSelection(
            int[] selectedNoticeIds,
            IReadOnlyCollection<SafetyNotice> selectedNotices)
        {
            return selectedNotices.Count == selectedNoticeIds.Distinct().Count();
        }

        private static Dictionary<int, string> NormalizeComments(
            IEnumerable<SafetyNotice> selectedNotices,
            Dictionary<int, string>? comments)
        {
            return selectedNotices.ToDictionary(
                notice => notice.NoticeID,
                notice => comments != null
                    && comments.TryGetValue(notice.NoticeID, out var comment)
                    ? comment?.Trim() ?? string.Empty
                    : string.Empty);
        }

        private static string EscapeCsv(string? value)
        {
            var escaped = (value ?? string.Empty).Replace("\"", "\"\"");
            return $"\"{escaped}\"";
        }

        private bool TryGetCurrentEmployeeId(out int employeeId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out employeeId);
        }
    }
}
