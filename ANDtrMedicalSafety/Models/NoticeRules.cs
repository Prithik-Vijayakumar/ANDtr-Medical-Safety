namespace ANDtrMedicalSafety.Models
{
    // Shared rules keep notice entry and CSV imports consistent.
    public static class NoticeRules
    {
        public const int TitleMax = 200;
        public const int DescriptionMax = 4000;
        public const int DeviceNameMax = 200;
        public const int ManufacturerMax = 150;

        public static readonly string[] RecallTypes =
        {
            "Class I Recall",
            "Class II Recall",
            "Class III Recall",
            "Safety Notice",
            "Correction"
        };

        // Return the standard spelling for a supported recall type.
        public static string? NormalizeRecallType(string? value) =>
            RecallTypes.FirstOrDefault(type =>
                string.Equals(type, value?.Trim(), StringComparison.OrdinalIgnoreCase));

        // The title, device, and date together identify duplicate notices.
        public static string DuplicateKey(string title, string deviceName, DateTime noticeDate) =>
            $"{title.Trim().ToLowerInvariant()}|{deviceName.Trim().ToLowerInvariant()}|{noticeDate:yyyyMMdd}";
    }
}
