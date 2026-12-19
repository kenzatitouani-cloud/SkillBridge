
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SkillBridge.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Bio { get; set; }

        [StringLength(100)]
        public string? Education { get; set; }

        [StringLength(30)]
        public string Role { get; set; } = "Member";

        public bool IsActive { get; set; } = true;

        [StringLength(500)]
        public string? ProfilePictureUrl { get; set; }

        [StringLength(100)]
        public string? Location { get; set; }

        [StringLength(500)]
        public string? CvFilePath { get; set; }

        // Informations professionnelles

        [StringLength(2000)]
        public string? Experience { get; set; }

        [StringLength(150)]
        public string? Specialty { get; set; }

        [StringLength(500)]
        [Url(ErrorMessage = "Veuillez saisir une adresse URL valide.")]
        public string? PortfolioUrl { get; set; }

        [StringLength(100)]
        public string? Availability { get; set; }

        [StringLength(30)]
        public string? RateType { get; set; }

        [Range(0, 1000000, ErrorMessage = "Le tarif doit être compris entre 0 et 1 000 000 DH.")]
        public decimal? DesiredRate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<UserSkill> UserSkills { get; set; }
            = new List<UserSkill>();
    }
}
