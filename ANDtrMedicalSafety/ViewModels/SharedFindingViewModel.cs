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

        public List<SharedFindingCommentViewModel> EmployeeComments { get; set; } = new();
    }

    public class SharedFindingCommentViewModel
    {
        public string EmployeeName { get; set; } = string.Empty;

        public string CommentText { get; set; } = string.Empty;

        public DateTime CommentDate { get; set; }
    }
}
