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

        public ProfileController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.FullName = model.FullName.Trim();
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