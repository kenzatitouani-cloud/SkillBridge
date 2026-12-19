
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
    public class UserSkillsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public UserSkillsController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId) ? userId : 0;

        private bool IsAdmin => User.IsInRole("Admin");

        private bool CanManageUser(int userId)
        {
            return IsAdmin || userId == CurrentUserId;
        }

        // LISTE DES COMPETENCES ASSOCIEES
        public async Task<IActionResult> Index()
        {
            var query = _context.UserSkills
                .Include(us => us.User)
                .Include(us => us.Skill)
                .AsNoTracking();

            if (!IsAdmin)
            {
                query = query.Where(us => us.UserId == CurrentUserId);
            }

            var userSkills = await query
                .OrderBy(us => us.User.FullName)
                .ThenBy(us => us.Skill.Name)
                .ToListAsync();

            return View(userSkills);
        }

        // DETAILS
        public async Task<IActionResult> Details(int? userId, int? skillId)
        {
            if (userId == null || skillId == null)
                return NotFound();

            if (!CanManageUser(userId.Value))
                return Forbid();

            var userSkill = await _context.UserSkills
                .Include(us => us.User)
                .Include(us => us.Skill)
                .AsNoTracking()
                .FirstOrDefaultAsync(us =>
                    us.UserId == userId &&
                    us.SkillId == skillId);

            if (userSkill == null)
                return NotFound();

            return View(userSkill);
        }

        // AFFICHER LE FORMULAIRE
        public async Task<IActionResult> Create()
        {
            if (CurrentUserId <= 0)
                return Forbid();

            await LoadLists(IsAdmin ? null : CurrentUserId);

            return View();
        }

        // ENREGISTRER UNE ASSOCIATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("UserId,SkillId,Level")] UserSkill userSkill)
        {
            // Un membre ne peut ajouter une compétence qu'à son profil.
            if (!IsAdmin)
            {
                userSkill.UserId = CurrentUserId;
            }

            bool userExists = await _context.Users
                .AnyAsync(u => u.UserId == userSkill.UserId);

            bool skillExists = await _context.Skills
                .AnyAsync(s => s.SkillId == userSkill.SkillId);

            if (!userExists || !skillExists)
            {
                ModelState.AddModelError("",
                    "Utilisateur ou compétence invalide.");
            }

            bool duplicate = await _context.UserSkills.AnyAsync(us =>
                us.UserId == userSkill.UserId &&
                us.SkillId == userSkill.SkillId);

            if (duplicate)
            {
                ModelState.AddModelError("",
                    "Cette compétence est déjà associée à cet utilisateur.");
            }

            if (!IsValidLevel(userSkill.Level))
            {
                ModelState.AddModelError("Level",
                    "Veuillez choisir un niveau valide.");
            }

            if (ModelState.IsValid)
            {
                _context.UserSkills.Add(userSkill);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Compétence ajoutée au profil avec succès.";

                return RedirectToAction(nameof(Index));
            }

            await LoadLists(IsAdmin ? null : CurrentUserId);

            return View(userSkill);
        }

        // MODIFIER LE NIVEAU
        public async Task<IActionResult> Edit(int? userId, int? skillId)
        {
            if (userId == null || skillId == null)
                return NotFound();

            if (!CanManageUser(userId.Value))
                return Forbid();

            var userSkill = await _context.UserSkills.FindAsync(
                userId, skillId);

            if (userSkill == null)
                return NotFound();

            await LoadLists(userSkill.UserId);

            return View(userSkill);
        }

        // ENREGISTRER LE NOUVEAU NIVEAU
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int userId, int skillId, string level)
        {
            if (!CanManageUser(userId))
                return Forbid();

            var userSkill = await _context.UserSkills.FindAsync(
                userId, skillId);

            if (userSkill == null)
                return NotFound();

            if (!IsValidLevel(level))
            {
                ModelState.AddModelError("Level",
                    "Veuillez choisir un niveau valide.");

                await LoadLists(userSkill.UserId);

                return View(userSkill);
            }

            userSkill.Level = level;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Niveau de compétence modifié avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // AFFICHER LA CONFIRMATION DE SUPPRESSION
        public async Task<IActionResult> Delete(int? userId, int? skillId)
        {
            if (userId == null || skillId == null)
                return NotFound();

            if (!CanManageUser(userId.Value))
                return Forbid();

            var userSkill = await _context.UserSkills
                .Include(us => us.User)
                .Include(us => us.Skill)
                .FirstOrDefaultAsync(us =>
                    us.UserId == userId &&
                    us.SkillId == skillId);

            if (userSkill == null)
                return NotFound();

            return View(userSkill);
        }

        // SUPPRIMER
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int userId, int skillId)
        {
            if (!CanManageUser(userId))
                return Forbid();

            var userSkill = await _context.UserSkills.FindAsync(
                userId, skillId);

            if (userSkill == null)
                return NotFound();

            _context.UserSkills.Remove(userSkill);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Compétence retirée du profil avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // CHARGER LES LISTES DEROULANTES
        private async Task LoadLists(int? selectedUserId = null)
        {
            var usersQuery = _context.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .AsQueryable();

            if (selectedUserId.HasValue)
            {
                usersQuery = usersQuery
                    .Where(u => u.UserId == selectedUserId.Value)
                    .OrderBy(u => u.FullName);
            }

            var users = await usersQuery.ToListAsync();

            ViewBag.UserId = new SelectList(
                users,
                "UserId",
                "FullName",
                selectedUserId);

            ViewBag.SkillId = new SelectList(
                await _context.Skills
                    .AsNoTracking()
                    .OrderBy(s => s.Name)
                    .ToListAsync(),
                "SkillId",
                "Name");
        }

        private static bool IsValidLevel(string? level)
        {
            return level == "Beginner"
                || level == "Intermediate"
                || level == "Advanced";
        }
    }
}
