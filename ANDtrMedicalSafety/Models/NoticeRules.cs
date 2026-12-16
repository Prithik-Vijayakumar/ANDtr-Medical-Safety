namespace ANDtrMedicalSafety.Models
{
    /// <summary>Validation rules shared by the notice form (US6) and the CSV import (US5).</summary>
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

        /// <summary>Returns the canonical recall type, or null if the text is not a known type.</summary>
        public static string? NormalizeRecallType(string? value) =>
            RecallTypes.FirstOrDefault(type =>
                string.Equals(type, value?.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>Two notices with the same key are treated as duplicates.</summary>
        public static string DuplicateKey(string title, string deviceName, DateTime noticeDate) =>
            $"{title.Trim().ToLowerInvariant()}|{deviceName.Trim().ToLowerInvariant()}|{noticeDate:yyyyMMdd}";
    }
}
