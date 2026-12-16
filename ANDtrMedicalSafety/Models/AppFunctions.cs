namespace ANDtrMedicalSafety.Models
{
    public sealed record AppFunction(
        string Key,
        string DisplayName,
        string Description,
        string Category,
        string[] DefaultRoles,
        bool AdminLocked = false);

    /// <summary>
    /// Catalogue of every function an administrator can switch on or off per role (US4).
    /// "AdminLocked" functions can never be removed from the Administrator role,
    /// so an administrator cannot lock themselves out.
    /// </summary>
    public static class AppFunctions
    {
        public const string AdministratorRole = "Administrator";

        // Administration
        public const string UserManagement = "UserManagement";
        public const string RoleManagement = "RoleManagement";
        public const string DeviceDataSet = "DeviceDataSet";
        public const string SafetyNotices = "SafetyNotices";

        // Employee work
        public const string RiskReviews = "RiskReviews";
        public const string CustomerFeedback = "CustomerFeedback";
        public const string ReportsAndSharing = "ReportsAndSharing";

        // Customer work
        public const string SharedFindings = "SharedFindings";
        public const string EmployeeComments = "EmployeeComments";
        public const string CommentOnFindings = "CommentOnFindings";

        public static readonly IReadOnlyList<AppFunction> All = new List<AppFunction>
        {
            new(UserManagement, "User Management",
                "Create, edit and deactivate user accounts.",
                "Administration", new[] { AdministratorRole }, AdminLocked: true),
            new(RoleManagement, "Role & Permission Management",
                "Control which functions each role can use.",
                "Administration", new[] { AdministratorRole }, AdminLocked: true),
            new(DeviceDataSet, "Medical Device Data Set",
                "Import, export, archive and quality-check the safety and recall data set.",
                "Administration", new[] { AdministratorRole }, AdminLocked: true),
            new(SafetyNotices, "Safety Notice Management",
                "Add, update and remove individual safety notices.",
                "Administration", new[] { AdministratorRole }, AdminLocked: true),

            new(RiskReviews, "Risk Reviews",
                "Start new risk reviews and open saved reviews.",
                "Employee work", new[] { "Employee" }),
            new(CustomerFeedback, "Customer Feedback",
                "Read comments that customers left on shared findings.",
                "Employee work", new[] { "Employee" }),
            new(ReportsAndSharing, "Reports & Sharing",
                "Generate reports and share findings with customers.",
                "Employee work", new[] { "Employee" }),

            new(SharedFindings, "Shared Findings",
                "View findings an employee has shared with the customer.",
                "Customer work", new[] { "Customer" }),
            new(EmployeeComments, "Employee Comments",
                "Read employee comments on shared findings.",
                "Customer work", new[] { "Customer" }),
            new(CommentOnFindings, "Comment on Findings",
                "Reply to shared findings with comments.",
                "Customer work", new[] { "Customer" }),
        };

        public static AppFunction? Find(string key) =>
            All.FirstOrDefault(f => string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase));
    }
}
