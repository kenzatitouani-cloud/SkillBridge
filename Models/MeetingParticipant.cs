
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class MeetingParticipant
    {
        public int MeetingId { get; set; }

        public int UserId { get; set; }

        [Required]
        [StringLength(30)]
        public string InvitationStatus { get; set; } = "Invited";

        public bool HasAttended { get; set; } = false;

        public DateTime? JoinedAt { get; set; }

        [ValidateNever]
        public Meeting Meeting { get; set; } = null!;

        [ValidateNever]
        public User User { get; set; } = null!;
    }
}
