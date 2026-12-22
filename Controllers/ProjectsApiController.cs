using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;

namespace SkillBridge.Controllers
{
    [ApiController]
    [Route("api/projects")]
    [Authorize]
    public class ProjectsApiController : ControllerBase
    {
        private readonly SkillBridgeDbContext _context;

        public ProjectsApiController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private int? CurrentUserId
        {
            get
            {
                var id = User.FindFirstValue(ClaimTypes.NameIdentifier);

                return int.TryParse(id, out var userId)
                    ? userId
                    : null;
            }
        }

        private IQueryable<Models.Project> ApplyAccessFilter(
            IQueryable<Models.Project> query)
        {
            if (!User.IsInRole("Admin") &&
                !User.IsInRole("Member"))
            {
                var userId = CurrentUserId;

                if (userId.HasValue)
                    query = query.Where(p => p.OwnerId == userId.Value);
                else
                    query = query.Where(p => false);
            }

            return query;
        }

        [HttpGet]
        public async Task<IActionResult> GetProjects(
            [FromQuery] string? search,
            [FromQuery] string? status,
            [FromQuery] int? skillId,
            [FromQuery] string? sortOrder)
        {
            var query = ApplyAccessFilter(
                _context.Projects.AsNoTracking());

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();

                query = query.Where(p =>
                    p.Title.Contains(term) ||
                    p.Description.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(p => p.Status == status);
            }

            if (skillId.HasValue)
            {
                query = query.Where(p =>
                    p.ProjectSkills.Any(ps =>
                        ps.SkillId == skillId.Value));
            }

            query = sortOrder switch
            {
                "title" => query.OrderBy(p => p.Title),

                "title_desc" => query.OrderByDescending(p => p.Title),

                "deadline" => query
                    .OrderBy(p => p.Deadline == null)
                    .ThenBy(p => p.Deadline),

                "deadline_desc" => query
                    .OrderBy(p => p.Deadline == null)
                    .ThenByDescending(p => p.Deadline),

                "oldest" => query.OrderBy(p => p.CreatedAt),

                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            var projects = await query
                .Select(p => new
                {
                    p.ProjectId,
                    p.Title,
                    p.Description,
                    p.Status,
                    p.CreatedAt,
                    p.Deadline,
                    p.StartDate,
                    p.EndDate,
                    p.Objectives,
                    p.Deliverables,
                    p.OwnerId,

                    Owner = new
                    {
                        p.Owner.UserId,
                        p.Owner.FullName,
                        p.Owner.ProfilePictureUrl,
                        p.Owner.Location
                    },

                    Skills = p.ProjectSkills
                        .Select(ps => new
                        {
                            ps.Skill.SkillId,
                            ps.Skill.Name,
                            ps.Skill.Category
                        })
                        .ToList()
                })
                .ToListAsync();

            return Ok(projects);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetProject(int id)
        {
            var query = ApplyAccessFilter(
                _context.Projects
                    .AsNoTracking()
                    .Where(p => p.ProjectId == id));

            var project = await query
                .Select(p => new
                {
                    p.ProjectId,
                    p.Title,
                    p.Description,
                    p.Status,
                    p.CreatedAt,
                    p.Deadline,
                    p.StartDate,
                    p.EndDate,
                    p.Objectives,
                    p.Deliverables,
                    p.OwnerId,

                    Owner = new
                    {
                        p.Owner.UserId,
                        p.Owner.FullName,
                        p.Owner.ProfilePictureUrl,
                        p.Owner.Location,
                        p.Owner.Specialty
                    },

                    Skills = p.ProjectSkills
                        .Select(ps => new
                        {
                            ps.Skill.SkillId,
                            ps.Skill.Name,
                            ps.Skill.Category
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (project == null)
            {
                return NotFound(new
                {
                    message = "Projet introuvable."
                });
            }

            return Ok(project);
        }
    }
}
