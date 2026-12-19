
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class ProjectTask
    {
        [Key]
        public int TaskId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? DueDate { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "ToDo";

        // Projet concerné
        [Required]
        public int ProjectId { get; set; }

        [ValidateNever]
        public Project Project { get; set; } = null!;

        // Utilisateur responsable (facultatif)
        public int? AssignedUserId { get; set; }

        [ValidateNever]
        public User? AssignedUser { get; set; }
    }
}
