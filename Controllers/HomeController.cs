using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;
using System.Diagnostics;
using System.Security.Claims;

namespace SkillBridge.Controllers
{
    public class HomeController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public HomeController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Visiteur non connecté : page d'accueil publique
            if (User.Identity?.IsAuthenticated != true)
            {
                return View("Landing");
            }

            ViewBag.CurrentUserName = User.Identity.Name;

            // ESPACE ADMINISTRATEUR
            if (User.IsInRole("Admin"))
            {
                ViewBag.TotalUsers = await _context.Users.CountAsync();
                ViewBag.ActiveUsers = await _context.Users.CountAsync(u => u.IsActive);
                ViewBag.TotalProjects = await _context.Projects.CountAsync();
                ViewBag.OpenProjects = await _context.Projects.CountAsync(p => p.Status == "Open");
                ViewBag.TotalSkills = await _context.Skills.CountAsync();
                ViewBag.TotalApplications = await _context.Applications.CountAsync();
                ViewBag.PendingApplications = await _context.Applications.CountAsync(a => a.Status == "Pending");
                ViewBag.TotalTeams = await _context.Teams.CountAsync();

                ViewBag.RecentProjects = await _context.Projects
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(5)
                    .Select(p => new
                    {
                        p.ProjectId,
                        p.Title,
                        p.Status,
                        p.CreatedAt
                    })
                    .ToListAsync();

                return View("AdminDashboard");
            }

            // ESPACE MEMBRE
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                return Challenge();
            }

            ViewBag.MyApplications = await _context.Applications
                .CountAsync(a => a.UserId == userId);

            ViewBag.PendingMyApplications = await _context.Applications
                .CountAsync(a => a.UserId == userId && a.Status == "Pending");

            ViewBag.MySkills = await _context.UserSkills
                .CountAsync(us => us.UserId == userId);

            ViewBag.MyTeams = await _context.TeamMembers
                .CountAsync(tm => tm.UserId == userId);

            ViewBag.MyTasks = await _context.ProjectTasks
                .CountAsync(t => t.AssignedUserId == userId);

            ViewBag.CompletedTasks = await _context.ProjectTasks
                .CountAsync(t => t.AssignedUserId == userId && t.Status == "Done");

            ViewBag.AvailableProjects = await _context.Projects
                .CountAsync(p => p.Status == "Open");

            ViewBag.RecentProjects = await _context.Projects
                .Where(p => p.Status == "Open")
                .OrderByDescending(p => p.CreatedAt)
                .Take(4)
                .Select(p => new
                {
                    p.ProjectId,
                    p.Title,
                    p.Description,
                    p.CreatedAt
                })
                .ToListAsync();

            return View("MemberDashboard");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}

