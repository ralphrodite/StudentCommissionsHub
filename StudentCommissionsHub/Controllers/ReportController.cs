using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // User Reporting: students report a listing or another student, and an administrator reviews it.
    [Authorize(Roles = "Student")]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReportController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // What is being reported. For a listing, User is the freelancer who owns it.
        private record ReportTarget(Service? Service, ApplicationUser User);

        // GET: /Report/CreateReport?serviceId=5  or  /Report/CreateReport?userId=abc
        public async Task<IActionResult> CreateReport(int? serviceId, string? userId)
        {
            var target = await FindTargetAsync(serviceId, userId);
            if (target == null)
            {
                return NotFound();
            }
            var problem = await CheckCanReportAsync(target);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToTarget(target);
            }

            var model = new ReportFormViewModel
            {
                ServiceId = target.Service?.ServiceId,
                UserId = target.User.Id,
                TargetDescription = Describe(target)
            };
            return View(model);
        }

        // POST: /Report/CreateReport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReport(ReportFormViewModel model)
        {
            var target = await FindTargetAsync(model.ServiceId, model.UserId);
            if (target == null)
            {
                return NotFound();
            }
            var problem = await CheckCanReportAsync(target);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToTarget(target);
            }

            if (!string.IsNullOrEmpty(model.Reason) && !ReportReasons.All.Contains(model.Reason))
            {
                ModelState.AddModelError(nameof(model.Reason), "Please choose a reason from the list.");
            }
            if (model.Reason == ReportReasons.Other && string.IsNullOrWhiteSpace(model.Details))
            {
                ModelState.AddModelError(nameof(model.Details), "Please describe the problem.");
            }
            if (!ModelState.IsValid)
            {
                model.TargetDescription = Describe(target);
                return View(model);
            }

            _context.Reports.Add(new Report
            {
                ReporterId = _userManager.GetUserId(User)!,
                ReportedServiceId = target.Service?.ServiceId,
                ReportedUserId = target.User.Id,
                Reason = model.Reason,
                Details = string.IsNullOrWhiteSpace(model.Details) ? null : model.Details.Trim()
            });
            await _context.SaveChangesAsync();

            TempData["Message"] = "Thank you. Your report was sent to the administrators.";
            return RedirectToAction(nameof(MyReports));
        }

        // GET: /Report/MyReports
        public async Task<IActionResult> MyReports()
        {
            var userId = _userManager.GetUserId(User);
            var reports = await _context.Reports
                .Include(r => r.ReportedService)
                .Include(r => r.ReportedUser)
                .Where(r => r.ReporterId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(reports);
        }

        // A listing (with its freelancer) when serviceId is given, otherwise a student account.
        private async Task<ReportTarget?> FindTargetAsync(int? serviceId, string? userId)
        {
            if (serviceId.HasValue)
            {
                var service = await _context.Services
                    .Include(s => s.Freelancer)
                    .FirstOrDefaultAsync(s => s.ServiceId == serviceId.Value && s.IsActive);
                return service == null ? null : new ReportTarget(service, service.Freelancer!);
            }
            if (!string.IsNullOrEmpty(userId))
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null && await _userManager.IsInRoleAsync(user, "Student"))
                {
                    return new ReportTarget(null, user);
                }
            }
            return null;
        }

        // Returns why the user can't report this, or null if they can.
        private async Task<string?> CheckCanReportAsync(ReportTarget target)
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null || me.IsSuspended)
            {
                return "Your account is suspended, so you can't send reports.";
            }
            if (target.User.Id == me.Id)
            {
                return "You can't report yourself or your own listing.";
            }

            // One open report per person per listing or user, so the same problem isn't sent twice.
            var myOpenReports = _context.Reports.Where(r => r.ReporterId == me.Id && r.Status == ReportStatus.Open);
            int? serviceId = target.Service?.ServiceId;
            string userId = target.User.Id;
            bool alreadyReported = serviceId.HasValue
                ? await myOpenReports.AnyAsync(r => r.ReportedServiceId == serviceId)
                : await myOpenReports.AnyAsync(r => r.ReportedServiceId == null && r.ReportedUserId == userId);
            if (alreadyReported)
            {
                return "You already reported this " + (target.Service != null ? "listing" : "user")
                    + ". An administrator will review it.";
            }
            return null;
        }

        private static string Describe(ReportTarget target)
        {
            return target.Service != null
                ? $"the listing \"{target.Service.Title}\" by {target.User.FullName}"
                : $"the user {target.User.FullName}";
        }

        private IActionResult RedirectToTarget(ReportTarget target)
        {
            return target.Service != null
                ? RedirectToAction("ListingDetails", "Service", new { id = target.Service.ServiceId })
                : RedirectToAction("PublicAccount", "Profile", new { id = target.User.Id });
        }
    }
}
