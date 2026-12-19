
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class Meeting
    {
        [Key]
        public int MeetingId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Required]
        [StringLength(30)]
        public string MeetingType { get; set; } = "Team";

        [Required]
        public DateTime StartAt { get; set; }

        [Range(15, 480)]
        public int DurationMinutes { get; set; } = 60;

        [StringLength(2000)]
        public string? Agenda { get; set; }

        [StringLength(4000)]
        public string? Notes { get; set; }

        [StringLength(4000)]
        public string? Decisions { get; set; }

        [StringLength(1000)]
        public string? MeetingLink { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Scheduled";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public int ProjectId { get; set; }

        [ValidateNever]
        public Project Project { get; set; } = null!;

        [Required]
        public int OrganizerId { get; set; }

        [ValidateNever]
        public User Organizer { get; set; } = null!;

        public ICollection<MeetingParticipant> Participants { get; set; }
            = new List<MeetingParticipant>();
    }
}
