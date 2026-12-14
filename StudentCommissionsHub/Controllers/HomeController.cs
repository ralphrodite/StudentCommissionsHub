using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Data;
using StudentCommissionsHub.Models;
using System.Diagnostics;

namespace StudentCommissionsHub.Controllers
{
    // Public pages: Home, About, Help, Terms and Privacy. Open to everyone, signed in or not.
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public HomeController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // GET: /
        public async Task<IActionResult> Index()
        {
            // Same rule as Browse Services: only shown listings, and none from suspended accounts (FR-11).
            var visible = _context.Services.Where(s => s.IsActive && !s.Freelancer!.IsSuspended);
            var newest = await visible
                .Include(s => s.Category)
                .Include(s => s.Freelancer)
                .OrderByDescending(s => s.CreatedAt)
                .Take(6)
                .ToListAsync();

            var model = new HomeViewModel
            {
                // The search box at the top works like the one on Browse Services.
                Search = new ServiceSearchViewModel
                {
                    Categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync(),
                    BudgetCap = ServiceSearchViewModel.BudgetCapFor(await visible.MaxAsync(s => (decimal?)s.StartingPrice)),
                    Ratings = await RatingLookup.ForFreelancersAsync(_context, newest.Select(s => s.FreelancerId))
                },
                NewestListings = newest
            };
            return View(model);
        }

        // GET: /Home/About
        public IActionResult About()
        {
            return View();
        }

        // GET: /Home/Help
        public IActionResult Help()
        {
            // The contact address is set in appsettings.json (Support:Email), not hard-coded in the page.
            ViewBag.SupportEmail = _configuration["Support:Email"];
            return View();
        }

        // GET: /Home/Terms
        public IActionResult Terms()
        {
            return View();
        }

        // GET: /Home/Privacy
        public IActionResult Privacy()
        {
            return View();
        }

        // GET: /Home/StatusError?code=404
        // Shown by UseStatusCodePagesWithReExecute (Program.cs) when a page returns an error code.
        // The original status code (such as 404) is still sent to the browser.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult StatusError(int code)
        {
            return View(code);
        }

        // GET: /Home/Error
        // Shown by UseExceptionHandler (Program.cs) when the app hits an unexpected error outside Development.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
