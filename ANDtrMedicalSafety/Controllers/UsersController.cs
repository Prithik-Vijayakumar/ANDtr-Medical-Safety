using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.Models;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Controllers
{
    [Authorize(Roles = "Administrator")]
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

            var usersQuery =
                from user in _context.Users
                join role in _context.Roles on user.RoleID equals role.RoleID
                select new UserListItemViewModel
                {
                    UserID = user.UserID,
                    FullName = user.FullName,
                    Email = user.Email,
                    RoleName = role.RoleName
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
            ViewBag.Roles = new SelectList(await _context.Roles.ToListAsync(), "RoleID", "RoleName");
            return View(new User());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User user, string plainPassword)
        {
            ModelState.Remove("PasswordHash");

            if (string.IsNullOrWhiteSpace(plainPassword) || plainPassword.Length < 6)
            {
                ModelState.AddModelError("plainPassword", "Password must be at least 6 characters long.");
            }

            if (user.RoleID <= 0)
            {
                ModelState.AddModelError("RoleID", "Please select a valid role.");
            }

            string normalizedEmail = (user.Email ?? string.Empty).Trim();
            bool emailExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail.ToLower());
            if (emailExists)
            {
                ModelState.AddModelError("Email", "A user with this email address already exists.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = new SelectList(await _context.Roles.ToListAsync(), "RoleID", "RoleName", user.RoleID);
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

            ViewBag.Roles = new SelectList(await _context.Roles.ToListAsync(), "RoleID", "RoleName", user.RoleID);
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

            if (updatedUser.RoleID <= 0)
            {
                ModelState.AddModelError("RoleID", "Please select a valid role.");
            }

            string normalizedEmail = (updatedUser.Email ?? string.Empty).Trim();
            bool duplicateEmail = await _context.Users.AnyAsync(u =>
                u.Email.ToLower() == normalizedEmail.ToLower() && u.UserID != id);
            if (duplicateEmail)
            {
                ModelState.AddModelError("Email", "Another account already uses this email address.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = new SelectList(await _context.Roles.ToListAsync(), "RoleID", "RoleName", updatedUser.RoleID);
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
    }
}
