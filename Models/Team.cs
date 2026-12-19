
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class Team
    {
        [Key]
        public int TeamId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Projet associé à cette équipe
        [Required]
        public int ProjectId { get; set; }

        [ValidateNever]
        public Project Project { get; set; } = null!;

        // Membres de l'équipe
        [ValidateNever]
        public ICollection<TeamMember> TeamMembers { get; set; }
            = new List<TeamMember>();
    }
}
