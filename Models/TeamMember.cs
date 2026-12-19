
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class TeamMember
    {
        // Clé primaire composée : TeamId + UserId
        public int TeamId { get; set; }

        public int UserId { get; set; }

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(50)]
        public string Role { get; set; } = "Member";

        // Équipe associée
        [ValidateNever]
        public Team Team { get; set; } = null!;

        // Utilisateur associé
        [ValidateNever]
        public User User { get; set; } = null!;
    }
}
