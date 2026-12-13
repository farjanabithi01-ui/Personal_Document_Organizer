
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P_DocumentOrganizer.Data;
using System.Security.Claims;

namespace P_DocumnetOrganizer.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public DashboardController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        public async Task<IActionResult> Index(
            string? searchString,
            int? categoryId,
            string? sortOrder)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var documents = _context.Documents
                .Include(d => d.Category)
                .Where(d => d.UserId == userId);

            // Search
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                documents = documents.Where(d =>
                    d.Title.Contains(searchString));
            }

            // Category filter
            if (categoryId.HasValue)
            {
                documents = documents.Where(d =>
                    d.CategoryId == categoryId);
            }

            // Sorting
            documents = sortOrder switch
            {
                "oldest" => documents.OrderBy(d => d.UploadedAt),
                "title" => documents.OrderBy(d => d.Title),
                "expiry" => documents.OrderBy(d => d.ExpiryDate),
                _ => documents.OrderByDescending(d => d.UploadedAt)
            };

            ViewBag.SearchString = searchString;
            ViewBag.CategoryId = categoryId;
            ViewBag.SortOrder = sortOrder;

            ViewBag.Categories = await _context.Categories
                .Where(c => c.UserId == userId)
                .ToListAsync();

            return View(await documents.ToListAsync());
        }

    }
}
