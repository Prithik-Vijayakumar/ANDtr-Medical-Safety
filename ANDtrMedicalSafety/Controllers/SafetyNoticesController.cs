using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    // US6 - As an Admin I want to add, update and remove safety notices to ensure
    // information for staff is correct and relevant.
    [Authorize]
    [RequireFunction(AppFunctions.SafetyNotices)]
    public class SafetyNoticesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SafetyNoticesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            ViewData["CurrentFilter"] = searchTerm;

            var query = _context.SafetyNotices.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var search = searchTerm.Trim().ToLower();
                query = query.Where(n =>
                    n.Title.ToLower().Contains(search) ||
                    n.DeviceName.ToLower().Contains(search) ||
                    n.Manufacturer.ToLower().Contains(search));
            }

            var notices = await query
                .OrderByDescending(n => n.NoticeDate)
                .ThenBy(n => n.Title)
                .ToListAsync();

            return View(notices);
        }

        // ---------- Add ----------

        [HttpGet]
        public IActionResult Create()
        {
            return View(new SafetyNoticeFormViewModel { NoticeDate = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SafetyNoticeFormViewModel model)
        {
            await ValidateNoticeAsync(model, null);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var notice = new SafetyNotice { LastModified = DateTime.UtcNow };
            Apply(model, notice);

            _context.SafetyNotices.Add(notice);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Safety notice '{notice.Title}' was added.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Update ----------

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var notice = await _context.SafetyNotices.AsNoTracking()
                .FirstOrDefaultAsync(n => n.NoticeID == id);

            if (notice == null)
            {
                return NotFound();
            }

            return View(new SafetyNoticeFormViewModel
            {
                NoticeID = notice.NoticeID,
                Title = notice.Title,
                Description = notice.Description,
                DeviceName = notice.DeviceName,
                Manufacturer = notice.Manufacturer,
                NoticeDate = notice.NoticeDate,
                RecallType = notice.RecallType,
                IsArchived = notice.IsArchived
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SafetyNoticeFormViewModel model)
        {
            if (id != model.NoticeID)
            {
                return BadRequest();
            }

            var notice = await _context.SafetyNotices.FindAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            await ValidateNoticeAsync(model, id);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            Apply(model, notice);
            notice.LastModified = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Safety notice '{notice.Title}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Remove ----------

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var notice = await _context.SafetyNotices.AsNoTracking()
                .FirstOrDefaultAsync(n => n.NoticeID == id);

            if (notice == null)
            {
                return NotFound();
            }

            return View(new SafetyNoticeDeleteViewModel
            {
                Notice = notice,
                FindingCount = await _context.Findings.CountAsync(f => f.NoticeID == id)
            });
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var notice = await _context.SafetyNotices.FindAsync(id);
            if (notice == null)
            {
                return NotFound();
            }

            // A notice that employees already used in a risk review must stay,
            // otherwise those findings and customer comments would break.
            var findingCount = await _context.Findings.CountAsync(f => f.NoticeID == id);
            if (findingCount > 0)
            {
                TempData["ErrorMessage"] =
                    $"'{notice.Title}' is used in {findingCount} risk-review finding(s) and cannot be deleted. " +
                    "Archive it in the Device Data Set instead.";
                return RedirectToAction(nameof(Index));
            }

            _context.SafetyNotices.Remove(notice);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Safety notice '{notice.Title}' was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Helpers ----------

        private async Task ValidateNoticeAsync(SafetyNoticeFormViewModel model, int? excludeId)
        {
            if (model.NoticeDate.HasValue && model.NoticeDate.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.NoticeDate), "The notice date cannot be in the future.");
            }

            if (!string.IsNullOrWhiteSpace(model.RecallType) &&
                NoticeRules.NormalizeRecallType(model.RecallType) == null)
            {
                ModelState.AddModelError(nameof(model.RecallType), "Select a valid recall type.");
            }

            if (model.NoticeDate.HasValue &&
                !string.IsNullOrWhiteSpace(model.Title) &&
                !string.IsNullOrWhiteSpace(model.DeviceName))
            {
                var title = model.Title.Trim().ToLower();
                var device = model.DeviceName.Trim().ToLower();
                var date = model.NoticeDate.Value.Date;

                var duplicate = await _context.SafetyNotices.AnyAsync(n =>
                    n.NoticeID != (excludeId ?? 0) &&
                    n.Title.ToLower() == title &&
                    n.DeviceName.ToLower() == device &&
                    n.NoticeDate.Date == date);

                if (duplicate)
                {
                    ModelState.AddModelError(string.Empty,
                        "A notice with the same title, device and date already exists.");
                }
            }
        }

        private static void Apply(SafetyNoticeFormViewModel model, SafetyNotice notice)
        {
            notice.Title = model.Title.Trim();
            notice.Description = model.Description.Trim();
            notice.DeviceName = model.DeviceName.Trim();
            notice.Manufacturer = model.Manufacturer.Trim();
            notice.NoticeDate = model.NoticeDate!.Value.Date;
            notice.RecallType = NoticeRules.NormalizeRecallType(model.RecallType) ?? model.RecallType.Trim();
            notice.IsArchived = model.IsArchived;
        }
    }
}
