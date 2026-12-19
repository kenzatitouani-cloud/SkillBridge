
using System.ComponentModel.DataAnnotations;

namespace SkillBridge.ViewModels
{
    public class RegisterRequest
    {
        [Required(ErrorMessage = "Le nom complet est obligatoire.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'email est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse email invalide.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(128, MinimumLength = 8,
            ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "La confirmation est obligatoire.")]
        [Compare(nameof(Password),
            ErrorMessage = "Les mots de passe ne correspondent pas.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Bio { get; set; }

        [StringLength(100)]
        public string? Education { get; set; }

        [StringLength(100)]
        public string? Location { get; set; }
    }
}
