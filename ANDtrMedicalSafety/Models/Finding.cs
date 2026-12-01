namespace ANDtrMedicalSafety.Models
{
    public class Finding
    {
        public int FindingID { get; set; }

        public int ReviewID { get; set; }

        public int NoticeID { get; set; }

        public string FindingDetails { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }
    }
}