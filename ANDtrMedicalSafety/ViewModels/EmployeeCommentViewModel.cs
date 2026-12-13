namespace ANDtrMedicalSafety.ViewModels
{
    public class EmployeeCommentViewModel
    {
        public int CommentID { get; set; }

        public int FindingID { get; set; }

        public string FindingDetails { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string CommentText { get; set; } = string.Empty;

        public DateTime CommentDate { get; set; }
    }
}