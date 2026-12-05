using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ANDtrMedicalSafety.Controllers
{
    public class SharedFindingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SharedFindingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            if (!User.IsInRole("Customer"))
            {
                return StatusCode(403);
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int customerId))
            {
                return Unauthorized();
            }

            var sharedFindings = await (
                from sf in _context.SharedFindings

                join f in _context.Findings
                    on sf.FindingID equals f.FindingID

                join n in _context.SafetyNotices
                    on f.NoticeID equals n.NoticeID

                where sf.CustomerID == customerId

                orderby sf.SharedDate descending

                select new SharedFindingViewModel
                {
                    FindingID = f.FindingID,
                    NoticeTitle = n.Title,
                    DeviceName = n.DeviceName,
                    Manufacturer = n.Manufacturer,
                    FindingDetails = f.FindingDetails,
                    SharedDate = sf.SharedDate
                }
            ).ToListAsync();

            return View(sharedFindings);
        }
    }
}