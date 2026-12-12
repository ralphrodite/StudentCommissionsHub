using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Controllers
{
    // Rating & Reviews: the client rates the freelancer once a commission is completed.
    // Reviews are one-way and limited to one per commission.
    [Authorize(Roles = "Student")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Review/CreateReview?commissionId=5
        public async Task<IActionResult> CreateReview(int commissionId)
        {
            var request = await FindOwnCommissionAsync(commissionId);
            if (request == null)
            {
                return NotFound();
            }
            var problem = await CheckCanReviewAsync(request);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction("CommissionDetails", "Commission", new { id = commissionId });
            }

            var model = new ReviewFormViewModel { CommissionRequestId = commissionId };
            FillCommissionInfo(model, request);
            return View(model);
        }

        // POST: /Review/CreateReview
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReview(ReviewFormViewModel model)
        {
            var request = await FindOwnCommissionAsync(model.CommissionRequestId);
            if (request == null)
            {
                return NotFound();
            }
            var problem = await CheckCanReviewAsync(request);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction("CommissionDetails", "Commission", new { id = model.CommissionRequestId });
            }
            if (!ModelState.IsValid)
            {
                FillCommissionInfo(model, request);
                return View(model);
            }

            _context.Reviews.Add(new Review
            {
                CommissionRequestId = request.CommissionRequestId,
                ReviewerId = request.ClientId,
                RevieweeId = request.Service!.FreelancerId,
                Rating = model.Rating,
                Comment = Clean(model.Comment)
            });
            await _context.SaveChangesAsync();

            TempData["Message"] = "Thank you! Your review was posted.";
            return RedirectToAction("CommissionDetails", "Commission", new { id = request.CommissionRequestId });
        }

        // GET: /Review/MyReviews
        public async Task<IActionResult> MyReviews()
        {
            var userId = _userManager.GetUserId(User);
            var model = new MyReviewsViewModel
            {
                Received = await _context.Reviews
                    .Include(r => r.Reviewer)
                    .Include(r => r.CommissionRequest).ThenInclude(c => c!.Service)
                    .Where(r => r.RevieweeId == userId)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync(),
                Written = await _context.Reviews
                    .Include(r => r.Reviewee)
                    .Include(r => r.CommissionRequest).ThenInclude(c => c!.Service)
                    .Where(r => r.ReviewerId == userId)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync()
            };
            model.AverageRating = model.Received.Any() ? model.Received.Average(r => r.Rating) : null;
            return View(model);
        }

        // GET: /Review/EditReview/5
        public async Task<IActionResult> EditReview(int id)
        {
            var review = await FindOwnReviewAsync(id);
            if (review == null)
            {
                return NotFound();
            }

            var model = new ReviewFormViewModel
            {
                ReviewId = review.ReviewId,
                CommissionRequestId = review.CommissionRequestId,
                Rating = review.Rating,
                Comment = review.Comment
            };
            FillCommissionInfo(model, review.CommissionRequest!);
            return View(model);
        }

        // POST: /Review/EditReview/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditReview(int id, ReviewFormViewModel model)
        {
            var review = await FindOwnReviewAsync(id);
            if (review == null)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                model.ReviewId = id;
                FillCommissionInfo(model, review.CommissionRequest!);
                return View(model);
            }

            review.Rating = model.Rating;
            review.Comment = Clean(model.Comment);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your review was updated.";
            return RedirectToAction(nameof(MyReviews));
        }

        // POST: /Review/DeleteReview/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await FindOwnReviewAsync(id);
            if (review == null)
            {
                return NotFound();
            }

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your review was deleted.";
            return RedirectToAction(nameof(MyReviews));
        }

        // A commission the current user requested (they are the client), with its review if any.
        private async Task<CommissionRequest?> FindOwnCommissionAsync(int commissionId)
        {
            var userId = _userManager.GetUserId(User);
            return await _context.CommissionRequests
                .Include(c => c.Service).ThenInclude(s => s!.Freelancer)
                .Include(c => c.Review)
                .FirstOrDefaultAsync(c => c.CommissionRequestId == commissionId && c.ClientId == userId);
        }

        // A review the current user wrote.
        private async Task<Review?> FindOwnReviewAsync(int reviewId)
        {
            var userId = _userManager.GetUserId(User);
            return await _context.Reviews
                .Include(r => r.CommissionRequest).ThenInclude(c => c!.Service).ThenInclude(s => s!.Freelancer)
                .FirstOrDefaultAsync(r => r.ReviewId == reviewId && r.ReviewerId == userId);
        }

        // Returns why the user can't review this commission, or null if they can.
        private async Task<string?> CheckCanReviewAsync(CommissionRequest request)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.IsSuspended)
            {
                return "Your account is suspended, so you can't post reviews.";
            }
            if (request.Status != CommissionStatus.Completed)
            {
                return "You can only review a commission after it is completed.";
            }
            if (request.Review != null)
            {
                return "You already reviewed this commission. You can edit your review in My Reviews.";
            }
            return null;
        }

        private static void FillCommissionInfo(ReviewFormViewModel model, CommissionRequest request)
        {
            model.ServiceTitle = request.Service?.Title;
            model.FreelancerName = request.Service?.Freelancer?.FullName;
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
