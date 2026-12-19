
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;
using System.Security.Claims;

namespace SkillBridge.Controllers
{
    [Authorize(Roles = "Admin,ProjectOwner")]
    public class AnalyticsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public AnalyticsController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var model = new AnalyticsViewModel();

            var isAdmin = User.IsInRole("Admin");
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!isAdmin && !int.TryParse(userIdValue, out _))
            {
                return Challenge();
            }

            var userId = isAdmin ? 0 : int.Parse(userIdValue!);

            // Projets accessibles
            var projectsQuery = _context.Projects.AsNoTracking();

            if (!isAdmin)
            {
                projectsQuery = projectsQuery.Where(p => p.OwnerId == userId);
            }

            var projectIds = await projectsQuery
                .Select(p => p.ProjectId)
                .ToListAsync();

            model.TotalProjects = projectIds.Count;

            model.OpenProjects = await projectsQuery
                .CountAsync(p => p.Status == "Open");

            model.CompletedProjects = await projectsQuery
                .CountAsync(p => p.Status == "Completed" || p.Status == "Done");

            // Utilisateurs
            if (isAdmin)
            {
                model.TotalUsers = await _context.Users.CountAsync();
                model.ActiveUsers = await _context.Users.CountAsync(u => u.IsActive);
            }

            // Candidatures liées aux projets accessibles
            var applicationsQuery = _context.Applications
                .Where(a => projectIds.Contains(a.ProjectId));

            model.TotalApplications = await applicationsQuery.CountAsync();
            model.PendingApplications = await applicationsQuery.CountAsync(a => a.Status == "Pending");
            model.AcceptedApplications = await applicationsQuery.CountAsync(a => a.Status == "Accepted");
            model.RejectedApplications = await applicationsQuery.CountAsync(a => a.Status == "Rejected");

            model.ApplicationStats = new List<AnalyticsItemViewModel>
            {
                new() { Label = "En attente", Value = model.PendingApplications },
                new() { Label = "Acceptées", Value = model.AcceptedApplications },
                new() { Label = "Refusées", Value = model.RejectedApplications }
            };

            // Tâches liées aux projets accessibles
            var tasksQuery = _context.ProjectTasks
                .Where(t => projectIds.Contains(t.ProjectId));

            model.TotalTasks = await tasksQuery.CountAsync();
            model.TodoTasks = await tasksQuery.CountAsync(t => t.Status == "ToDo");
            model.InProgressTasks = await tasksQuery.CountAsync(t => t.Status == "InProgress");
            model.DoneTasks = await tasksQuery.CountAsync(t => t.Status == "Done");

            model.TaskStats = new List<AnalyticsItemViewModel>
            {
                new() { Label = "À faire", Value = model.TodoTasks },
                new() { Label = "En cours", Value = model.InProgressTasks },
                new() { Label = "Terminées", Value = model.DoneTasks }
            };

            // Compétences les plus demandées
            model.PopularSkills = await _context.ProjectSkills
                .Where(ps => projectIds.Contains(ps.ProjectId))
                .GroupBy(ps => ps.Skill.Name)
                .Select(g => new AnalyticsItemViewModel
                {
                    Label = g.Key,
                    Value = g.Count()
                })
                .OrderByDescending(x => x.Value)
                .Take(5)
                .ToListAsync();

            // Projets créés pendant les six derniers mois
            var sixMonthsAgo = DateTime.UtcNow.AddMonths(-5);
            var monthlyData = await projectsQuery
                .Where(p => p.CreatedAt >= new DateTime(
                    sixMonthsAgo.Year, sixMonthsAgo.Month, 1))
                .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Count = g.Count()
                })
                .ToListAsync();

            for (int i = 5; i >= 0; i--)
            {
                var month = DateTime.UtcNow.AddMonths(-i);

                var count = monthlyData
                    .Where(x => x.Year == month.Year && x.Month == month.Month)
                    .Select(x => x.Count)
                    .FirstOrDefault();

                model.MonthlyProjects.Add(new AnalyticsItemViewModel
                {
                    Label = month.ToString("MMM yyyy"),
                    Value = count
                });
            }

            return View(model);
        }
    }
}
