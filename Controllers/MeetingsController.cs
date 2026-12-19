using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class MeetingsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public MeetingsController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        // =========================================
        // UTILISATEUR CONNECTE
        // =========================================

        private int CurrentUserId
        {
            get
            {
                var claim = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                return int.TryParse(claim, out int id) ? id : 0;
            }
        }

        private bool IsAdmin =>
            User.IsInRole("Admin");

        private bool IsProjectOwner =>
            User.IsInRole("ProjectOwner");

        // =========================================
        // REUNIONS ACCESSIBLES
        // =========================================

        private IQueryable<Meeting> AccessibleMeetings()
        {
            var query = _context.Meetings.AsQueryable();

            if (IsAdmin)
                return query;

            if (IsProjectOwner)
            {
                return query.Where(m =>
                    m.Project.OwnerId == CurrentUserId);
            }

            return query.Where(m =>
                m.Participants.Any(p =>
                    p.UserId == CurrentUserId));
        }

        // =========================================
        // VERIFIER LE DROIT DE GERER UN PROJET
        // =========================================

        private async Task<bool> CanManageProject(int projectId)
        {
            if (IsAdmin)
            {
                return await _context.Projects
                    .AnyAsync(p => p.ProjectId == projectId);
            }

            if (IsProjectOwner)
            {
                return await _context.Projects.AnyAsync(p =>
                    p.ProjectId == projectId &&
                    p.OwnerId == CurrentUserId);
            }

            return false;
        }

        // =========================================
        // CHARGER LES PROJETS DISPONIBLES
        // =========================================

        private async Task LoadProjects(int? selectedProjectId = null)
        {
            var query = _context.Projects.AsQueryable();

            if (!IsAdmin)
            {
                query = query.Where(p =>
                    p.OwnerId == CurrentUserId);
            }

            var projects = await query
                .OrderBy(p => p.Title)
                .ToListAsync();

            ViewBag.ProjectId = new SelectList(
                projects,
                "ProjectId",
                "Title",
                selectedProjectId);
        }

        // =========================================
        // CHARGER LES MEMBRES DES EQUIPES DU PROJET
        // =========================================

        private async Task LoadEligibleUsers(
            int projectId,
            List<int>? selectedUserIds = null)
        {
            var users = await _context.TeamMembers
                .Where(tm =>
                    tm.Team.ProjectId == projectId &&
                    tm.User.IsActive)
                .Select(tm => tm.User)
                .Distinct()
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewBag.EligibleUsers = users;

            ViewBag.SelectedUserIds =
                selectedUserIds ?? new List<int>();
        }

        // =========================================
        // CREER UNE NOTIFICATION
        // =========================================

        private void AddNotification(
            int userId,
            string title,
            string message,
            string type)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            });
        }

        // =========================================
        // LISTE DES REUNIONS
        // =========================================

        public async Task<IActionResult> Index()
        {
            var meetings = await AccessibleMeetings()
                .Include(m => m.Project)
                .Include(m => m.Organizer)
                .Include(m => m.Participants)
                .OrderByDescending(m => m.StartAt)
                .ToListAsync();

            return View(meetings);
        }

        // =========================================
        // DETAILS D'UNE REUNION
        // =========================================

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var meeting = await AccessibleMeetings()
                .Include(m => m.Project)
                .Include(m => m.Organizer)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(m =>
                    m.MeetingId == id);

            if (meeting == null)
                return NotFound();

            return View(meeting);
        }

        // =========================================
        // FORMULAIRE DE CREATION
        // =========================================

        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(int? projectId)
        {
            await LoadProjects(projectId);

            if (projectId.HasValue &&
                await CanManageProject(projectId.Value))
            {
                await LoadEligibleUsers(projectId.Value);
            }
            else
            {
                ViewBag.EligibleUsers = new List<User>();
                ViewBag.SelectedUserIds = new List<int>();
            }

            var meeting = new Meeting
            {
                StartAt = DateTime.Now.AddDays(1),
                DurationMinutes = 60,
                MeetingType = "Team",
                Status = "Scheduled"
            };

            if (projectId.HasValue &&
                await CanManageProject(projectId.Value))
            {
                meeting.ProjectId = projectId.Value;
            }

            return View(meeting);
        }

        // =========================================
        // ENREGISTRER UNE NOUVELLE REUNION
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(
            Meeting meeting,
            List<int>? selectedUserIds)
        {
            ModelState.Remove(nameof(Meeting.OrganizerId));
            ModelState.Remove(nameof(Meeting.CreatedAt));

            if (!await CanManageProject(meeting.ProjectId))
            {
                return Forbid();
            }

            if (meeting.StartAt <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(Meeting.StartAt),
                    "La date de la rÃ©union doit Ãªtre dans le futur.");
            }

            var selectedIds = (selectedUserIds ?? new List<int>())
                .Distinct()
                .ToList();

            var eligibleIds = await _context.TeamMembers
                .Where(tm =>
                    tm.Team.ProjectId == meeting.ProjectId &&
                    tm.User.IsActive)
                .Select(tm => tm.UserId)
                .Distinct()
                .ToListAsync();

            if (selectedIds.Except(eligibleIds).Any())
            {
                ModelState.AddModelError(
                    "",
                    "Certains participants ne font pas partie des Ã©quipes de ce projet.");
            }

            if (ModelState.IsValid)
            {
                meeting.OrganizerId = CurrentUserId;
                meeting.CreatedAt = DateTime.UtcNow;
                meeting.Status = "Scheduled";

                _context.Meetings.Add(meeting);

                await _context.SaveChangesAsync();

                foreach (var userId in selectedIds)
                {
                    _context.MeetingParticipants.Add(
                        new MeetingParticipant
                        {
                            MeetingId = meeting.MeetingId,
                            UserId = userId,
                            InvitationStatus = "Invited",
                            HasAttended = false
                        });

                    AddNotification(
                        userId,
                        "Invitation Ã  une rÃ©union",
                        $"Vous Ãªtes invitÃ© Ã  la rÃ©union Â« {meeting.Title} Â».",
                        "Meeting");
                }

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "La rÃ©union a Ã©tÃ© crÃ©Ã©e et les invitations envoyÃ©es.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = meeting.MeetingId });
            }

            await LoadProjects(meeting.ProjectId);
            await LoadEligibleUsers(meeting.ProjectId, selectedIds);

            return View(meeting);
        }

        // =========================================
        // FORMULAIRE DE MODIFICATION
        // =========================================

        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var meeting = await AccessibleMeetings()
                .Include(m => m.Participants)
                .FirstOrDefaultAsync(m =>
                    m.MeetingId == id);

            if (meeting == null)
                return NotFound();

            if (meeting.Status == "Cancelled")
            {
                TempData["Error"] =
                    "Une rÃ©union annulÃ©e ne peut plus Ãªtre modifiÃ©e.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = meeting.MeetingId });
            }

            await LoadProjects(meeting.ProjectId);

            await LoadEligibleUsers(
                meeting.ProjectId,
                meeting.Participants.Select(p => p.UserId).ToList());

            return View(meeting);
        }

        // =========================================
        // ENREGISTRER LES MODIFICATIONS
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(
            int id,
            Meeting meeting,
            List<int>? selectedUserIds)
        {
            if (id != meeting.MeetingId)
                return NotFound();

            var existing = await AccessibleMeetings()
                .Include(m => m.Participants)
                .FirstOrDefaultAsync(m =>
                    m.MeetingId == id);

            if (existing == null)
                return NotFound();

            if (existing.Status == "Cancelled")
                return BadRequest();

            // Ces informations restent celles de la rÃ©union existante.
            ModelState.Remove(nameof(Meeting.ProjectId));
            ModelState.Remove(nameof(Meeting.OrganizerId));
            ModelState.Remove(nameof(Meeting.CreatedAt));

            var selectedIds = (selectedUserIds ?? new List<int>())
                .Distinct()
                .ToList();

            var eligibleIds = await _context.TeamMembers
                .Where(tm =>
                    tm.Team.ProjectId == existing.ProjectId &&
                    tm.User.IsActive)
                .Select(tm => tm.UserId)
                .Distinct()
                .ToListAsync();

            if (selectedIds.Except(eligibleIds).Any())
            {
                ModelState.AddModelError(
                    "",
                    "Certains participants ne font pas partie des Ã©quipes de ce projet.");
            }

            if (ModelState.IsValid)
            {
                existing.Title = meeting.Title;
                existing.Description = meeting.Description;
                existing.MeetingType = meeting.MeetingType;
                existing.StartAt = meeting.StartAt;
                existing.DurationMinutes = meeting.DurationMinutes;
                existing.Agenda = meeting.Agenda;
                existing.Notes = meeting.Notes;
                existing.Decisions = meeting.Decisions;
                existing.MeetingLink = meeting.MeetingLink;

                var currentParticipants =
                    existing.Participants.ToList();

                foreach (var participant in currentParticipants)
                {
                    if (!selectedIds.Contains(participant.UserId))
                    {
                        _context.MeetingParticipants.Remove(participant);
                    }
                }

                foreach (var userId in selectedIds)
                {
                    if (!currentParticipants.Any(p =>
                        p.UserId == userId))
                    {
                        _context.MeetingParticipants.Add(
                            new MeetingParticipant
                            {
                                MeetingId = existing.MeetingId,
                                UserId = userId,
                                InvitationStatus = "Invited",
                                HasAttended = false
                            });

                        AddNotification(
                            userId,
                            "Invitation Ã  une rÃ©union",
                            $"Vous Ãªtes invitÃ© Ã  la rÃ©union Â« {existing.Title} Â».",
                            "Meeting");
                    }
                }

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "La rÃ©union a Ã©tÃ© modifiÃ©e avec succÃ¨s.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = existing.MeetingId });
            }

            meeting.ProjectId = existing.ProjectId;
            meeting.OrganizerId = existing.OrganizerId;

            await LoadProjects(existing.ProjectId);
            await LoadEligibleUsers(existing.ProjectId, selectedIds);

            return View(meeting);
        }

        // =========================================
        // REPONDRE A UNE INVITATION
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Respond(
            int id,
            string response)
        {
            var participant = await _context.MeetingParticipants
                .Include(p => p.Meeting)
                .FirstOrDefaultAsync(p =>
                    p.MeetingId == id &&
                    p.UserId == CurrentUserId);

            if (participant == null)
                return NotFound();

            if (participant.Meeting.Status == "Cancelled")
            {
                TempData["Error"] =
                    "Cette rÃ©union a Ã©tÃ© annulÃ©e.";

                return RedirectToAction(
                    nameof(Details),
                    new { id });
            }

            if (response != "Accepted" &&
                response != "Declined")
            {
                return BadRequest();
            }

            participant.InvitationStatus = response;

            AddNotification(
                participant.Meeting.OrganizerId,
                "RÃ©ponse Ã  une invitation",
                $"{User.Identity?.Name ?? "Un membre"} a rÃ©pondu Ã  l'invitation de la rÃ©union Â« {participant.Meeting.Title} Â» : " +
                (response == "Accepted" ? "AcceptÃ©e." : "DÃ©clinÃ©e."),
                "Meeting");

            await _context.SaveChangesAsync();

            TempData["Success"] =
                response == "Accepted"
                    ? "Vous avez acceptÃ© l'invitation."
                    : "Vous avez dÃ©clinÃ© l'invitation.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        // =========================================
        // ANNULER UNE REUNION
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Cancel(int id)
        {
            var meeting = await AccessibleMeetings()
                .Include(m => m.Participants)
                .FirstOrDefaultAsync(m =>
                    m.MeetingId == id);

            if (meeting == null)
                return NotFound();

            if (meeting.Status == "Cancelled")
            {
                TempData["Error"] =
                    "Cette rÃ©union est dÃ©jÃ  annulÃ©e.";

                return RedirectToAction(
                    nameof(Details),
                    new { id });
            }

            meeting.Status = "Cancelled";

            foreach (var participant in meeting.Participants)
            {
                AddNotification(
                    participant.UserId,
                    "RÃ©union annulÃ©e",
                    $"La rÃ©union Â« {meeting.Title} Â» a Ã©tÃ© annulÃ©e.",
                    "Meeting");
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "La rÃ©union a Ã©tÃ© annulÃ©e.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }
    }
}

