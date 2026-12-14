using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // Student Profile & Portfolio: the student's own account page, editing the profile,
    // and the public profile that other users see.
    [Authorize(Roles = "Student")]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ProfilePhotoStore _photos;

        public ProfileController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, ProfilePhotoStore photos)
        {
            _context = context;
            _userManager = userManager;
            _photos = photos;
        }

        // GET: /Profile/MyAccount
        public async Task<IActionResult> MyAccount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var model = new MyAccountViewModel
            {
                Profile = user,
                ListingCount = await _context.Services.CountAsync(s => s.FreelancerId == user.Id),
                RequestsSentCount = await _context.CommissionRequests.CountAsync(c => c.ClientId == user.Id),
                IncomingPendingCount = await _context.CommissionRequests
                    .CountAsync(c => c.Service!.FreelancerId == user.Id && c.Status == CommissionStatus.Pending),
                CompletedCount = await _context.CommissionRequests
                    .CountAsync(c => c.Service!.FreelancerId == user.Id && c.Status == CommissionStatus.Completed),
                ReviewCount = await _context.Reviews.CountAsync(r => r.RevieweeId == user.Id),
                AverageRating = await _context.Reviews
                    .Where(r => r.RevieweeId == user.Id)
                    .Select(r => (double?)r.Rating)
                    .AverageAsync()
            };
            return View(model);
        }

        // GET: /Profile/EditProfile
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var model = new ProfileFormViewModel
            {
                FullName = user.FullName,
                Program = user.Program,
                YearLevel = user.YearLevel,
                Bio = user.Bio,
                Skills = user.Skills,
                PortfolioUrl = user.PortfolioUrl
            };
            return View(model);
        }

        // POST: /Profile/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(ProfileFormViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            // Two students can't have the same name (see Models/AccountRules.cs).
            model.FullName = AccountRules.CleanName(model.FullName);
            if (model.FullName.Length > 0 && await AccountRules.IsNameTakenAsync(_userManager.Users, model.FullName, user.Id))
            {
                ModelState.AddModelError(nameof(model.FullName), AccountRules.NameTakenError);
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.FullName = model.FullName;
            user.Program = Clean(model.Program);
            user.YearLevel = model.YearLevel;
            user.Bio = Clean(model.Bio);
            user.Skills = CleanSkills(model.Skills);
            user.PortfolioUrl = Clean(model.PortfolioUrl);

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            TempData["Message"] = "Your profile was updated.";
            return RedirectToAction(nameof(MyAccount));
        }

        // POST: /Profile/UploadPhoto
        // Saves or replaces the student's profile picture (JPG or PNG, up to 2 MB).
        [HttpPost]
        [ValidateAntiForgeryToken]
        // The request may be up to 10 MB, so a big phone photo gets the "2 MB or smaller" message
        // instead of a connection error. The 2 MB rule itself is checked in ProfilePhotoStore.
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<IActionResult> UploadPhoto(IFormFile? photo)
        {
            var userId = _userManager.GetUserId(User)!;
            var error = await _photos.SaveAsync(userId, photo);
            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                TempData["Message"] = "Your profile picture was updated.";
            }
            return RedirectToAction(nameof(EditProfile));
        }

        // POST: /Profile/RemovePhoto
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemovePhoto()
        {
            _photos.Delete(_userManager.GetUserId(User)!);
            TempData["Message"] = "Your profile picture was removed.";
            return RedirectToAction(nameof(EditProfile));
        }

        // GET: /Profile/PublicAccount/{userId}
        [AllowAnonymous]
        public async Task<IActionResult> PublicAccount(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || !await _userManager.IsInRoleAsync(user, "Student"))
            {
                return NotFound();
            }

            // A suspended student's profile is hidden, like their listings (FR-11).
            bool isOwn = user.Id == _userManager.GetUserId(User);
            if (user.IsSuspended && !isOwn && !User.IsInRole("Administrator"))
            {
                return NotFound();
            }

            var model = new PublicProfileViewModel
            {
                Profile = user,
                IsOwnProfile = isOwn,
                Listings = await _context.Services
                    .Include(s => s.Category)
                    .Where(s => s.FreelancerId == user.Id && s.IsActive)
                    .OrderByDescending(s => s.CreatedAt)
                    .ToListAsync(),
                Reviews = await _context.Reviews
                    .Include(r => r.Reviewer)
                    .Include(r => r.CommissionRequest).ThenInclude(c => c!.Service)
                    .Where(r => r.RevieweeId == user.Id)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync()
            };
            model.AverageRating = model.Reviews.Any() ? model.Reviews.Average(r => r.Rating) : null;

            // On-time delivery: a commission counts as on time when it was marked Completed
            // on or before its deadline. The date comes from the status log
            // (a commission with no Completed log entry is counted as on time).
            var completed = await _context.CommissionRequests
                .Where(c => c.Service!.FreelancerId == user.Id && c.Status == CommissionStatus.Completed)
                .Select(c => new
                {
                    c.Deadline,
                    CompletedAt = c.StatusLogs
                        .Where(l => l.NewStatus == CommissionStatus.Completed)
                        .Max(l => (DateTime?)l.ChangedAt)
                })
                .ToListAsync();
            model.CompletedCount = completed.Count;
            if (completed.Any())
            {
                model.OnTimeRate = (double)completed.Count(c => c.CompletedAt == null || c.CompletedAt.Value.Date <= c.Deadline.Date)
                    / completed.Count;
            }
            return View(model);
        }

        // Empty text is saved as NULL instead of "".
        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        // " logo design,video editing ,  " is saved as "logo design, video editing".
        private static string? CleanSkills(string? value)
        {
            var skills = (value ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return skills.Length == 0 ? null : string.Join(", ", skills);
        }
    }
}