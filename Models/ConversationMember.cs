using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class ConversationMember
    {
        [Required]
        public int ConversationId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "Member";

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LeftAt { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsMuted { get; set; }

        [ValidateNever]
        public Conversation Conversation { get; set; } = null!;

        [ValidateNever]
        public User User { get; set; } = null!;
    }
}
