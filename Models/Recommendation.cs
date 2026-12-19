
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class Recommendation
    {
        [Key]
        public int RecommendationId { get; set; }

        // Utilisateur qui reçoit la recommandation
        [Required]
        public int UserId { get; set; }

        // Utilisateur recommandé
        [Required]
        public int RecommendedUserId { get; set; }

        [Range(0, 100)]
        public double MatchScore { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Relations avec les utilisateurs
        [ValidateNever]
        public User User { get; set; } = null!;

        [ValidateNever]
        public User RecommendedUser { get; set; } = null!;
    }
}
