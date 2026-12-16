namespace ANDtrMedicalSafety.Models
{
    public class SafetyNotice
    {
        public int NoticeID { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string DeviceName { get; set; } = string.Empty;

        public string Manufacturer { get; set; } = string.Empty;

        public DateTime NoticeDate { get; set; }

        public string RecallType { get; set; } = string.Empty;

        // NEW (US5/US6): archived notices stay in the database for historical
        // findings but are no longer offered to employees for new risk reviews.
        public bool IsArchived { get; set; }

        // NEW: set whenever an administrator adds or changes the notice.
        public DateTime? LastModified { get; set; }
    }
}
