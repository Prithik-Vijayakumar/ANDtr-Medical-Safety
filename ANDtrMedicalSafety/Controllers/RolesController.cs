using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    // US4 - As an Admin I want to control user access to functions, so each user
    // only sees the functions that are suitable for their role.
    [Authorize]
    [RequireFunction(AppFunctions.RoleManagement)]
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RolesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? roleId)
        {
            var model = await BuildModelAsync(roleId);
            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(int roleId, string[]? selectedFunctions)
        {
            var role = await _context.Roles.FindAsync(roleId);
            if (role == null)
            {
                return NotFound();
            }

            // Only accept keys that exist in the catalogue; ignore anything else.
            var requested = new HashSet<string>(
                selectedFunctions ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            var wanted = AppFunctions.All
                .Where(f => requested.Contains(f.Key))
                .Select(f => f.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // The Administrator can never lose the core administration functions.
            if (role.RoleName == AppFunctions.AdministratorRole)
            {
                foreach (var locked in AppFunctions.All.Where(f => f.AdminLocked))
                {
                    wanted.Add(locked.Key);
                }
            }

            var existing = await _context.RolePermissions
                .Where(p => p.RoleID == roleId)
                .ToListAsync();

            var toRemove = existing.Where(p => !wanted.Contains(p.FunctionKey)).ToList();
            _context.RolePermissions.RemoveRange(toRemove);

            var existingKeys = existing.Select(p => p.FunctionKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var key in wanted.Where(key => !existingKeys.Contains(key)))
            {
                _context.RolePermissions.Add(new RolePermission
                {
                    RoleID = roleId,
                    FunctionKey = key
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Access for the '{role.RoleName}' role was updated.";
            return RedirectToAction(nameof(Index), new { roleId });
        }

        private async Task<RolePermissionsViewModel?> BuildModelAsync(int? roleId)
        {
            var roles = await _context.Roles.AsNoTracking().OrderBy(r => r.RoleID).ToListAsync();
            if (roles.Count == 0)
            {
                return null;
            }

            var selected = roleId.HasValue
                ? roles.FirstOrDefault(r => r.RoleID == roleId.Value)
                : roles[0];

            if (selected == null)
            {
                return null;
            }

            var userCounts = await _context.Users.AsNoTracking()
                .GroupBy(u => u.RoleID)
                .Select(g => new { RoleID = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RoleID, x => x.Count);

            var permissions = await _context.RolePermissions.AsNoTracking().ToListAsync();

            var granted = permissions
                .Where(p => p.RoleID == selected.RoleID)
                .Select(p => p.FunctionKey)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var isAdminRole = selected.RoleName == AppFunctions.AdministratorRole;

            return new RolePermissionsViewModel
            {
                SelectedRoleId = selected.RoleID,
                SelectedRoleName = selected.RoleName,
                Roles = roles.Select(r => new RoleSummaryViewModel
                {
                    RoleID = r.RoleID,
                    RoleName = r.RoleName,
                    UserCount = userCounts.TryGetValue(r.RoleID, out var count) ? count : 0,
                    FunctionCount = permissions.Count(p => p.RoleID == r.RoleID)
                }).ToList(),
                Functions = AppFunctions.All.Select(f => new FunctionAccessItem
                {
                    Key = f.Key,
                    DisplayName = f.DisplayName,
                    Description = f.Description,
                    Category = f.Category,
                    IsLocked = isAdminRole && f.AdminLocked,
                    IsGranted = granted.Contains(f.Key) || (isAdminRole && f.AdminLocked)
                }).ToList()
            };
        }
    }
}
