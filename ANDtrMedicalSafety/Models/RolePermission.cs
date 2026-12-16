namespace ANDtrMedicalSafety.Models
{
    /// <summary>
    /// One row = "this role may use this function". No row = no access.
    /// </summary>
    public class RolePermission
    {
        public int RolePermissionID { get; set; }

        public int RoleID { get; set; }

        public string FunctionKey { get; set; } = string.Empty;
    }
}
