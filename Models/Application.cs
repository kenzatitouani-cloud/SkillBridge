using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class Application
    {
        [Key]
        public int ApplicationId { get; set; }

        [Required]
        public int ProjectId { get; set; }

        [Required]
        public int UserId { get; set; }

        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

        [StringLength(1000)]
        public string? CoverLetter { get; set; }

        [Required]
        public string Status { get; set; } = "Pending";

        [ValidateNever]
        public Project Project { get; set; } = null!;

        [ValidateNever]
        public User User { get; set; } = null!;
    }
}