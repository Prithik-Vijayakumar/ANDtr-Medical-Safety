namespace ANDtrMedicalSafety.Models
{
    public class RiskReview
    {
        public int ReviewID { get; set; }

        public string ReviewTitle { get; set; } = string.Empty;

        public DateTime ReviewDate { get; set; }

        public int EmployeeID { get; set; }

        public string ReviewStatus { get; set; } = string.Empty;
    }
}