namespace ANDtrMedicalSafety.ViewModels
{
    public class RiskReviewReportViewModel
    {
        public int ReviewID { get; set; }

        public string ReviewTitle { get; set; } = string.Empty;

        public DateTime ReviewDate { get; set; }

        public string ReviewStatus { get; set; } = string.Empty;

        public List<ReportFindingViewModel> Findings { get; set; }
            = new List<ReportFindingViewModel>();
    }

    public class ReportFindingViewModel
    {
        public int FindingID { get; set; }

        public string NoticeTitle { get; set; } = string.Empty;

        public string DeviceName { get; set; } = string.Empty;

        public string Manufacturer { get; set; } = string.Empty;

        public string FindingDetails { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }
    }
}