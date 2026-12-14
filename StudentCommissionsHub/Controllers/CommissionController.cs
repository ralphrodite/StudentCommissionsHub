using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // Commission Requests & Status Tracking: clients send requests for a service,
    // freelancers accept or decline them and move them forward, and every change is logged.
    [Authorize(Roles = "Student")]
    public class CommissionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CommissionController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Commission/CreateCommission?serviceId=5
        public async Task<IActionResult> CreateCommission(int serviceId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.IsSuspended)
            {
                return Forbid(); // business rule 9: suspended users can't send requests
            }

            var service = await FindRequestableServiceAsync(serviceId);
            if (service == null)
            {
                return NotFound();
            }
            if (service.FreelancerId == user.Id)
            {
                return Forbid(); // business rule 5: no requests to your own listing
            }

            var model = new CommissionFormViewModel { ServiceId = service.ServiceId };
            FillServiceInfo(model, service);
            return View(model);
        }

        // POST: /Commission/CreateCommission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCommission(CommissionFormViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.IsSuspended)
            {
                return Forbid();
            }

            var service = await FindRequestableServiceAsync(model.ServiceId);
            if (service == null)
            {
                return NotFound();
            }
            if (service.FreelancerId == user.Id)
            {
                return Forbid();
            }

            CheckDeadline(model.Deadline);
            if (!ModelState.IsValid)
            {
                FillServiceInfo(model, service);
                return View(model);
            }

            var request = new CommissionRequest
            {
                ServiceId = service.ServiceId,
                ClientId = user.Id,
                Scope = model.Scope.Trim(),
                Budget = model.Budget,
                Deadline = model.Deadline.Date,
                Status = CommissionStatus.Pending
            };
            // The first entry of the status history.
            request.StatusLogs.Add(new StatusLog
            {
                ChangedById = user.Id,
                OldStatus = null,
                NewStatus = CommissionStatus.Pending,
                Note = "Request sent."
            });
            _context.CommissionRequests.Add(request);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your commission request was sent.";
            return RedirectToAction(nameof(CommissionDetails), new { id = request.CommissionRequestId });
        }

        // GET: /Commission/MyRequests (requests I sent as a client)
        public async Task<IActionResult> MyRequests()
        {
            var userId = _userManager.GetUserId(User);
            var requests = await _context.CommissionRequests
                .Include(c => c.Service).ThenInclude(s => s!.Freelancer)
                .Where(c => c.ClientId == userId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(requests);
        }

        // GET: /Commission/IncomingRequests (requests for my listings, as a freelancer)
        public async Task<IActionResult> IncomingRequests()
        {
            var userId = _userManager.GetUserId(User);
            var requests = await _context.CommissionRequests
                .Include(c => c.Service)
                .Include(c => c.Client)
                .Where(c => c.Service!.FreelancerId == userId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(requests);
        }

        // GET: /Commission/CommissionDetails/5
        public async Task<IActionResult> CommissionDetails(int id)
        {
            var request = await _context.CommissionRequests
                .Include(c => c.Service).ThenInclude(s => s!.Freelancer)
                .Include(c => c.Client)
                .Include(c => c.StatusLogs).ThenInclude(l => l.ChangedBy)
                .Include(c => c.Review)
                .FirstOrDefaultAsync(c => c.CommissionRequestId == id);
            if (request == null)
            {
                return NotFound();
            }

            // Only the client and the freelancer of this commission can open it.
            var userId = _userManager.GetUserId(User);
            bool isClient = request.ClientId == userId;
            bool isFreelancer = request.Service!.FreelancerId == userId;
            if (!isClient && !isFreelancer)
            {
                return NotFound();
            }

            ViewBag.IsClient = isClient;
            ViewBag.IsFreelancer = isFreelancer;

            // The latest messages between the client and the freelancer, shown beside the commission.
            var otherId = isClient ? request.Service.FreelancerId : request.ClientId;
            ViewBag.RecentMessages = (await _context.Messages
                .Where(m => (m.SenderId == userId && m.ReceiverId == otherId)
                         || (m.SenderId == otherId && m.ReceiverId == userId))
                .OrderByDescending(m => m.SentAt)
                .Take(3)
                .ToListAsync())
                .OrderBy(m => m.SentAt)
                .ToList();
            return View(request);
        }

        // POST: /Commission/UpdateCommissionStatus/5
        // Used by the freelancer (accept, decline, start, complete) and by the client (cancel).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCommissionStatus(int id, CommissionStatus newStatus, string? note)
        {
            var request = await _context.CommissionRequests
                .Include(c => c.Service)
                .FirstOrDefaultAsync(c => c.CommissionRequestId == id);
            if (request == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User)!;
            bool isClient = request.ClientId == userId;
            bool isFreelancer = request.Service!.FreelancerId == userId;

            // Business rules 7 and 12: only allowed changes, made by the right person.
            bool allowed = (isFreelancer && CommissionWorkflow.CanFreelancerChange(request.Status, newStatus))
                        || (isClient && CommissionWorkflow.CanClientChange(request.Status, newStatus));
            if (!allowed)
            {
                TempData["Error"] = "That status change is not allowed.";
                return RedirectToAction(nameof(CommissionDetails), new { id });
            }

            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (note != null && note.Length > 500)
            {
                note = note.Substring(0, 500);
            }
            if (newStatus == CommissionStatus.Cancelled && note == null)
            {
                TempData["Error"] = "Please give a reason for cancelling.";
                return RedirectToAction(nameof(CommissionDetails), new { id });
            }

            _context.StatusLogs.Add(new StatusLog
            {
                CommissionRequestId = id,
                ChangedById = userId,
                OldStatus = request.Status,
                NewStatus = newStatus,
                Note = note
            });
            request.Status = newStatus;
            await _context.SaveChangesAsync();

            TempData["Message"] = $"The commission is now {CommissionWorkflow.Label(newStatus)}.";
            return RedirectToAction(nameof(CommissionDetails), new { id });
        }

        // GET: /Commission/EditCommission/5
        public async Task<IActionResult> EditCommission(int id)
        {
            var request = await FindOwnRequestAsync(id);
            if (request == null)
            {
                return NotFound();
            }
            if (!CommissionWorkflow.CanClientEdit(request.Status))
            {
                TempData["Error"] = "You can only edit a request while it is Pending.";
                return RedirectToAction(nameof(CommissionDetails), new { id });
            }

            var model = new CommissionFormViewModel
            {
                CommissionRequestId = request.CommissionRequestId,
                ServiceId = request.ServiceId,
                Scope = request.Scope,
                Budget = request.Budget,
                Deadline = request.Deadline
            };
            FillServiceInfo(model, request.Service!);
            return View(model);
        }

        // POST: /Commission/EditCommission/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCommission(int id, CommissionFormViewModel model)
        {
            var request = await FindOwnRequestAsync(id);
            if (request == null)
            {
                return NotFound();
            }
            if (!CommissionWorkflow.CanClientEdit(request.Status))
            {
                TempData["Error"] = "You can only edit a request while it is Pending.";
                return RedirectToAction(nameof(CommissionDetails), new { id });
            }

            CheckDeadline(model.Deadline);
            if (!ModelState.IsValid)
            {
                model.CommissionRequestId = id;
                FillServiceInfo(model, request.Service!);
                return View(model);
            }

            request.Scope = model.Scope.Trim();
            request.Budget = model.Budget;
            request.Deadline = model.Deadline.Date;
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your request was updated.";
            return RedirectToAction(nameof(CommissionDetails), new { id });
        }

        // A listing can be requested only if it is shown and its owner is not suspended.
        private async Task<Service?> FindRequestableServiceAsync(int serviceId)
        {
            return await _context.Services
                .Include(s => s.Freelancer)
                .FirstOrDefaultAsync(s => s.ServiceId == serviceId && s.IsActive && !s.Freelancer!.IsSuspended);
        }

        // A request that the signed-in user sent, or null.
        private async Task<CommissionRequest?> FindOwnRequestAsync(int id)
        {
            var userId = _userManager.GetUserId(User);
            return await _context.CommissionRequests
                .Include(c => c.Service).ThenInclude(s => s!.Freelancer)
                .FirstOrDefaultAsync(c => c.CommissionRequestId == id && c.ClientId == userId);
        }

        private void CheckDeadline(DateTime deadline)
        {
            if (deadline.Date <= DateTime.Today)
            {
                ModelState.AddModelError(nameof(CommissionFormViewModel.Deadline), "The deadline must be after today.");
            }
        }

        private static void FillServiceInfo(CommissionFormViewModel model, Service service)
        {
            model.ServiceId = service.ServiceId;
            model.ServiceTitle = service.Title;
            model.FreelancerName = service.Freelancer?.FullName;
            model.StartingPrice = service.StartingPrice;
        }
    }
}