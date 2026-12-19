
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
    public class RecommendationsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public RecommendationsController(SkillBridgeDbContext context)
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

        private bool IsAdmin => User.IsInRole("Admin");

        private async Task LoadUsers(
            int? selectedUser = null,
            int? selectedRecommendedUser = null)
        {
            var users = await _context.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewBag.UserId = new SelectList(
                users, "UserId", "FullName", selectedUser);

            ViewBag.RecommendedUserId = new SelectList(
                users, "UserId", "FullName", selectedRecommendedUser);
        }

        private async Task ValidateRecommendation(
            Recommendation recommendation,
            int? currentId = null)
        {
            bool userExists = await _context.Users.AnyAsync(u =>
                u.UserId == recommendation.UserId && u.IsActive);

            bool recommendedUserExists = await _context.Users.AnyAsync(u =>
                u.UserId == recommendation.RecommendedUserId && u.IsActive);

            if (!userExists)
                ModelState.AddModelError(
                    "UserId", "Utilisateur invalide ou inactif.");

            if (!recommendedUserExists)
                ModelState.AddModelError(
                    "RecommendedUserId",
                    "Utilisateur recommandé invalide ou inactif.");

            if (recommendation.UserId == recommendation.RecommendedUserId)
                ModelState.AddModelError(
                    "RecommendedUserId",
                    "Un utilisateur ne peut pas se recommander lui-même.");

            if (recommendation.MatchScore < 0 ||
                recommendation.MatchScore > 100)
            {
                ModelState.AddModelError(
                    "MatchScore",
                    "Le score doit être compris entre 0 et 100.");
            }

            bool duplicate = await _context.Recommendations.AnyAsync(r =>
                r.UserId == recommendation.UserId &&
                r.RecommendedUserId == recommendation.RecommendedUserId &&
                (!currentId.HasValue ||
                 r.RecommendationId != currentId.Value));

            if (duplicate)
                ModelState.AddModelError(
                    "RecommendedUserId",
                    "Cette recommandation existe déjà.");
        }

        private async Task<Recommendation?> FindAccessibleRecommendation(int id)
        {
            var recommendation = await _context.Recommendations
                .Include(r => r.User)
                .Include(r => r.RecommendedUser)
                .FirstOrDefaultAsync(r => r.RecommendationId == id);

            if (recommendation == null)
                return null;

            if (!IsAdmin && recommendation.UserId != CurrentUserId)
                return null;

            return recommendation;
        }

        // GET: Recommendations
        public async Task<IActionResult> Index()
        {
            var recommendations = await _context.Recommendations
                .Include(r => r.User)
                .Include(r => r.RecommendedUser)
                .AsNoTracking()
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(recommendations);
        }

        // GET: Recommendations/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var recommendation = await _context.Recommendations
                .Include(r => r.User)
                .Include(r => r.RecommendedUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RecommendationId == id);

            if (recommendation == null)
                return NotFound();

            return View(recommendation);
        }

        // GET: Recommendations/Create
        public async Task<IActionResult> Create()
        {
            if (CurrentUserId == null)
                return Forbid();

            if (IsAdmin)
                await LoadUsers();

            return View();
        }

        // POST: Recommendations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("UserId,RecommendedUserId,MatchScore,Reason")]
            Recommendation recommendation)
        {
            if (CurrentUserId == null)
                return Forbid();

            if (!IsAdmin)
            {
                recommendation.UserId = CurrentUserId.Value;
                ModelState.Remove(nameof(Recommendation.UserId));
            }

            await ValidateRecommendation(recommendation);

            if (!ModelState.IsValid)
            {
                if (IsAdmin)
                    await LoadUsers(
                        recommendation.UserId,
                        recommendation.RecommendedUserId);

                return View(recommendation);
            }

            recommendation.CreatedAt = DateTime.UtcNow;

            _context.Recommendations.Add(recommendation);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Recommandation créée avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Recommendations/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var recommendation =
                await FindAccessibleRecommendation(id.Value);

            if (recommendation == null)
                return NotFound();

            if (IsAdmin)
                await LoadUsers(
                    recommendation.UserId,
                    recommendation.RecommendedUserId);
            else
                await LoadUsers(
                    selectedRecommendedUser: recommendation.RecommendedUserId);

            return View(recommendation);
        }

        // POST: Recommendations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("RecommendationId,UserId,RecommendedUserId,MatchScore,Reason")]
            Recommendation input)
        {
            if (id != input.RecommendationId)
                return NotFound();

            var existing = await _context.Recommendations
                .FirstOrDefaultAsync(r => r.RecommendationId == id);

            if (existing == null)
                return NotFound();

            if (!IsAdmin && existing.UserId != CurrentUserId)
                return Forbid();

            if (!IsAdmin)
            {
                input.UserId = existing.UserId;
                ModelState.Remove(nameof(Recommendation.UserId));
            }

            await ValidateRecommendation(input, id);

            if (!ModelState.IsValid)
            {
                if (IsAdmin)
                    await LoadUsers(
                        input.UserId,
                        input.RecommendedUserId);
                else
                    await LoadUsers(
                        selectedRecommendedUser: input.RecommendedUserId);

                return View(input);
            }

            if (IsAdmin)
                existing.UserId = input.UserId;

            existing.RecommendedUserId = input.RecommendedUserId;
            existing.MatchScore = input.MatchScore;
            existing.Reason = input.Reason;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Recommandation modifiée avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Recommendations/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var recommendation =
                await FindAccessibleRecommendation(id.Value);

            if (recommendation == null)
                return NotFound();

            return View(recommendation);
        }

        // POST: Recommendations/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var recommendation =
                await FindAccessibleRecommendation(id);

            if (recommendation == null)
                return NotFound();

            _context.Recommendations.Remove(recommendation);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Recommandation supprimée avec succès.";

            return RedirectToAction(nameof(Index));
        }
    }
}
