using ANDtrMedicalSafety.Models;

namespace ANDtrMedicalSafety.ViewModels
{
    public class DataSetIndexViewModel
    {
        public List<SafetyNotice> Notices { get; set; } = new();

        public string? SearchTerm { get; set; }

        public string? RecallType { get; set; }

        public string? Manufacturer { get; set; }

        // One of: all, active, or archived.
        public string Status { get; set; } = "all";

        public List<string> Manufacturers { get; set; } = new();

        public int TotalCount { get; set; }

        public int ActiveCount { get; set; }

        public int ArchivedCount { get; set; }

        // Notices with a blank required field.
        public int IncompleteCount { get; set; }

        // Notices that share a title, device, and date with another notice.
        public int DuplicateCount { get; set; }
    }

    public class ImportResultViewModel
    {
        public bool Completed { get; set; }

        public int ImportedCount { get; set; }

        public int SkippedDuplicateCount { get; set; }

        public List<string> Errors { get; set; } = new();
    }
}
