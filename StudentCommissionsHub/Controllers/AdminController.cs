using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // Admin Moderation & Management: only the Administrator role can open these pages.
    [Authorize(Roles = "Administrator")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Dashboard));
        }

        // GET: /Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var students = await _userManager.GetUsersInRoleAsync("Student");
            var model = new AdminDashboardViewModel
            {
                StudentCount = students.Count,
                SuspendedCount = students.Count(u => u.IsSuspended),
                ActiveListingCount = await _context.Services.CountAsync(s => s.IsActive),
                HiddenListingCount = await _context.Services.CountAsync(s => !s.IsActive),
                OpenReportCount = await _context.Reports.CountAsync(r => r.Status == ReportStatus.Open),
                CommissionCount = await _context.CommissionRequests.CountAsync(),
                PendingCommissionCount = await _context.CommissionRequests.CountAsync(c => c.Status == CommissionStatus.Pending),
                CompletedCommissionCount = await _context.CommissionRequests.CountAsync(c => c.Status == CommissionStatus.Completed),
                ReviewCount = await _context.Reviews.CountAsync(),
                RecentOpenReports = await ReportsWithDetails()
                    .Where(r => r.Status == ReportStatus.Open)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };
            return View(model);
        }

        // ---------- Users ----------

        // GET: /Admin/ManageUsers?search=juan
        public async Task<IActionResult> ManageUsers(string? search)
        {
            IEnumerable<ApplicationUser> students = await _userManager.GetUsersInRoleAsync("Student");
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                students = students.Where(u =>
                    u.FullName.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (u.Email ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            var listingCounts = await _context.Services
                .GroupBy(s => s.FreelancerId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);
            var reportCounts = await _context.Reports
                .Where(r => r.Status == ReportStatus.Open && r.ReportedUserId != null)
                .GroupBy(r => r.ReportedUserId!)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);

            var rows = students
                .OrderBy(u => u.FullName)
                .Select(u => new AdminUserRow
                {
                    User = u,
                    ListingCount = listingCounts.GetValueOrDefault(u.Id),
                    OpenReportCount = reportCounts.GetValueOrDefault(u.Id)
                })
                .ToList();

            ViewBag.Search = search;
            return View(rows);
        }

        // POST: /Admin/SuspendUser/{userId}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuspendUser(string id, string? returnUrl)
        {
            var user = await FindStudentAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (!user.IsSuspended)
            {
                user.IsSuspended = true;
                await _userManager.UpdateAsync(user);
                // A new security stamp signs the student out of any browser where they are logged in.
                await _userManager.UpdateSecurityStampAsync(user);
            }

            TempData["Message"] = $"{user.FullName} was suspended. Their listings and profile are hidden and they can't log in.";
            return RedirectBack(returnUrl, nameof(ManageUsers));
        }

        // POST: /Admin/ReactivateUser/{userId}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateUser(string id, string? returnUrl)
        {
            var user = await FindStudentAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (user.IsSuspended)
            {
                user.IsSuspended = false;
                await _userManager.UpdateAsync(user);
            }

            TempData["Message"] = $"{user.FullName} was reactivated and can log in again.";
            return RedirectBack(returnUrl, nameof(ManageUsers));
        }

        // ---------- Listings ----------

        // GET: /Admin/ManageListings?search=logo&show=hidden
        public async Task<IActionResult> ManageListings(string? search, string? show)
        {
            var query = _context.Services
                .Include(s => s.Freelancer)
                .Include(s => s.Category)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(s => s.Title.Contains(search) || s.Freelancer!.FullName.Contains(search));
            }
            if (show == "active")
            {
                query = query.Where(s => s.IsActive);
            }
            else if (show == "hidden")
            {
                query = query.Where(s => !s.IsActive);
            }

            ViewBag.Search = search;
            ViewBag.Show = show;
            return View(await query.OrderByDescending(s => s.CreatedAt).ToListAsync());
        }

        // POST: /Admin/HideListing/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HideListing(int id, string? returnUrl)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }
            service.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["Message"] = $"\"{service.Title}\" is now hidden from other users.";
            return RedirectBack(returnUrl, nameof(ManageListings));
        }

        // POST: /Admin/ShowListing/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ShowListing(int id, string? returnUrl)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }
            service.IsActive = true;
            await _context.SaveChangesAsync();

            TempData["Message"] = $"\"{service.Title}\" is visible again.";
            return RedirectBack(returnUrl, nameof(ManageListings));
        }

        // ---------- Reports ----------

        // GET: /Admin/ManageReports?status=Open
        public async Task<IActionResult> ManageReports(string? status = "Open")
        {
            var query = ReportsWithDetails();
            if (status == nameof(ReportStatus.Open))
            {
                query = query.Where(r => r.Status == ReportStatus.Open);
            }
            else if (status == nameof(ReportStatus.Resolved))
            {
                query = query.Where(r => r.Status == ReportStatus.Resolved);
            }

            ViewBag.Status = status;
            return View(await query.OrderByDescending(r => r.CreatedAt).ToListAsync());
        }

        // POST: /Admin/ResolveReport/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolveReport(int id)
        {
            var report = await _context.Reports.FindAsync(id);
            if (report == null)
            {
                return NotFound();
            }
            report.Status = ReportStatus.Resolved;
            await _context.SaveChangesAsync();

            TempData["Message"] = "The report was marked as resolved.";
            return RedirectToAction(nameof(ManageReports));
        }

        // ---------- Categories ----------

        // GET: /Admin/ManageCategories
        public async Task<IActionResult> ManageCategories()
        {
            return View(new AdminCategoriesViewModel { Rows = await GetCategoryRowsAsync() });
        }

        // POST: /Admin/AddCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory([Bind(Prefix = "NewCategory")] CategoryFormViewModel model)
        {
            await CheckCategoryNameAsync(model, "NewCategory.");
            if (!ModelState.IsValid)
            {
                var page = new AdminCategoriesViewModel { Rows = await GetCategoryRowsAsync(), NewCategory = model };
                return View(nameof(ManageCategories), page);
            }

            _context.Categories.Add(new Category
            {
                Name = model.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim()
            });
            await _context.SaveChangesAsync();

            TempData["Message"] = $"The category \"{model.Name.Trim()}\" was added.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // GET: /Admin/EditCategory/5
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            return View(new CategoryFormViewModel
            {
                CategoryId = category.CategoryId,
                Name = category.Name,
                Description = category.Description
            });
        }

        // POST: /Admin/EditCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, CategoryFormViewModel model)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            model.CategoryId = id;
            await CheckCategoryNameAsync(model, string.Empty);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            category.Name = model.Name.Trim();
            category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            await _context.SaveChangesAsync();

            TempData["Message"] = $"The category \"{category.Name}\" was updated.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // POST: /Admin/DeleteCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            // Listings point to their category, so a category in use can't be deleted.
            int listings = await _context.Services.CountAsync(s => s.CategoryId == id);
            if (listings > 0)
            {
                TempData["Error"] = $"\"{category.Name}\" can't be deleted because {listings} listing(s) use it. You can rename it instead.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"The category \"{category.Name}\" was deleted.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // ---------- Helpers ----------

        private IQueryable<Report> ReportsWithDetails()
        {
            return _context.Reports
                .Include(r => r.Reporter)
                .Include(r => r.ReportedUser)
                .Include(r => r.ReportedService);
        }

        private async Task<ApplicationUser?> FindStudentAsync(string? id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            var user = await _userManager.FindByIdAsync(id);
            return user != null && await _userManager.IsInRoleAsync(user, "Student") ? user : null;
        }

        private async Task<List<AdminCategoryRow>> GetCategoryRowsAsync()
        {
            return await _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new AdminCategoryRow { Category = c, ListingCount = c.Services.Count })
                .ToListAsync();
        }

        // Category names must be unique (there is a unique index on Name).
        private async Task CheckCategoryNameAsync(CategoryFormViewModel model, string fieldPrefix)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return;
            }
            var name = model.Name.Trim();
            bool taken = await _context.Categories.AnyAsync(c => c.Name == name && c.CategoryId != model.CategoryId);
            if (taken)
            {
                ModelState.AddModelError(fieldPrefix + nameof(model.Name), "A category with this name already exists.");
            }
        }

        // Go back to the page the button was on (for example Manage Reports), or to a default page.
        private IActionResult RedirectBack(string? returnUrl, string defaultAction)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction(defaultAction);
        }
    }
}
