using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

namespace SkillBridge.Models
{
    public class MessagingViewModel
    {
        public int CurrentUserId { get; set; }
        public int? SelectedUserId { get; set; }
        public string SelectedUserName { get; set; } = string.Empty;
        public string? SelectedUserProfilePictureUrl { get; set; }
        public string? SelectedUserRole { get; set; }
        public string? SelectedUserBio { get; set; }
        public string? SelectedUserLocation { get; set; }
        public string? SelectedUserSpecialty { get; set; }
        public string? SelectedUserAvailability { get; set; }
        public string? SelectedUserPortfolioUrl { get; set; }
        public int? SelectedConversationId { get; set; }
        public bool IsGroupConversation { get; set; }
        public string? SelectedGroupName { get; set; }
        public string? SelectedGroupImageUrl { get; set; }
        public int GroupMemberCount { get; set; }
        public bool IsCurrentUserGroupAdmin { get; set; }
        public List<GroupMemberViewModel> GroupMembers { get; set; } = new();
        public string SearchQuery { get; set; } = string.Empty;
        public string ConversationFilter { get; set; } = "all";
        public bool ShowContactInfo { get; set; }
        public List<MessagingContactViewModel> Contacts { get; set; } = new();
        public List<MessagingGroupViewModel> Groups { get; set; } = new();
        public List<Message> Messages { get; set; } = new();
        public string NewMessage { get; set; } = string.Empty;
        public IFormFile? Attachment { get; set; }
        public string NewGroupName { get; set; } = string.Empty;
        public IFormFile? NewGroupImage { get; set; }
        public List<int> SelectedMemberIds { get; set; } = new();
    }

    public class MessagingContactViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? ProfilePictureUrl { get; set; }
        public string? LastMessage { get; set; }
        public DateTime? LastMessageDate { get; set; }
        public int UnreadCount { get; set; }
    }

    public class MessagingGroupViewModel
    {
        public int ConversationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? LastMessage { get; set; }
        public DateTime? LastMessageDate { get; set; }
        public int MemberCount { get; set; }
        public bool IsAdmin { get; set; }
    }

    public class GroupMemberViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? ProfilePictureUrl { get; set; }
        public string Role { get; set; } = "Member";
        public bool IsCurrentUser { get; set; }
    }
}
