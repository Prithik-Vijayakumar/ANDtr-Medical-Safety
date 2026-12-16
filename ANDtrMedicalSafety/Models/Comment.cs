namespace ANDtrMedicalSafety.Models
{
    public class Comment
    {
        public int CommentID { get; set; }

        public int FindingID { get; set; }

        public int UserID { get; set; }

        public string CommentText { get; set; } = string.Empty;

        public DateTime CommentDate { get; set; }
    }
}