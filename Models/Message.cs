using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class Message
    {
        [Key]
        public int MessageId { get; set; }

        public int? ConversationId { get; set; }

        [Required]
        public int SenderId { get; set; }

        // Nullable : un message de groupe n'a pas un destinataire unique.
        public int? ReceiverId { get; set; }

        [StringLength(2000)]
        public string Content { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;

        [StringLength(500)]
        public string? AttachmentPath { get; set; }

        [StringLength(255)]
        public string? AttachmentOriginalName { get; set; }

        [StringLength(150)]
        public string? AttachmentContentType { get; set; }

        public long? AttachmentSize { get; set; }

        [StringLength(20)]
        public string? AttachmentKind { get; set; }

        [ValidateNever]
        public User Sender { get; set; } = null!;

        [ValidateNever]
        public User? Receiver { get; set; }

        [ValidateNever]
        public Conversation? Conversation { get; set; }
    }
}