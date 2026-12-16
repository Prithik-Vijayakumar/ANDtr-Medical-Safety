namespace ANDtrMedicalSafety.ViewModels
{
    public class RolePermissionsViewModel
    {
        public List<RoleSummaryViewModel> Roles { get; set; } = new();

        public int SelectedRoleId { get; set; }

        public string SelectedRoleName { get; set; } = string.Empty;

        public List<FunctionAccessItem> Functions { get; set; } = new();
    }

    public class RoleSummaryViewModel
    {
        public int RoleID { get; set; }

        public string RoleName { get; set; } = string.Empty;

        public int UserCount { get; set; }

        public int FunctionCount { get; set; }
    }

    public class FunctionAccessItem
    {
        public string Key { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public bool IsGranted { get; set; }

        /// <summary>True when the function cannot be removed (Administrator's core functions).</summary>
        public bool IsLocked { get; set; }
    }
}
