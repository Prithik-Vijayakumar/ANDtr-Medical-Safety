using System.Security.Claims;
using ANDtrMedicalSafety.Data;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Services
{
    public interface IPermissionService
    {
        Task<HashSet<string>> GetAllowedFunctionsAsync(ClaimsPrincipal user);

        Task<bool> HasAccessAsync(ClaimsPrincipal user, string functionKey);
    }

    /// <summary>
    /// Reads the role's permissions from the database (once per request) so a change
    /// made by an administrator takes effect on the very next page load.
    /// </summary>
    public class PermissionService : IPermissionService
    {
        private readonly ApplicationDbContext _context;
        private HashSet<string>? _cache;
        private string? _cachedRole;

        public PermissionService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<HashSet<string>> GetAllowedFunctionsAsync(ClaimsPrincipal user)
        {
            var roleName = user.FindFirst(ClaimTypes.Role)?.Value;

            if (user.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(roleName))
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            if (_cache != null && _cachedRole == roleName)
            {
                return _cache;
            }

            var keys = await (
                from permission in _context.RolePermissions.AsNoTracking()
                join role in _context.Roles.AsNoTracking()
                    on permission.RoleID equals role.RoleID
                where role.RoleName == roleName
                select permission.FunctionKey).ToListAsync();

            _cache = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
            _cachedRole = roleName;
            return _cache;
        }

        public async Task<bool> HasAccessAsync(ClaimsPrincipal user, string functionKey)
        {
            var allowed = await GetAllowedFunctionsAsync(user);
            return allowed.Contains(functionKey);
        }
    }
}
