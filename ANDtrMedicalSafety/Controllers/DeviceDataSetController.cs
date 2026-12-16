using System.Globalization;
using System.Text;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    // Lets administrators import, export, archive, and check the notice data set.
    [Authorize]
    [RequireFunction(AppFunctions.DeviceDataSet)]
    public class DeviceDataSetController : Controller
    {
        private const long MaxImportBytes = 2 * 1024 * 1024;
        private const int MaxImportRows = 1000;

        private static readonly string[] RequiredColumns =
        {
            "Title", "Description", "DeviceName", "Manufacturer", "NoticeDate", "RecallType"
        };

        private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy" };

        private readonly ApplicationDbContext _context;

        public DeviceDataSetController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- Overview, search and filter ----------

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm, string? recallType, string? manufacturer, string? status)
        {
            status = NormalizeStatus(status);

            var query = _context.SafetyNotices.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var search = searchTerm.Trim().ToLower();
                query = query.Where(n =>
                    n.Title.ToLower().Contains(search) ||
                    n.DeviceName.ToLower().Contains(search) ||
                    n.Manufacturer.ToLower().Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(recallType))
            {
                query = query.Where(n => n.RecallType == recallType);
            }

            if (!string.IsNullOrWhiteSpace(manufacturer))
            {
                query = query.Where(n => n.Manufacturer == manufacturer);
            }

            if (status == "active")
            {
                query = query.Where(n => !n.IsArchived);
            }
            else if (status == "archived")
            {
                query = query.Where(n => n.IsArchived);
            }

            var notices = await query
                .OrderByDescending(n => n.NoticeDate)
                .ThenBy(n => n.Title)
                .ToListAsync();

            // Whole-data-set statistics (not affected by the filters above).
            var summary = await _context.SafetyNotices.AsNoTracking()
                .Select(n => new
                {
                    n.Title,
                    n.Description,
                    n.DeviceName,
                    n.Manufacturer,
                    n.RecallType,
                    n.NoticeDate,
                    n.IsArchived
                })
                .ToListAsync();

            var incomplete = summary.Count(n =>
                string.IsNullOrWhiteSpace(n.Title) ||
                string.IsNullOrWhiteSpace(n.Description) ||
                string.IsNullOrWhiteSpace(n.DeviceName) ||
                string.IsNullOrWhiteSpace(n.Manufacturer) ||
                string.IsNullOrWhiteSpace(n.RecallType));

            var duplicates = summary
                .GroupBy(n => NoticeRules.DuplicateKey(n.Title ?? "", n.DeviceName ?? "", n.NoticeDate))
                .Where(g => g.Count() > 1)
                .Sum(g => g.Count());

            var model = new DataSetIndexViewModel
            {
                Notices = notices,
                SearchTerm = searchTerm,
                RecallType = recallType,
                Manufacturer = manufacturer,
                Status = status,
                Manufacturers = summary
                    .Select(n => n.Manufacturer)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .OrderBy(m => m)
                    .ToList(),
                TotalCount = summary.Count,
                ActiveCount = summary.Count(n => !n.IsArchived),
                ArchivedCount = summary.Count(n => n.IsArchived),
                IncompleteCount = incomplete,
                DuplicateCount = duplicates
            };

            return View(model);
        }

        // ---------- Archive / restore (bulk) ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkAction(
            int[]? selectedIds, string action,
            string? searchTerm, string? recallType, string? manufacturer, string? status)
        {
            var returnRoute = new { searchTerm, recallType, manufacturer, status };

            if (selectedIds == null || selectedIds.Length == 0)
            {
                TempData["ErrorMessage"] = "Select at least one notice first.";
                return RedirectToAction(nameof(Index), returnRoute);
            }

            if (action != "archive" && action != "restore")
            {
                return BadRequest("Unknown action.");
            }

            var archive = action == "archive";

            var notices = await _context.SafetyNotices
                .Where(n => selectedIds.Contains(n.NoticeID))
                .ToListAsync();

            foreach (var notice in notices)
            {
                notice.IsArchived = archive;
                notice.LastModified = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = archive
                ? $"{notices.Count} notice(s) archived. They are hidden from new risk reviews."
                : $"{notices.Count} notice(s) restored and available to employees again.";

            return RedirectToAction(nameof(Index), returnRoute);
        }

        // ---------- Export ----------

        [HttpGet]
        public async Task<IActionResult> Export(string? status)
        {
            status = NormalizeStatus(status);

            var query = _context.SafetyNotices.AsNoTracking().AsQueryable();
            if (status == "active")
            {
                query = query.Where(n => !n.IsArchived);
            }
            else if (status == "archived")
            {
                query = query.Where(n => n.IsArchived);
            }

            var notices = await query.OrderByDescending(n => n.NoticeDate).ToListAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Title,Description,DeviceName,Manufacturer,NoticeDate,RecallType,Status");

            foreach (var notice in notices)
            {
                csv.AppendLine(string.Join(",",
                    CsvParser.Escape(notice.Title),
                    CsvParser.Escape(notice.Description),
                    CsvParser.Escape(notice.DeviceName),
                    CsvParser.Escape(notice.Manufacturer),
                    notice.NoticeDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    CsvParser.Escape(notice.RecallType),
                    notice.IsArchived ? "Archived" : "Published"));
            }

            var bytes = new UTF8Encoding(true).GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();

            return File(bytes, "text/csv", $"safety-notices-{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        // ---------- Import ----------

        [HttpGet]
        public IActionResult Template()
        {
            var csv = string.Join(Environment.NewLine,
                "Title,Description,DeviceName,Manufacturer,NoticeDate,RecallType",
                "Example notice title,\"Short description, source link\",Example device,Example manufacturer,2026-01-31,Class II Recall");

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", "safety-notice-import-template.csv");
        }

        [HttpGet]
        public IActionResult Import()
        {
            return View(new ImportResultViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import(IFormFile? csvFile)
        {
            var result = new ImportResultViewModel();

            if (csvFile == null || csvFile.Length == 0)
            {
                result.Errors.Add("Choose a CSV file to import.");
                return View(result);
            }

            if (csvFile.Length > MaxImportBytes)
            {
                result.Errors.Add("The file is larger than 2 MB.");
                return View(result);
            }

            if (!string.Equals(Path.GetExtension(csvFile.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
            {
                result.Errors.Add("Only .csv files can be imported.");
                return View(result);
            }

            List<string[]> rows;
            using (var reader = new StreamReader(csvFile.OpenReadStream(), Encoding.UTF8, true))
            {
                rows = CsvParser.Parse(reader);
            }

            if (rows.Count == 0)
            {
                result.Errors.Add("The file is empty.");
                return View(result);
            }

            var columnIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < rows[0].Length; i++)
            {
                columnIndex.TryAdd(rows[0][i].Trim(), i);
            }

            var missing = RequiredColumns.Where(c => !columnIndex.ContainsKey(c)).ToList();
            if (missing.Count > 0)
            {
                result.Errors.Add("Missing column(s): " + string.Join(", ", missing) +
                    ". Download the template to see the expected header row.");
                return View(result);
            }

            if (rows.Count - 1 > MaxImportRows)
            {
                result.Errors.Add($"A file can contain at most {MaxImportRows} notices.");
                return View(result);
            }

            var existing = await _context.SafetyNotices.AsNoTracking()
                .Select(n => new { n.Title, n.DeviceName, n.NoticeDate })
                .ToListAsync();

            var knownKeys = existing
                .Select(n => NoticeRules.DuplicateKey(n.Title, n.DeviceName, n.NoticeDate))
                .ToHashSet();

            var toAdd = new List<SafetyNotice>();
            var skipped = 0;

            for (var i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowNumber = i + 1;

                string Cell(string column) =>
                    columnIndex[column] < row.Length ? row[columnIndex[column]].Trim() : string.Empty;

                var title = Cell("Title");
                var description = Cell("Description");
                var deviceName = Cell("DeviceName");
                var manufacturer = Cell("Manufacturer");
                var dateText = Cell("NoticeDate");
                var recallText = Cell("RecallType");

                var rowErrors = new List<string>();

                if (title.Length == 0)
                {
                    rowErrors.Add("Title is required");
                }
                if (description.Length == 0)
                {
                    rowErrors.Add("Description is required");
                }
                if (deviceName.Length == 0)
                {
                    rowErrors.Add("DeviceName is required");
                }
                if (manufacturer.Length == 0)
                {
                    rowErrors.Add("Manufacturer is required");
                }

                if (title.Length > NoticeRules.TitleMax)
                {
                    rowErrors.Add($"Title is longer than {NoticeRules.TitleMax} characters");
                }
                if (description.Length > NoticeRules.DescriptionMax)
                {
                    rowErrors.Add($"Description is longer than {NoticeRules.DescriptionMax} characters");
                }
                if (deviceName.Length > NoticeRules.DeviceNameMax)
                {
                    rowErrors.Add($"DeviceName is longer than {NoticeRules.DeviceNameMax} characters");
                }
                if (manufacturer.Length > NoticeRules.ManufacturerMax)
                {
                    rowErrors.Add($"Manufacturer is longer than {NoticeRules.ManufacturerMax} characters");
                }

                var recallType = NoticeRules.NormalizeRecallType(recallText);
                if (recallType == null)
                {
                    rowErrors.Add("RecallType must be one of: " + string.Join(", ", NoticeRules.RecallTypes));
                }

                if (!DateTime.TryParseExact(dateText, DateFormats, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var noticeDate))
                {
                    rowErrors.Add("NoticeDate must look like 2026-01-31 or 31/01/2026");
                }
                else if (noticeDate.Date > DateTime.Today)
                {
                    rowErrors.Add("NoticeDate cannot be in the future");
                }

                if (rowErrors.Count > 0)
                {
                    result.Errors.Add($"Row {rowNumber}: " + string.Join("; ", rowErrors) + ".");
                    continue;
                }

                var key = NoticeRules.DuplicateKey(title, deviceName, noticeDate.Date);
                if (!knownKeys.Add(key))
                {
                    skipped++;
                    continue;
                }

                toAdd.Add(new SafetyNotice
                {
                    Title = title,
                    Description = description,
                    DeviceName = deviceName,
                    Manufacturer = manufacturer,
                    NoticeDate = noticeDate.Date,
                    RecallType = recallType!,
                    IsArchived = false,
                    LastModified = DateTime.UtcNow
                });
            }

            // All-or-nothing: one bad row stops the import so the data set is never half-updated.
            if (result.Errors.Count > 0)
            {
                result.Errors.Insert(0, "Nothing was imported. Fix the rows below and upload the file again.");
                return View(result);
            }

            _context.SafetyNotices.AddRange(toAdd);
            await _context.SaveChangesAsync();

            result.Completed = true;
            result.ImportedCount = toAdd.Count;
            result.SkippedDuplicateCount = skipped;
            return View(result);
        }

        private static string NormalizeStatus(string? status) =>
            status == "active" || status == "archived" ? status : "all";
    }
}
