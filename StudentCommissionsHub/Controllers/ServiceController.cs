using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // Service Listing & Discovery: search, view, create, edit and delete service listings.
    // Only students can manage listings. Search and details are open to everyone.
    [Authorize(Roles = "Student")]
    public class ServiceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ServiceController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Service/SearchServices?keyword=logo&categoryId=1&maxPrice=500
        [AllowAnonymous]
        public async Task<IActionResult> SearchServices(string? keyword, int? categoryId, decimal? maxPrice)
        {
            // Only shown listings, and none from suspended accounts (FR-11).
            var query = _context.Services
                .Include(s => s.Category)
                .Include(s => s.Freelancer)
                .Where(s => s.IsActive && !s.Freelancer!.IsSuspended);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim();
                query = query.Where(s => s.Title.Contains(term) || s.Description.Contains(term));
            }
            if (categoryId.HasValue)
            {
                query = query.Where(s => s.CategoryId == categoryId);
            }
            if (maxPrice.HasValue)
            {
                query = query.Where(s => s.StartingPrice <= maxPrice);
            }

            var model = new ServiceSearchViewModel
            {
                Keyword = keyword,
                CategoryId = categoryId,
                MaxPrice = maxPrice,
                Results = await query.OrderByDescending(s => s.CreatedAt).ToListAsync(), // newest first (FR-12)
                Categories = await GetCategoryListAsync(categoryId)
            };
            return View(model);
        }

        // GET: /Service/ListingDetails/5
        [AllowAnonymous]
        public async Task<IActionResult> ListingDetails(int id)
        {
            var service = await _context.Services
                .Include(s => s.Category)
                .Include(s => s.Freelancer)
                .FirstOrDefaultAsync(s => s.ServiceId == id);
            if (service == null)
            {
                return NotFound();
            }

            // A hidden listing can only be opened by its owner or an administrator.
            bool isOwner = service.FreelancerId == _userManager.GetUserId(User);
            bool isHidden = !service.IsActive || service.Freelancer!.IsSuspended;
            if (isHidden && !isOwner && !User.IsInRole("Administrator"))
            {
                return NotFound();
            }

            ViewBag.IsOwner = isOwner;
            ViewBag.Reviews = await _context.Reviews
                .Include(r => r.Reviewer)
                .Where(r => r.CommissionRequest!.ServiceId == id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(service);
        }

        // GET: /Service/MyListings
        public async Task<IActionResult> MyListings()
        {
            var userId = _userManager.GetUserId(User);
            var listings = await _context.Services
                .Include(s => s.Category)
                .Where(s => s.FreelancerId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();
            return View(listings);
        }

        // GET: /Service/CreateListing
        public async Task<IActionResult> CreateListing()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.IsSuspended)
            {
                return Forbid(); // business rule 9: suspended users can't post listings
            }

            var model = new ServiceFormViewModel { Categories = await GetCategoryListAsync(null) };
            return View(model);
        }

        // POST: /Service/CreateListing
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateListing(ServiceFormViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.IsSuspended)
            {
                return Forbid();
            }

            await CheckCategoryAsync(model.CategoryId);
            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoryListAsync(model.CategoryId);
                return View(model);
            }

            var service = new Service
            {
                FreelancerId = user.Id,
                CategoryId = model.CategoryId,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                StartingPrice = model.StartingPrice,
                TurnaroundDays = model.TurnaroundDays,
                IsActive = model.IsActive
            };
            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your listing was created.";
            return RedirectToAction(nameof(ListingDetails), new { id = service.ServiceId });
        }

        // GET: /Service/EditListing/5
        public async Task<IActionResult> EditListing(int id)
        {
            var service = await FindOwnListingAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            var model = new ServiceFormViewModel
            {
                ServiceId = service.ServiceId,
                CategoryId = service.CategoryId,
                Title = service.Title,
                Description = service.Description,
                StartingPrice = service.StartingPrice,
                TurnaroundDays = service.TurnaroundDays,
                IsActive = service.IsActive,
                Categories = await GetCategoryListAsync(service.CategoryId)
            };
            return View(model);
        }

        // POST: /Service/EditListing/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditListing(int id, ServiceFormViewModel model)
        {
            var service = await FindOwnListingAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            await CheckCategoryAsync(model.CategoryId);
            if (!ModelState.IsValid)
            {
                model.ServiceId = id;
                model.Categories = await GetCategoryListAsync(model.CategoryId);
                return View(model);
            }

            service.CategoryId = model.CategoryId;
            service.Title = model.Title.Trim();
            service.Description = model.Description.Trim();
            service.StartingPrice = model.StartingPrice;
            service.TurnaroundDays = model.TurnaroundDays;
            service.IsActive = model.IsActive;
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your listing was updated.";
            return RedirectToAction(nameof(ListingDetails), new { id });
        }

        // GET: /Service/DeleteListing/5
        public async Task<IActionResult> DeleteListing(int id)
        {
            var service = await FindOwnListingAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            ViewBag.HasHistory = await HasHistoryAsync(id);
            return View(service);
        }

        // POST: /Service/DeleteListing/5
        [HttpPost, ActionName("DeleteListing")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteListingConfirmed(int id)
        {
            var service = await FindOwnListingAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            if (await HasHistoryAsync(id))
            {
                // Keep the listing so its commission history and reports stay complete.
                service.IsActive = false;
                TempData["Message"] = "This listing has commission requests or reports, so it was hidden instead of deleted.";
            }
            else
            {
                _context.Services.Remove(service);
                TempData["Message"] = "Your listing was deleted.";
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(MyListings));
        }

        // Finds a listing that belongs to the signed-in user, or null.
        // Business rule 6: users can only edit or delete their own listings.
        private async Task<Service?> FindOwnListingAsync(int id)
        {
            var userId = _userManager.GetUserId(User);
            return await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id && s.FreelancerId == userId);
        }

        // Business rule 11: every listing must belong to a category that exists.
        private async Task CheckCategoryAsync(int categoryId)
        {
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == categoryId))
            {
                ModelState.AddModelError(nameof(ServiceFormViewModel.CategoryId), "Choose a category.");
            }
        }

        // True when commission requests or reports point to this listing.
        // The database blocks deleting it then (the foreign keys use Restrict).
        private async Task<bool> HasHistoryAsync(int serviceId)
        {
            return await _context.CommissionRequests.AnyAsync(c => c.ServiceId == serviceId)
                || await _context.Reports.AnyAsync(r => r.ReportedServiceId == serviceId);
        }

        private async Task<SelectList> GetCategoryListAsync(int? selectedId)
        {
            var categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            return new SelectList(categories, "CategoryId", "Name", selectedId);
        }
    }
}