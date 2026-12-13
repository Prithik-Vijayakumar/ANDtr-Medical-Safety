namespace ANDtrMedicalSafety.ViewModels
{
    public class CustomerCommentViewModel
    {
        public int CommentID { get; set; }

        public int FindingID { get; set; }

        public int ReviewID { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string ReviewTitle { get; set; } = string.Empty;

        public string FindingDetails { get; set; } = string.Empty;

        public string CommentText { get; set; } = string.Empty;

        public DateTime CommentDate { get; set; }
    }
}