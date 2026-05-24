using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Controllers
{
    [Authorize]
    public class PrescriptionsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public PrescriptionsController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> My()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var prescriptions = await _context.Prescriptions
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.UploadDate)
                .ToListAsync();

            return View(prescriptions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a prescription file.";
                return RedirectToAction(nameof(My));
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".pdf", ".webp" };
            if (!allowed.Contains(ext) || file.Length > 10 * 1024 * 1024)
            {
                TempData["Error"] = "Only JPG, PNG, WEBP, PDF files up to 10MB are allowed.";
                return RedirectToAction(nameof(My));
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var folder = Path.Combine(_environment.WebRootPath, "uploads", "prescriptions");
            Directory.CreateDirectory(folder);

            var fileName = $"rx_{userId}_{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _context.Prescriptions.Add(new Prescription
            {
                UserId = userId,
                FilePath = $"/uploads/prescriptions/{fileName}",
                Status = "Pending",
                UploadDate = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(My));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .OrderByDescending(p => p.UploadDate)
                .ToListAsync();
            return View(prescriptions);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? adminNote)
        {
            var prescription = await _context.Prescriptions.FindAsync(id);
            if (prescription == null) return NotFound();

            prescription.Status = status;
            prescription.AdminNote = adminNote;
            prescription.ReviewedDate = DateTime.Now;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Manage));
        }
    }
}
