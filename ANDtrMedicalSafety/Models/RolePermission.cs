namespace ANDtrMedicalSafety.Models
{
    // Each row grants a role access to one application function.

    public class RolePermission
    {
        public int RolePermissionID { get; set; }

        public int RoleID { get; set; }

        public string FunctionKey { get; set; } = string.Empty;
    }
}
