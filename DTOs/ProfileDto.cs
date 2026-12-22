using System;
using System.Collections.Generic;

namespace SkillBridge.DTOs
{
    public class ProfileDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;

        public string? Bio { get; set; }
        public string? Education { get; set; }
        public string? Location { get; set; }

        public string? ProfilePictureUrl { get; set; }
        public bool HasCv { get; set; }

        public string? Experience { get; set; }
        public string? Specialty { get; set; }
        public string? PortfolioUrl { get; set; }
        public string? Availability { get; set; }
        public string? RateType { get; set; }
        public decimal? DesiredRate { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<ProfileSkillDto> Skills { get; set; } = new();
    }

    public class ProfileSkillDto
    {
        public int SkillId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string Level { get; set; } = string.Empty;
    }

    public class ProfileUpdateDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.EmailAddress]
        public string Email { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.StringLength(500)]
        public string? Bio { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        public string? Education { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        public string? Location { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(2000)]
        public string? Experience { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(150)]
        public string? Specialty { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(500)]
        [System.ComponentModel.DataAnnotations.Url(
            ErrorMessage = "Veuillez saisir une adresse URL valide.")]
        public string? PortfolioUrl { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        public string? Availability { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(30)]
        public string? RateType { get; set; }

        [System.ComponentModel.DataAnnotations.Range(
            typeof(decimal), "0", "1000000",
            ErrorMessage = "Le tarif doit être compris entre 0 et 1 000 000 DH.")]
        public decimal? DesiredRate { get; set; }
    }
}
