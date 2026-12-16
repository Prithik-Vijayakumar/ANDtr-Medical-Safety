using System.ComponentModel.DataAnnotations;
using ANDtrMedicalSafety.Models;

namespace ANDtrMedicalSafety.ViewModels
{
    public class SafetyNoticeFormViewModel
    {
        public int NoticeID { get; set; }

        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(NoticeRules.TitleMax)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a description.")]
        [StringLength(NoticeRules.DescriptionMax)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the device name.")]
        [Display(Name = "Device name")]
        [StringLength(NoticeRules.DeviceNameMax)]
        public string DeviceName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the manufacturer.")]
        [StringLength(NoticeRules.ManufacturerMax)]
        public string Manufacturer { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the notice date.")]
        [Display(Name = "Notice date")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? NoticeDate { get; set; }

        [Required(ErrorMessage = "Select a recall type.")]
        [Display(Name = "Recall type")]
        public string RecallType { get; set; } = string.Empty;

        [Display(Name = "Archived (hide from new risk reviews)")]
        public bool IsArchived { get; set; }
    }

    public class SafetyNoticeDeleteViewModel
    {
        public SafetyNotice Notice { get; set; } = new();

        /// <summary>How many risk-review findings already use this notice.</summary>
        public int FindingCount { get; set; }
    }
}
