using ANDtrMedicalSafety.Models;

namespace ANDtrMedicalSafety.ViewModels
{
    public class ShareFindingsViewModel
    {
        public int ReviewID { get; set; }

        public string ReviewTitle { get; set; } = string.Empty;

        public int CustomerID { get; set; }

        public List<int> SelectedFindingIds { get; set; } = new();

        public List<Finding> Findings { get; set; } = new();

        public List<User> Customers { get; set; } = new();

        public List<SafetyNotice> Notices { get; set; } = new();
    }
}