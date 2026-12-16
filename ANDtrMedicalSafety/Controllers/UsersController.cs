using ANDtrMedicalSafety.Services;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using System.ComponentModel.DataAnnotations;
using ANDtrMedicalSafety.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    [Authorize]
    [RequireFunction(AppFunctions.UserManagement)]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            ViewData["CurrentFilter"] = searchTerm;

            var usersQuery = from u in _context.Users
                             join r in _context.Roles on u.RoleID equals r.RoleID
                             select new UserListItemViewModel
                             {
                                 UserID = u.UserID,
                                 FullName = u.FullName,
                                 Email = u.Email,
                                 RoleName = r.RoleName,
                                 IsActive = u.IsActive
                             };

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var search = searchTerm.Trim().ToLower();
                usersQuery = usersQuery.Where(user =>
                    user.FullName.ToLower().Contains(search) ||
                    user.Email.ToLower().Contains(search) ||
                    user.RoleName.ToLower().Contains(search));
            }

            var users = await usersQuery
                .OrderBy(user => user.UserID)
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var roles = await _context.Roles.ToListAsync();
            ViewBag.Roles = new SelectList(
                roles,
                nameof(Role.RoleID),
                nameof(Role.RoleName));

            return View(new User());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User user, string plainPassword)
        {
            ModelState.Remove("PasswordHash");

            if (string.IsNullOrWhiteSpace(plainPassword) || plainPassword.Length < 6)
            {
                ModelState.AddModelError(
                    "plainPassword",
                    "Password must be at least 6 characters long.");
            }

            if (user.RoleID <= 0 || !await _context.Roles.AnyAsync(role => role.RoleID == user.RoleID))
            {
                ModelState.AddModelError("RoleID", "Please select a valid role.");
            }

            var normalizedEmail = (user.Email ?? string.Empty).Trim();
            if (!new EmailAddressAttribute().IsValid(normalizedEmail))
            {
                ModelState.AddModelError("Email", "Enter a valid email address.");
            }
            var emailExists = await _context.Users.AnyAsync(existingUser =>
                existingUser.Email.ToLower() == normalizedEmail.ToLower());

            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "A user with this email address already exists.");
            }

            if (!ModelState.IsValid)
            {
                var roles = await _context.Roles.ToListAsync();
                ViewBag.Roles = new SelectList(
                    roles,
                    nameof(Role.RoleID),
                    nameof(Role.RoleName),
                    user.RoleID);

                return View(user);
            }

            user.FullName = user.FullName.Trim();
            user.Email = normalizedEmail;
            user.PasswordHash = ApplicationDbContext.HashPassword(plainPassword);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"User '{user.FullName}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _context.Roles.ToListAsync();
            ViewBag.Roles = new SelectList(
                roles,
                nameof(Role.RoleID),
                nameof(Role.RoleName),
                user.RoleID);

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, User updatedUser, string? newPassword)
        {
            if (id != updatedUser.UserID)
            {
                return BadRequest();
            }

            ModelState.Remove("PasswordHash");

            var existingUser = await _context.Users.FindAsync(id);
            if (existingUser == null)
            {
                return NotFound();
            }

            if (updatedUser.RoleID <= 0 || !await _context.Roles.AnyAsync(role => role.RoleID == updatedUser.RoleID))
            {
                ModelState.AddModelError("RoleID", "Please select a valid role.");
            }

            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < 6)
            {
                ModelState.AddModelError("newPassword", "Password must be at least 6 characters long.");
            }

            var normalizedEmail = (updatedUser.Email ?? string.Empty).Trim();
            if (!new EmailAddressAttribute().IsValid(normalizedEmail))
            {
                ModelState.AddModelError("Email", "Enter a valid email address.");
            }
            var duplicateEmail = await _context.Users.AnyAsync(user =>
                user.Email.ToLower() == normalizedEmail.ToLower() && user.UserID != id);

            if (duplicateEmail)
            {
                ModelState.AddModelError(
                    "Email",
                    "Another account already uses this email address.");
            }

            if (!ModelState.IsValid)
            {
                var roles = await _context.Roles.ToListAsync();
                ViewBag.Roles = new SelectList(
                    roles,
                    nameof(Role.RoleID),
                    nameof(Role.RoleName),
                    updatedUser.RoleID);

                return View(updatedUser);
            }

            existingUser.FullName = updatedUser.FullName.Trim();
            existingUser.Email = normalizedEmail;
            existingUser.RoleID = updatedUser.RoleID;

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                existingUser.PasswordHash = ApplicationDbContext.HashPassword(newPassword);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"User '{existingUser.FullName}' updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user.IsActive && currentUserId == user.UserID.ToString())
            {
                TempData["ErrorMessage"] = "You cannot deactivate your own account.";
                return RedirectToAction(nameof(Index));
            }

            var isAdministrator = await _context.Roles.AnyAsync(role =>
                role.RoleID == user.RoleID && role.RoleName == "Administrator");

            if (user.IsActive && isAdministrator)
            {
                var activeAdministratorCount = await _context.Users
                    .Where(account => account.IsActive)
                    .Join(_context.Roles,
                        account => account.RoleID,
                        role => role.RoleID,
                        (account, role) => role.RoleName)
                    .CountAsync(roleName => roleName == "Administrator");

                if (activeAdministratorCount <= 1)
                {
                    TempData["ErrorMessage"] = "You cannot deactivate the last active administrator.";
                    return RedirectToAction(nameof(Index));
                }
            }

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = user.IsActive
                ? $"User '{user.FullName}' activated successfully."
                : $"User '{user.FullName}' deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
