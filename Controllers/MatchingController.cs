
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize(Roles = "Member,ProjectOwner")]
    public class MatchingController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public MatchingController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Forbid();

            var userSkills = await _context.UserSkills
                .Include(us => us.Skill)
                .Where(us => us.UserId == userId)
                .AsNoTracking()
                .ToListAsync();

            var userSkillIds = userSkills
                .Select(us => us.SkillId)
                .ToHashSet();

            var projects = await _context.Projects
                .Include(p => p.Owner)
                .Include(p => p.ProjectSkills)
                    .ThenInclude(ps => ps.Skill)
                .Where(p => p.Status == "Open")
                .AsNoTracking()
                .ToListAsync();

            var recommendations = projects.Select(project =>
            {
                var requiredSkills = project.ProjectSkills
                    .Where(ps => ps.Skill != null)
                    .ToList();

                var matchedSkills = requiredSkills
                    .Where(ps => userSkillIds.Contains(ps.SkillId))
                    .Select(ps => ps.Skill.Name)
                    .Distinct()
                    .ToList();

                var missingSkills = requiredSkills
                    .Where(ps => !userSkillIds.Contains(ps.SkillId))
                    .Select(ps => ps.Skill.Name)
                    .Distinct()
                    .ToList();

                int percentage = requiredSkills.Count == 0
                    ? 0
                    : (int)Math.Round(
                        matchedSkills.Count * 100.0 /
                        requiredSkills.Count);

                return new ProjectMatchViewModel
                {
                    Project = project,
                    MatchPercentage = percentage,
                    MatchedSkills = matchedSkills,
                    MissingSkills = missingSkills
                };
            })
            .OrderByDescending(r => r.MatchPercentage)
            .ThenBy(r => r.Project.Title)
            .ToList();

            ViewBag.UserSkillCount = userSkills.Count;

            return View(recommendations);
        }
    }
}
