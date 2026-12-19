
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class Project
    {
        [Key]
        public int ProjectId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? Deadline { get; set; }

        // Planification
        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        // Organisation du projet
        [StringLength(2000)]
        public string? Objectives { get; set; }

        [StringLength(2000)]
        public string? Deliverables { get; set; }

        // Informations financières (accès à contrôler)
        [Range(0, 100000000)]
        public decimal? EstimatedBudget { get; set; }

        [Range(0, 100000000)]
        public decimal? AgreedFees { get; set; }

        [StringLength(1000)]
        public string? PaymentTerms { get; set; }

        public string Status { get; set; } = "Open";

        public int OwnerId { get; set; }

        // Utilisateur propriétaire du projet
        [ValidateNever]
        public User Owner { get; set; } = null!;

        // Compétences associées au projet
        public ICollection<ProjectSkill> ProjectSkills { get; set; }
            = new List<ProjectSkill>();
    }
}
