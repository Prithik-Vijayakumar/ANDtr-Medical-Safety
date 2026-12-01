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
    }
}