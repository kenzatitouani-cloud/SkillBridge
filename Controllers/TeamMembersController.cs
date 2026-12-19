
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class TeamMembersController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        private static readonly string[] AllowedRoles =
        {
            "Member",
            "TeamLead",
            "Developer",
            "Designer",
            "Tester"
        };

        public TeamMembersController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var id) ? id : 0;

        private bool IsAdmin => User.IsInRole("Admin");

        private bool IsProjectOwner => User.IsInRole("ProjectOwner");

        private bool IsValidRole(string? role)
        {
            return !string.IsNullOrWhiteSpace(role)
                && AllowedRoles.Contains(role);
        }

        private async Task<bool> CanManageTeam(int teamId)
        {
            if (IsAdmin)
            {
                return await _context.Teams
                    .AnyAsync(t => t.TeamId == teamId);
            }

            if (!IsProjectOwner)
                return false;

            return await _context.Teams.AnyAsync(t =>
                t.TeamId == teamId &&
                t.Project.OwnerId == CurrentUserId);
        }

        private IQueryable<TeamMember> AccessibleMembers()
        {
            var query = _context.TeamMembers
                .Include(tm => tm.Team)
                    .ThenInclude(t => t.Project)
                .Include(tm => tm.User)
                .AsQueryable();

            if (IsAdmin)
                return query;

            if (IsProjectOwner)
            {
                return query.Where(tm =>
                    tm.Team.Project.OwnerId == CurrentUserId);
            }

            return query.Where(tm =>
                tm.UserId == CurrentUserId);
        }

        private async Task LoadLists(
            int? selectedTeamId = null,
            int? selectedUserId = null)
        {
            var teams = _context.Teams.AsQueryable();

            if (!IsAdmin)
            {
                teams = teams.Where(t =>
                    t.Project.OwnerId == CurrentUserId);
            }

            var teamItems = await teams
                .OrderBy(t => t.Name)
                .Select(t => new
                {
                    t.TeamId,
                    t.Name
                })
                .ToListAsync();

            ViewBag.TeamId = new SelectList(
                teamItems,
                "TeamId",
                "Name",
                selectedTeamId
            );

            var users = await _context.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName
                })
                .ToListAsync();

            ViewBag.UserId = new SelectList(
                users,
                "UserId",
                "FullName",
                selectedUserId
            );
        }

        // LISTE DES MEMBRES
        public async Task<IActionResult> Index()
        {
            var members = await AccessibleMembers()
                .OrderBy(tm => tm.Team.Name)
                .ThenBy(tm => tm.User.FullName)
                .ToListAsync();

            return View(members);
        }

        // DETAILS D'UN MEMBRE
        public async Task<IActionResult> Details(
            int? teamId,
            int? userId)
        {
            if (teamId == null || userId == null)
                return NotFound();

            var member = await AccessibleMembers()
                .FirstOrDefaultAsync(tm =>
                    tm.TeamId == teamId &&
                    tm.UserId == userId);

            if (member == null)
                return NotFound();

            return View(member);
        }

        // FORMULAIRE DE CREATION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(int? teamId)
        {
            if (teamId.HasValue)
            {
                if (!await CanManageTeam(teamId.Value))
                    return NotFound();
            }

            var member = new TeamMember
            {
                TeamId = teamId ?? 0,
                Role = "Member"
            };

            await LoadLists(member.TeamId, member.UserId);

            return View(member);
        }

        // AJOUTER UN MEMBRE
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(TeamMember member)
        {
            bool canManage = await CanManageTeam(member.TeamId);

            if (!canManage)
            {
                ModelState.AddModelError(
                    "TeamId",
                    "Vous ne pouvez pas gérer cette équipe."
                );
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == member.UserId &&
                    u.IsActive);

            if (user == null)
            {
                ModelState.AddModelError(
                    "UserId",
                    "Utilisateur invalide ou inactif."
                );
            }

            if (!IsValidRole(member.Role))
            {
                ModelState.AddModelError(
                    "Role",
                    "Le rôle sélectionné est invalide."
                );
            }

            bool alreadyExists = await _context.TeamMembers
                .AnyAsync(tm =>
                    tm.TeamId == member.TeamId &&
                    tm.UserId == member.UserId);

            if (alreadyExists)
            {
                ModelState.AddModelError(
                    "",
                    "Cet utilisateur appartient déjà à cette équipe."
                );
            }

            if (member.Role == "TeamLead")
            {
                bool hasTeamLead = await _context.TeamMembers
                    .AnyAsync(tm =>
                        tm.TeamId == member.TeamId &&
                        tm.Role == "TeamLead");

                if (hasTeamLead)
                {
                    ModelState.AddModelError(
                        "Role",
                        "Cette équipe possède déjà un chef d'équipe."
                    );
                }
            }

            if (ModelState.IsValid && user != null && canManage)
            {
                member.JoinedAt = DateTime.UtcNow;

                _context.TeamMembers.Add(member);

                var teamName = await _context.Teams
                    .Where(t => t.TeamId == member.TeamId)
                    .Select(t => t.Name)
                    .FirstOrDefaultAsync();

                _context.Notifications.Add(new Notification
                {
                    UserId = member.UserId,
                    Title = "Nouvelle équipe",
                    Message = $"Vous avez été ajouté à l'équipe {teamName}.",
                    Type = "Team",
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                });

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Le membre a été ajouté et une notification lui a été envoyée.";

                return RedirectToAction(
                    "Details",
                    "Teams",
                    new { id = member.TeamId }
                );
            }

            await LoadLists(member.TeamId, member.UserId);

            return View(member);
        }

        // FORMULAIRE DE MODIFICATION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(
            int? teamId,
            int? userId)
        {
            if (teamId == null || userId == null)
                return NotFound();

            if (!await CanManageTeam(teamId.Value))
                return NotFound();

            var member = await _context.TeamMembers
                .Include(tm => tm.Team)
                .Include(tm => tm.User)
                .FirstOrDefaultAsync(tm =>
                    tm.TeamId == teamId &&
                    tm.UserId == userId);

            if (member == null)
                return NotFound();

            return View(member);
        }

        // MODIFIER LE ROLE
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(
            int teamId,
            int userId,
            TeamMember member)
        {
            if (teamId != member.TeamId ||
                userId != member.UserId)
            {
                return NotFound();
            }

            if (!await CanManageTeam(teamId))
                return NotFound();

            var existingMember = await _context.TeamMembers
                .Include(tm => tm.Team)
                .Include(tm => tm.User)
                .FirstOrDefaultAsync(tm =>
                    tm.TeamId == teamId &&
                    tm.UserId == userId);

            if (existingMember == null)
                return NotFound();

            if (!IsValidRole(member.Role))
            {
                ModelState.AddModelError(
                    "Role",
                    "Le rôle sélectionné est invalide."
                );
            }

            if (member.Role == "TeamLead")
            {
                bool anotherTeamLeadExists =
                    await _context.TeamMembers.AnyAsync(tm =>
                        tm.TeamId == teamId &&
                        tm.UserId != userId &&
                        tm.Role == "TeamLead");

                if (anotherTeamLeadExists)
                {
                    ModelState.AddModelError(
                        "Role",
                        "Cette équipe possède déjà un chef d'équipe."
                    );
                }
            }

            if (ModelState.IsValid)
            {
                existingMember.Role = member.Role;

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Le rôle du membre a été modifié avec succès.";

                return RedirectToAction(
                    "Details",
                    "Teams",
                    new { id = teamId }
                );
            }

            existingMember.Role = member.Role;

            return View(existingMember);
        }

        // CONFIRMATION DE SUPPRESSION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Delete(
            int? teamId,
            int? userId)
        {
            if (teamId == null || userId == null)
                return NotFound();

            if (!await CanManageTeam(teamId.Value))
                return NotFound();

            var member = await _context.TeamMembers
                .Include(tm => tm.Team)
                .Include(tm => tm.User)
                .FirstOrDefaultAsync(tm =>
                    tm.TeamId == teamId &&
                    tm.UserId == userId);

            if (member == null)
                return NotFound();

            return View(member);
        }

        // SUPPRIMER UN MEMBRE
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> DeleteConfirmed(
            int teamId,
            int userId)
        {
            if (!await CanManageTeam(teamId))
                return NotFound();

            var member = await _context.TeamMembers
                .FindAsync(teamId, userId);

            if (member == null)
                return NotFound();

            _context.TeamMembers.Remove(member);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Le membre a été retiré de l'équipe.";

            return RedirectToAction(
                "Details",
                "Teams",
                new { id = teamId }
            );
        }
    }
}
