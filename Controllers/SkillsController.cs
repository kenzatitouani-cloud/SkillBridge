
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class SkillsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public SkillsController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        // GET: Skills
        // Tous les utilisateurs connectés peuvent consulter.
        public async Task<IActionResult> Index()
        {
            var skills = await _context.Skills
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(skills);
        }

        // GET: Skills/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var skill = await _context.Skills
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SkillId == id);

            if (skill == null)
                return NotFound();

            return View(skill);
        }

        // GET: Skills/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Skills/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("Name,Category")] Skill skill)
        {
            bool nameExists = await _context.Skills
                .AnyAsync(s => s.Name == skill.Name);

            if (nameExists)
            {
                ModelState.AddModelError(
                    "Name",
                    "Cette compétence existe déjà.");
            }

            if (!ModelState.IsValid)
                return View(skill);

            _context.Skills.Add(skill);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Compétence ajoutée avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Skills/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var skill = await _context.Skills.FindAsync(id);

            if (skill == null)
                return NotFound();

            return View(skill);
        }

        // POST: Skills/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("SkillId,Name,Category")] Skill input)
        {
            if (id != input.SkillId)
                return NotFound();

            bool nameExists = await _context.Skills
                .AnyAsync(s => s.Name == input.Name
                            && s.SkillId != id);

            if (nameExists)
            {
                ModelState.AddModelError(
                    "Name",
                    "Cette compétence existe déjà.");
            }

            if (!ModelState.IsValid)
                return View(input);

            var skill = await _context.Skills.FindAsync(id);

            if (skill == null)
                return NotFound();

            skill.Name = input.Name;
            skill.Category = input.Category;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Compétence modifiée avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Skills/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var skill = await _context.Skills
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SkillId == id);

            if (skill == null)
                return NotFound();

            return View(skill);
        }

        // POST: Skills/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var skill = await _context.Skills.FindAsync(id);

            if (skill == null)
                return NotFound();

            bool isUsed = await _context.UserSkills
                .AnyAsync(us => us.SkillId == id)
                || await _context.ProjectSkills
                .AnyAsync(ps => ps.SkillId == id);

            if (isUsed)
            {
                TempData["Error"] =
                    "Impossible de supprimer cette compétence : elle est utilisée par un utilisateur ou un projet.";

                return RedirectToAction(nameof(Index));
            }

            _context.Skills.Remove(skill);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Compétence supprimée avec succès.";

            return RedirectToAction(nameof(Index));
        }
    }
}
