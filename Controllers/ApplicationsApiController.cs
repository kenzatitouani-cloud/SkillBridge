using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [ApiController]
    [Route("api/applications")]
    [Authorize]
    public class ApplicationsApiController : ControllerBase
    {
        private readonly SkillBridgeDbContext _context;

        public ApplicationsApiController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private int? CurrentUserId
        {
            get
            {
                var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(id, out var userId) ? userId : null;
            }
        }

        // GET: api/applications/my
        [HttpGet("my")]
        public async Task<IActionResult> GetMyApplications()
        {
            var userId = CurrentUserId;

            if (userId == null)
                return Unauthorized();

            var applications = await _context.Applications
                .AsNoTracking()
                .Where(a => a.UserId == userId.Value)
                .OrderByDescending(a => a.AppliedAt)
                .Select(a => new
                {
                    a.ApplicationId,
                    a.ProjectId,
                    ProjectTitle = a.Project.Title,
                    ProjectDescription = a.Project.Description,
                    ProjectStatus = a.Project.Status,
                    a.CoverLetter,
                    a.Status,
                    a.AppliedAt,
                    OwnerName = a.Project.Owner.FullName
                })
                .ToListAsync();

            return Ok(applications);
        }

        // POST: api/applications
        [HttpPost]
        public async Task<IActionResult> CreateApplication(
            [FromBody] CreateApplicationRequest request)
        {
            var userId = CurrentUserId;

            if (userId == null)
                return Unauthorized();

            if (request.ProjectId <= 0)
                return BadRequest(new
                {
                    message = "Projet invalide."
                });

            if (request.CoverLetter?.Length > 1000)
                return BadRequest(new
                {
                    message = "La lettre de motivation ne peut pas dépasser 1000 caractères."
                });

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == userId.Value && u.IsActive);

            if (user == null)
                return BadRequest(new
                {
                    message = "Utilisateur introuvable ou inactif."
                });

            var project = await _context.Projects
                .FirstOrDefaultAsync(p =>
                    p.ProjectId == request.ProjectId &&
                    p.Status == "Open");

            if (project == null)
                return NotFound(new
                {
                    message = "Projet introuvable ou non disponible."
                });

            if (project.OwnerId == userId.Value)
                return BadRequest(new
                {
                    message = "Vous ne pouvez pas candidater à votre propre projet."
                });

            bool alreadyApplied = await _context.Applications
                .AnyAsync(a =>
                    a.ProjectId == request.ProjectId &&
                    a.UserId == userId.Value);

            if (alreadyApplied)
                return Conflict(new
                {
                    message = "Vous avez déjà candidaté à ce projet."
                });

            var application = new SkillBridge.Models.Application
            {
                ProjectId = request.ProjectId,
                UserId = userId.Value,
                CoverLetter = string.IsNullOrWhiteSpace(request.CoverLetter)
                    ? null
                    : request.CoverLetter.Trim(),
                AppliedAt = DateTime.UtcNow,
                Status = "Pending"
            };

            _context.Applications.Add(application);

            _context.Notifications.Add(new Notification
            {
                UserId = project.OwnerId,
                Title = "Nouvelle candidature",
                Message = $"Un membre vient de postuler à votre projet : {project.Title}.",
                Type = "Application",
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Votre candidature a été envoyée avec succès.",
                application = new
                {
                    application.ApplicationId,
                    application.ProjectId,
                    application.UserId,
                    application.CoverLetter,
                    application.Status,
                    application.AppliedAt
                }
            });
        }
    }

    public class CreateApplicationRequest
    {
        public int ProjectId { get; set; }

        public string? CoverLetter { get; set; }
    }
}
