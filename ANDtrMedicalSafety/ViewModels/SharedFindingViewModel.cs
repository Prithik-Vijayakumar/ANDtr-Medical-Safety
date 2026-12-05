namespace ANDtrMedicalSafety.ViewModels
{
    public class SharedFindingViewModel
    {
        public int FindingID { get; set; }

        public string NoticeTitle { get; set; }
            = string.Empty;

        public string DeviceName { get; set; }
            = string.Empty;

        public string Manufacturer { get; set; }
            = string.Empty;

        public string FindingDetails { get; set; }
            = string.Empty;

        public DateTime SharedDate { get; set; }
    }
}