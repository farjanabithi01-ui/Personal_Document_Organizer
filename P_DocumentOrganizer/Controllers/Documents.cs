
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using P_DocumentOrganizer.Data;
using P_DocumnetOrganizer.Models;
using System.Security.Claims;

namespace P_DocumnetOrganizer.Controllers
{
    [Authorize]
    public class DocumentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DocumentsController(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index(string searchString, int? categoryId)
        {
            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var documents = _context.Documents
                .Include(d => d.Category)
                .Where(d => d.UserId == userId);

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                documents = documents.Where(d =>
                    d.Title.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                documents = documents.Where(d =>
                    d.CategoryId == categoryId.Value);
            }

            ViewBag.SearchString = searchString;
            ViewBag.CategoryId = categoryId;

            ViewBag.Categories = await _context.Categories.ToListAsync();

            return View(await documents
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync());
        }



        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string title,
            string? description,
            int? categoryId,
            IFormFile file,
            DateTime? expiryDate,
            string? notes)
        {
            await LoadCategories();

            if (string.IsNullOrWhiteSpace(title))
            {
                ModelState.AddModelError("title", "Title is required.");
                return View();
            }

            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("file", "Please select a file.");
                return View();
            }

            if (file.Length > 10 * 1024 * 1024)
            {
                ModelState.AddModelError("file", "Maximum file size is 10 MB.");
                return View();
            }

            var allowedExtensions = new[]
            {
        ".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png"
    };

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("file", "This file type is not allowed.");
                return View();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (categoryId.HasValue)
            {
                var categoryExists = await _context.Categories.AnyAsync(
                    c => c.Id == categoryId && c.UserId == userId);

                if (!categoryExists)
                {
                    ModelState.AddModelError("categoryId", "Invalid category.");
                    return View();
                }
            }

            var uploadFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Uploads",
                userId);

            Directory.CreateDirectory(uploadFolder);

            var storedFileName = Guid.NewGuid().ToString() + extension;
            var filePath = Path.Combine(uploadFolder, storedFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var document = new Document
            {
                Title = title,
                Description = description,
                FileName = Path.GetFileName(file.FileName),
                FilePath = Path.Combine("Uploads", userId, storedFileName),
                ContentType = file.ContentType,
                FileSize = file.Length,
                CategoryId = categoryId,
                UserId = userId,
                UploadedAt = DateTime.Now,
                ExpiryDate = expiryDate,
                Notes = notes
            };

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }



        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

            if (document == null)
            {
                return NotFound();
            }

            await LoadCategories();

            return View(document);
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            string title,
            string? description,
            int? categoryId,
            DateTime? expiryDate,
            string? notes)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

            if (document == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                ModelState.AddModelError("title", "Title is required.");
                await LoadCategories();
                return View(document);
            }

            if (categoryId.HasValue)
            {
                var categoryExists = await _context.Categories.AnyAsync(
                    c => c.Id == categoryId && c.UserId == userId);

                if (!categoryExists)
                {
                    ModelState.AddModelError("categoryId", "Invalid category.");
                    await LoadCategories();
                    return View(document);
                }
            }

            document.Title = title;
            document.Description = description;
            document.CategoryId = categoryId;
            document.ExpiryDate = expiryDate;
            document.Notes = notes;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public async Task<IActionResult> Download(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

            if (document == null)
            {
                return NotFound();
            }

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                document.FilePath);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("File not found.");
            }

            return PhysicalFile(
                filePath,
                document.ContentType ?? "application/octet-stream",
                document.FileName);
        }



        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

            if (document == null)
            {
                return NotFound();
            }

            return View(document);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

            if (document == null)
            {
                return NotFound();
            }

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                document.FilePath);

            _context.Documents.Remove(document);

            await _context.SaveChangesAsync();

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }

            return RedirectToAction(nameof(Index));
        }



        // Show favorite documents
        [HttpGet]
        public async Task<IActionResult> Favorites()
        {
            var userId = User.FindFirst(
    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var favorites = await _context.Documents
                .Include(d => d.Category)
                .Where(d => d.UserId == userId && d.IsFavorite)
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync();

            return View(favorites);
        }

        // Add or remove a favorite
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFavorite(int id)
        {
            var userId = User.FindFirst(
    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

            if (document == null)
                return NotFound();

            document.IsFavorite = !document.IsFavorite;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }


        private async Task LoadCategories()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var categories = await _context.Categories
                .Where(c => c.UserId == userId)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories, "Id", "Name");
        }


        public async Task<IActionResult> ExpiringSoon()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var today = DateTime.Today;

            var documents = await _context.Documents
                .Where(d => d.UserId == userId
                            && d.ExpiryDate.HasValue
                            && d.ExpiryDate.Value <= today.AddDays(30))
                .OrderBy(d => d.ExpiryDate)
                .ToListAsync();

            return View(documents);
        }
    }
}
