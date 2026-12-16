using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;

namespace ANDtrMedicalSafety.Services
{
    public static class PermissionSeeder
    {
        /// <summary>
        /// First run: give every role its default functions.
        /// Every run: make sure the Administrator keeps the locked administration functions.
        /// Functions an administrator later switched off are NOT re-added on restart.
        /// </summary>
        public static void Seed(ApplicationDbContext context)
        {
            var roles = context.Roles.ToList();

            if (!context.RolePermissions.Any())
            {
                foreach (var function in AppFunctions.All)
                {
                    foreach (var roleName in function.DefaultRoles)
                    {
                        var role = roles.FirstOrDefault(r => r.RoleName == roleName);
                        if (role != null)
                        {
                            context.RolePermissions.Add(new RolePermission
                            {
                                RoleID = role.RoleID,
                                FunctionKey = function.Key
                            });
                        }
                    }
                }

                context.SaveChanges();
            }

            var adminRole = roles.FirstOrDefault(r => r.RoleName == AppFunctions.AdministratorRole);
            if (adminRole == null)
            {
                return;
            }

            var adminKeys = context.RolePermissions
                .Where(p => p.RoleID == adminRole.RoleID)
                .Select(p => p.FunctionKey)
                .ToList();

            foreach (var locked in AppFunctions.All.Where(f => f.AdminLocked && !adminKeys.Contains(f.Key)))
            {
                context.RolePermissions.Add(new RolePermission
                {
                    RoleID = adminRole.RoleID,
                    FunctionKey = locked.Key
                });
            }

            context.SaveChanges();
        }
    }
}
