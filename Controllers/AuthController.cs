
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SkillBridge.Data;
using SkillBridge.Models;
using SkillBridge.Services;
using SkillBridge.ViewModels;

namespace SkillBridge.Controllers
{
    public class AuthController : Controller
    {
        private readonly SkillBridgeDbContext _context;
        private readonly JwtService _jwtService;
        private readonly PasswordHasher<User> _passwordHasher;

        public AuthController(
            SkillBridgeDbContext context,
            JwtService jwtService)
        {
            _context = context;
            _jwtService = jwtService;
            _passwordHasher = new PasswordHasher<User>();
        }

        // ==========================================
        // PAGE D'INSCRIPTION
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // ==========================================
        // INSCRIPTION MVC
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterRequest request)
        {
            if (!ModelState.IsValid)
                return View(request);

            var email = request.Email.Trim().ToLowerInvariant();

            var exists = await _context.Users
                .AnyAsync(u => u.Email.ToLower() == email);

            if (exists)
            {
                ModelState.AddModelError(
                    "Email",
                    "Cette adresse email est déjà utilisée.");

                return View(request);
            }

            var user = new User
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Bio = request.Bio,
                Education = request.Education,
                Location = request.Location,
                Role = "Member",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash =
                _passwordHasher.HashPassword(user, request.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Votre compte a été créé. Vous pouvez maintenant vous connecter.";

            return RedirectToAction(nameof(Login));
        }

        // ==========================================
        // INSCRIPTION API
        // ==========================================

        [HttpPost("api/auth/register")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterApi(
            [FromBody] RegisterRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var email = request.Email.Trim().ToLowerInvariant();

            var exists = await _context.Users
                .AnyAsync(u => u.Email.ToLower() == email);

            if (exists)
            {
                return Conflict(new
                {
                    message = "Cette adresse email est déjà utilisée."
                });
            }

            var user = new User
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Bio = request.Bio,
                Education = request.Education,
                Location = request.Location,
                Role = "Member",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash =
                _passwordHasher.HashPassword(user, request.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Compte créé avec succès.",
                userId = user.UserId
            });
        }

        // ==========================================
        // PAGE DE CONNEXION
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        // ==========================================
        // CONNEXION MVC
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginRequest request)
        {
            if (!ModelState.IsValid)
                return View(request);

            var email = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == email);

            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(
                    "",
                    "Email ou mot de passe incorrect.");

                return View(request);
            }

            var verification =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    request.Password);

            if (verification == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    "",
                    "Email ou mot de passe incorrect.");

                return View(request);
            }

            if (verification ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash =
                    _passwordHasher.HashPassword(
                        user,
                        request.Password);

                await _context.SaveChangesAsync();
            }

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.FullName),

                new Claim(
                    ClaimTypes.Email,
                    user.Email),

                new Claim(
                    ClaimTypes.Role,
                    user.Role)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal);

            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // CONNEXION API : GÉNÉRATION JWT
        // ==========================================

        [HttpPost("api/auth/login")]
        [AllowAnonymous]
        public async Task<IActionResult> LoginApi(
            [FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var email = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == email);

            if (user == null || !user.IsActive)
            {
                return Unauthorized(new
                {
                    message = "Email ou mot de passe incorrect."
                });
            }

            var verification =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    request.Password);

            if (verification == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Email ou mot de passe incorrect."
                });
            }

            if (verification ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash =
                    _passwordHasher.HashPassword(
                        user,
                        request.Password);

                await _context.SaveChangesAsync();
            }

            var token = _jwtService.GenerateToken(user);

            return Ok(new
            {
                message = "Connexion réussie.",
                token = token,
                tokenType = "Bearer",
                user = new
                {
                    user.UserId,
                    user.FullName,
                    user.Email,
                    user.Role
                }
            });
        }

        // ==========================================
        // DÉCONNEXION MVC
        // ==========================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction(nameof(Login));
        }

        // ==========================================
        // PAGE ACCÈS REFUSÉ
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ==========================================
        // TEST JWT PROTÉGÉ
        // ==========================================

        [HttpGet("api/auth/me")]
        [Authorize(AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme)]
        public IActionResult Me()
        {
            return Ok(new
            {
                userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier),

                fullName = User.Identity?.Name,

                email = User.FindFirstValue(
                    ClaimTypes.Email),

                role = User.FindFirstValue(
                    ClaimTypes.Role)
            });
        }
    }
}
