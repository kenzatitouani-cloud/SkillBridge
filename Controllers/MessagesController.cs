using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly SkillBridgeDbContext _context;
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 10 * 1024 * 1024;
        private const long MaxGroupImageSize = 3 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".pdf", ".doc", ".docx", ".xls", ".xlsx",
            ".ppt", ".pptx", ".txt",
            ".png", ".jpg", ".jpeg", ".gif", ".webp",
            ".mp3", ".wav", ".ogg", ".webm", ".m4a"
        };

        private static readonly string[] AllowedImageExtensions =
        {
            ".png", ".jpg", ".jpeg", ".webp"
        };

        public MessagesController(
            SkillBridgeDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out int userId)
                ? userId
                : null;
        }

        private string UploadDirectory =>
            Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "MessageUploads");

        private string GroupImageDirectory =>
            Path.Combine(
                _environment.ContentRootPath,
                "wwwroot",
                "uploads",
                "groups");

        private static string GetContentType(string extension)
        {
            return extension.ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".ppt" => "application/vnd.ms-powerpoint",
                ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                ".txt" => "text/plain",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".mp3" => "audio/mpeg",
                ".wav" => "audio/wav",
                ".ogg" => "audio/ogg",
                ".webm" => "audio/webm",
                ".m4a" => "audio/mp4",
                _ => "application/octet-stream"
            };
        }

        private static bool IsAudio(string extension)
        {
            return new[]
            {
                ".mp3", ".wav", ".ogg", ".webm", ".m4a"
            }.Contains(extension.ToLowerInvariant());
        }

        private async Task<bool> IsActiveGroupMember(
            int conversationId,
            int userId)
        {
            return await _context.ConversationMembers.AnyAsync(m =>
                m.ConversationId == conversationId &&
                m.UserId == userId &&
                m.IsActive &&
                m.LeftAt == null);
        }

        private async Task<bool> IsGroupAdmin(
            int conversationId,
            int userId)
        {
            return await _context.ConversationMembers.AnyAsync(m =>
                m.ConversationId == conversationId &&
                m.UserId == userId &&
                m.IsActive &&
                m.LeftAt == null &&
                m.Role == "Admin");
        }

        private async Task<IActionResult> SaveMessageAttachment(
            IFormFile? file,
            int? userId,
            int? conversationId)
        {
            // Cette méthode n'est pas utilisée comme action MVC.
            // Les validations et l'enregistrement sont réalisés dans Send.
            await Task.CompletedTask;
            return RedirectToAction(
                nameof(Index),
                new { userId, conversationId });
        }

        public async Task<IActionResult> Index(
            int? userId,
            int? conversationId,
            string? search,
            string? filter)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            var model = new MessagingViewModel
            {
                CurrentUserId = currentUserId.Value,
                SearchQuery = search?.Trim() ?? string.Empty,
                ConversationFilter =
                    string.Equals(
                        filter,
                        "unread",
                        StringComparison.OrdinalIgnoreCase)
                        ? "unread"
                        : "all"
            };

            // Contacts privés
            var contacts = await _context.Users
                .AsNoTracking()
                .Where(u =>
                    u.UserId != currentUserId.Value &&
                    u.IsActive)
                .OrderBy(u => u.FullName)
                .Select(u => new MessagingContactViewModel
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    ProfilePictureUrl = u.ProfilePictureUrl
                })
                .ToListAsync();

            foreach (var contact in contacts)
            {
                var privateMessages = _context.Messages.Where(m =>
                    m.ConversationId == null &&
                    (
                        (m.SenderId == currentUserId.Value &&
                         m.ReceiverId == contact.UserId) ||
                        (m.SenderId == contact.UserId &&
                         m.ReceiverId == currentUserId.Value)
                    ));

                var lastMessage = await privateMessages
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefaultAsync();

                contact.LastMessage =
                    !string.IsNullOrWhiteSpace(lastMessage?.Content)
                        ? lastMessage.Content
                        : lastMessage?.AttachmentPath != null
                            ? "Pièce jointe"
                            : null;

                contact.LastMessageDate = lastMessage?.SentAt;

                contact.UnreadCount = await _context.Messages.CountAsync(m =>
                    m.ConversationId == null &&
                    m.SenderId == contact.UserId &&
                    m.ReceiverId == currentUserId.Value &&
                    !m.IsRead);
            }

            contacts = contacts
                .OrderByDescending(c => c.LastMessageDate)
                .ThenBy(c => c.FullName)
                .ToList();

            model.Contacts = contacts;

            // Groupes auxquels l'utilisateur appartient
            var memberships = await _context.ConversationMembers
                .AsNoTracking()
                .Include(m => m.Conversation)
                .Where(m =>
                    m.UserId == currentUserId.Value &&
                    m.IsActive &&
                    m.LeftAt == null &&
                    m.Conversation.IsActive &&
                    m.Conversation.Type == "Group")
                .ToListAsync();

            foreach (var membership in memberships)
            {
                var conversation = membership.Conversation;

                var lastGroupMessage = await _context.Messages
                    .AsNoTracking()
                    .Where(m => m.ConversationId == conversation.ConversationId)
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => new
                    {
                        m.Content,
                        m.AttachmentPath,
                        m.SentAt
                    })
                    .FirstOrDefaultAsync();

                var memberCount = await _context.ConversationMembers.CountAsync(m =>
                    m.ConversationId == conversation.ConversationId &&
                    m.IsActive &&
                    m.LeftAt == null);

                model.Groups.Add(new MessagingGroupViewModel
                {
                    ConversationId = conversation.ConversationId,
                    Name = conversation.Name ?? "Groupe sans nom",
                    ImageUrl = conversation.ImageUrl,
                    LastMessage = lastGroupMessage == null
                        ? null
                        : !string.IsNullOrWhiteSpace(lastGroupMessage.Content)
                            ? lastGroupMessage.Content
                            : lastGroupMessage.AttachmentPath != null
                                ? "Pièce jointe"
                                : null,
                    LastMessageDate = lastGroupMessage?.SentAt,
                    MemberCount = memberCount,
                    IsAdmin = membership.Role == "Admin"
                });
            }

            model.Groups = model.Groups
                .OrderByDescending(g => g.LastMessageDate)
                .ThenBy(g => g.Name)
                .ToList();

            // Sélection d'un groupe
            if (conversationId.HasValue)
            {
                var selectedGroup = await _context.Conversations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c =>
                        c.ConversationId == conversationId.Value &&
                        c.Type == "Group" &&
                        c.IsActive);

                if (selectedGroup != null &&
                    await IsActiveGroupMember(
                        conversationId.Value,
                        currentUserId.Value))
                {
                    model.IsGroupConversation = true;
                    model.SelectedConversationId = selectedGroup.ConversationId;
                    model.SelectedGroupName = selectedGroup.Name;
                    model.SelectedGroupImageUrl = selectedGroup.ImageUrl;

                    model.IsCurrentUserGroupAdmin = await IsGroupAdmin(
                        selectedGroup.ConversationId,
                        currentUserId.Value);

                    model.GroupMembers = await _context.ConversationMembers
                        .AsNoTracking()
                        .Include(m => m.User)
                        .Where(m =>
                            m.ConversationId == selectedGroup.ConversationId &&
                            m.IsActive &&
                            m.LeftAt == null)
                        .OrderBy(m => m.Role == "Admin" ? 0 : 1)
                        .ThenBy(m => m.User.FullName)
                        .Select(m => new GroupMemberViewModel
                        {
                            UserId = m.UserId,
                            FullName = m.User.FullName,
                            ProfilePictureUrl = m.User.ProfilePictureUrl,
                            Role = m.Role,
                            IsCurrentUser = m.UserId == currentUserId.Value
                        })
                        .ToListAsync();

                    model.GroupMemberCount = model.GroupMembers.Count;

                    model.Messages = await _context.Messages
                        .AsNoTracking()
                        .Include(m => m.Sender)
                        .Where(m =>
                            m.ConversationId == selectedGroup.ConversationId)
                        .OrderBy(m => m.SentAt)
                        .ToListAsync();
                }
                else
                {
                    TempData["Error"] =
                        "Ce groupe n'existe pas ou tu n'en es pas membre.";
                }
            }
            // Sélection d'une conversation privée
            else if (userId.HasValue &&
                     userId.Value != currentUserId.Value)
            {
                var selectedContact = contacts.FirstOrDefault(
                    c => c.UserId == userId.Value);

                if (selectedContact != null)
                {
                    model.SelectedUserId = selectedContact.UserId;
                    model.SelectedUserName = selectedContact.FullName;
                    model.SelectedUserProfilePictureUrl =
                        selectedContact.ProfilePictureUrl;

                    var selectedUser = await _context.Users
                        .AsNoTracking()
                        .FirstOrDefaultAsync(u =>
                            u.UserId == selectedContact.UserId);

                    if (selectedUser != null)
                    {
                        model.SelectedUserRole = selectedUser.Role;
                        model.SelectedUserBio = selectedUser.Bio;
                        model.SelectedUserLocation = selectedUser.Location;
                        model.SelectedUserSpecialty = selectedUser.Specialty;
                        model.SelectedUserAvailability = selectedUser.Availability;
                        model.SelectedUserPortfolioUrl = selectedUser.PortfolioUrl;
                    }

                    var unreadMessages = await _context.Messages
                        .Where(m =>
                            m.ConversationId == null &&
                            m.SenderId == selectedContact.UserId &&
                            m.ReceiverId == currentUserId.Value &&
                            !m.IsRead)
                        .ToListAsync();

                    foreach (var message in unreadMessages)
                        message.IsRead = true;

                    if (unreadMessages.Count > 0)
                    {
                        await _context.SaveChangesAsync();
                        selectedContact.UnreadCount = 0;
                    }

                    model.Messages = await _context.Messages
                        .Include(m => m.Sender)
                        .Include(m => m.Receiver)
                        .Where(m =>
                            m.ConversationId == null &&
                            (
                                (m.SenderId == currentUserId.Value &&
                                 m.ReceiverId == selectedContact.UserId) ||
                                (m.SenderId == selectedContact.UserId &&
                                 m.ReceiverId == currentUserId.Value)
                            ))
                        .OrderBy(m => m.SentAt)
                        .ToListAsync();
                }
            }

            // Recherche
            if (!string.IsNullOrWhiteSpace(model.SearchQuery))
            {
                model.Contacts = model.Contacts
                    .Where(c => c.FullName.Contains(
                        model.SearchQuery,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();

                model.Groups = model.Groups
                    .Where(g => g.Name.Contains(
                        model.SearchQuery,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            if (model.ConversationFilter == "unread")
            {
                // Les groupes restent affichés : IsRead est actuellement
                // un statut privé, pas un accusé de lecture par membre.
                model.Contacts = model.Contacts
                    .Where(c => c.UnreadCount > 0)
                    .ToList();

                model.Groups = new List<MessagingGroupViewModel>();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(12 * 1024 * 1024)]
        public async Task<IActionResult> Send(MessagingViewModel model)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            int? redirectUserId = null;
            int? redirectConversationId = null;
            int? receiverId = null;
            int? groupId = null;

            if (model.SelectedConversationId.HasValue)
            {
                groupId = model.SelectedConversationId.Value;

                var group = await _context.Conversations
                    .FirstOrDefaultAsync(c =>
                        c.ConversationId == groupId.Value &&
                        c.Type == "Group" &&
                        c.IsActive);

                if (group == null ||
                    !await IsActiveGroupMember(
                        groupId.Value,
                        currentUserId.Value))
                {
                    TempData["Error"] = "Groupe introuvable ou accès refusé.";
                    return RedirectToAction(nameof(Index));
                }

                redirectConversationId = groupId;
            }
            else
            {
                if (!model.SelectedUserId.HasValue ||
                    model.SelectedUserId.Value == currentUserId.Value)
                {
                    TempData["Error"] = "Destinataire invalide.";
                    return RedirectToAction(nameof(Index));
                }

                var recipient = await _context.Users.FirstOrDefaultAsync(u =>
                    u.UserId == model.SelectedUserId.Value &&
                    u.IsActive);

                if (recipient == null)
                {
                    TempData["Error"] = "Cet utilisateur n'est pas disponible.";
                    return RedirectToAction(nameof(Index));
                }

                receiverId = recipient.UserId;
                redirectUserId = recipient.UserId;
            }

            var content = model.NewMessage?.Trim() ?? string.Empty;
            var file = model.Attachment;

            if (string.IsNullOrWhiteSpace(content) &&
                (file == null || file.Length == 0))
            {
                TempData["Error"] =
                    "Écris un message ou sélectionne une pièce jointe.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        userId = redirectUserId,
                        conversationId = redirectConversationId
                    });
            }

            if (content.Length > 2000)
            {
                TempData["Error"] =
                    "Le message ne peut pas dépasser 2000 caractères.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        userId = redirectUserId,
                        conversationId = redirectConversationId
                    });
            }

            string? storedFileName = null;
            string? originalFileName = null;
            string? contentType = null;
            string? attachmentKind = null;
            long? attachmentSize = null;

            if (file != null && file.Length > 0)
            {
                if (file.Length > MaxFileSize)
                {
                    TempData["Error"] =
                        "La taille maximale autorisée est de 10 Mo.";

                    return RedirectToAction(
                        nameof(Index),
                        new
                        {
                            userId = redirectUserId,
                            conversationId = redirectConversationId
                        });
                }

                var extension =
                    Path.GetExtension(file.FileName).ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                {
                    TempData["Error"] =
                        "Ce type de fichier n'est pas autorisé.";

                    return RedirectToAction(
                        nameof(Index),
                        new
                        {
                            userId = redirectUserId,
                            conversationId = redirectConversationId
                        });
                }

                originalFileName = Path.GetFileName(file.FileName);

                if (originalFileName.Length > 255)
                    originalFileName = originalFileName.Substring(0, 255);

                storedFileName = Guid.NewGuid().ToString("N") + extension;
                contentType = GetContentType(extension);
                attachmentKind = IsAudio(extension) ? "audio" : "file";
                attachmentSize = file.Length;

                try
                {
                    Directory.CreateDirectory(UploadDirectory);

                    var fullPath = Path.Combine(
                        UploadDirectory,
                        storedFileName);

                    await using var stream = new FileStream(
                        fullPath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None);

                    await file.CopyToAsync(stream);
                }
                catch
                {
                    TempData["Error"] =
                        "Impossible d'enregistrer le fichier.";

                    return RedirectToAction(
                        nameof(Index),
                        new
                        {
                            userId = redirectUserId,
                            conversationId = redirectConversationId
                        });
                }
            }

            var message = new Message
            {
                SenderId = currentUserId.Value,
                ReceiverId = receiverId,
                ConversationId = groupId,
                Content = content,
                SentAt = DateTime.UtcNow,
                IsRead = false,
                AttachmentPath = storedFileName,
                AttachmentOriginalName = originalFileName,
                AttachmentContentType = contentType,
                AttachmentSize = attachmentSize,
                AttachmentKind = attachmentKind
            };

            try
            {
                _context.Messages.Add(message);

                if (groupId.HasValue)
                {
                    var group = await _context.Conversations
                        .FirstAsync(c =>
                            c.ConversationId == groupId.Value);

                    group.LastActivityAt = message.SentAt;
                }

                await _context.SaveChangesAsync();
            }
            catch
            {
                if (storedFileName != null)
                {
                    var path = Path.Combine(
                        UploadDirectory,
                        storedFileName);

                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                TempData["Error"] =
                    "Le message n'a pas pu être enregistré.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        userId = redirectUserId,
                        conversationId = redirectConversationId
                    });
            }

            return RedirectToAction(
                nameof(Index),
                new
                {
                    userId = redirectUserId,
                    conversationId = redirectConversationId
                });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<IActionResult> CreateGroup(MessagingViewModel model)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            var groupName = model.NewGroupName?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(groupName) || groupName.Length > 100)
            {
                TempData["Error"] =
                    "Le nom du groupe est obligatoire (100 caractères maximum).";

                return RedirectToAction(nameof(Index));
            }

            var selectedIds = (model.SelectedMemberIds ?? new List<int>())
                .Where(id => id != currentUserId.Value)
                .Distinct()
                .ToList();

            if (selectedIds.Count == 0)
            {
                TempData["Error"] =
                    "Sélectionne au moins un autre membre.";

                return RedirectToAction(nameof(Index));
            }

            var activeUserIds = await _context.Users
                .Where(u =>
                    selectedIds.Contains(u.UserId) &&
                    u.IsActive)
                .Select(u => u.UserId)
                .ToListAsync();

            if (activeUserIds.Count != selectedIds.Count)
            {
                TempData["Error"] =
                    "Un ou plusieurs membres sélectionnés ne sont pas disponibles.";

                return RedirectToAction(nameof(Index));
            }

            string? imageUrl = null;
            string? savedImagePath = null;

            if (model.NewGroupImage != null &&
                model.NewGroupImage.Length > 0)
            {
                var extension = Path.GetExtension(
                    model.NewGroupImage.FileName).ToLowerInvariant();

                if (!AllowedImageExtensions.Contains(extension) ||
                    model.NewGroupImage.Length > MaxGroupImageSize)
                {
                    TempData["Error"] =
                        "La photo doit être PNG, JPG ou WEBP et ne pas dépasser 3 Mo.";

                    return RedirectToAction(nameof(Index));
                }

                var imageName = Guid.NewGuid().ToString("N") + extension;

                Directory.CreateDirectory(GroupImageDirectory);

                savedImagePath = Path.Combine(
                    GroupImageDirectory,
                    imageName);

                try
                {
                    await using var stream = new FileStream(
                        savedImagePath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None);

                    await model.NewGroupImage.CopyToAsync(stream);

                    imageUrl = "/uploads/groups/" + imageName;
                }
                catch
                {
                    TempData["Error"] =
                        "Impossible d'enregistrer la photo du groupe.";

                    return RedirectToAction(nameof(Index));
                }
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var group = new Conversation
                {
                    Type = "Group",
                    Name = groupName,
                    ImageUrl = imageUrl,
                    CreatedByUserId = currentUserId.Value,
                    CreatedAt = DateTime.UtcNow,
                    LastActivityAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.Conversations.Add(group);
                await _context.SaveChangesAsync();

                var members = new List<ConversationMember>
                {
                    new ConversationMember
                    {
                        ConversationId = group.ConversationId,
                        UserId = currentUserId.Value,
                        Role = "Admin",
                        JoinedAt = DateTime.UtcNow,
                        IsActive = true
                    }
                };

                foreach (var memberId in activeUserIds)
                {
                    members.Add(new ConversationMember
                    {
                        ConversationId = group.ConversationId,
                        UserId = memberId,
                        Role = "Member",
                        JoinedAt = DateTime.UtcNow,
                        IsActive = true
                    });
                }

                _context.ConversationMembers.AddRange(members);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Le groupe a été créé.";
                return RedirectToAction(
                    nameof(Index),
                    new { conversationId = group.ConversationId });
            }
            catch
            {
                await transaction.RollbackAsync();

                if (savedImagePath != null &&
                    System.IO.File.Exists(savedImagePath))
                {
                    System.IO.File.Delete(savedImagePath);
                }

                TempData["Error"] =
                    "La création du groupe a échoué.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(
            int conversationId,
            int userId)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            if (!await IsGroupAdmin(conversationId, currentUserId.Value))
            {
                TempData["Error"] =
                    "Seul un administrateur peut ajouter des membres.";

                return RedirectToAction(
                    nameof(Index),
                    new { conversationId });
            }

            if (userId == currentUserId.Value)
            {
                return RedirectToAction(
                    nameof(Index),
                    new { conversationId });
            }

            var group = await _context.Conversations.FirstOrDefaultAsync(c =>
                c.ConversationId == conversationId &&
                c.Type == "Group" &&
                c.IsActive);

            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.UserId == userId &&
                u.IsActive);

            if (group == null || user == null)
            {
                TempData["Error"] =
                    "Groupe ou utilisateur introuvable.";

                return RedirectToAction(nameof(Index));
            }

            var existingMembership =
                await _context.ConversationMembers.FirstOrDefaultAsync(m =>
                    m.ConversationId == conversationId &&
                    m.UserId == userId);

            if (existingMembership != null)
            {
                if (existingMembership.IsActive &&
                    existingMembership.LeftAt == null)
                {
                    TempData["Error"] =
                        "Cet utilisateur est déjà membre du groupe.";

                    return RedirectToAction(
                        nameof(Index),
                        new { conversationId });
                }

                existingMembership.IsActive = true;
                existingMembership.LeftAt = null;
                existingMembership.JoinedAt = DateTime.UtcNow;
                existingMembership.Role = "Member";
            }
            else
            {
                _context.ConversationMembers.Add(
                    new ConversationMember
                    {
                        ConversationId = conversationId,
                        UserId = userId,
                        Role = "Member",
                        JoinedAt = DateTime.UtcNow,
                        IsActive = true
                    });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Le membre a été ajouté au groupe.";

            return RedirectToAction(
                nameof(Index),
                new { conversationId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMember(
            int conversationId,
            int userId)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            if (!await IsGroupAdmin(conversationId, currentUserId.Value))
            {
                TempData["Error"] =
                    "Seul un administrateur peut retirer des membres.";

                return RedirectToAction(
                    nameof(Index),
                    new { conversationId });
            }

            var membership =
                await _context.ConversationMembers.FirstOrDefaultAsync(m =>
                    m.ConversationId == conversationId &&
                    m.UserId == userId &&
                    m.IsActive &&
                    m.LeftAt == null);

            if (membership == null)
            {
                TempData["Error"] = "Membre introuvable.";
            }
            else if (membership.Role == "Admin")
            {
                TempData["Error"] =
                    "Un administrateur ne peut pas être retiré ainsi.";
            }
            else
            {
                membership.IsActive = false;
                membership.LeftAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Le membre a été retiré du groupe.";
            }

            return RedirectToAction(
                nameof(Index),
                new { conversationId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LeaveGroup(int conversationId)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            var membership =
                await _context.ConversationMembers.FirstOrDefaultAsync(m =>
                    m.ConversationId == conversationId &&
                    m.UserId == currentUserId.Value &&
                    m.IsActive &&
                    m.LeftAt == null);

            if (membership == null)
                return RedirectToAction(nameof(Index));

            if (membership.Role == "Admin")
            {
                TempData["Error"] =
                    "Transfère le rôle administrateur avant de quitter le groupe.";

                return RedirectToAction(
                    nameof(Index),
                    new { conversationId });
            }

            membership.IsActive = false;
            membership.LeftAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Tu as quitté le groupe.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> CanAccessMessage(
            Message message,
            int currentUserId)
        {
            if (message.ConversationId.HasValue)
            {
                return await IsActiveGroupMember(
                    message.ConversationId.Value,
                    currentUserId);
            }

            return message.SenderId == currentUserId ||
                   message.ReceiverId == currentUserId;
        }

        [HttpGet]
        public async Task<IActionResult> ViewAttachment(int id)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null ||
                string.IsNullOrWhiteSpace(message.AttachmentPath) ||
                !await CanAccessMessage(message, currentUserId.Value))
            {
                return NotFound();
            }

            var safeName = Path.GetFileName(message.AttachmentPath);

            if (safeName != message.AttachmentPath)
                return NotFound();

            var path = Path.Combine(UploadDirectory, safeName);

            if (!System.IO.File.Exists(path))
                return NotFound();

            var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            return File(
                stream,
                message.AttachmentContentType ??
                "application/octet-stream",
                enableRangeProcessing: true);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadAttachment(int id)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null ||
                string.IsNullOrWhiteSpace(message.AttachmentPath) ||
                !await CanAccessMessage(message, currentUserId.Value))
            {
                return NotFound();
            }

            var safeName = Path.GetFileName(message.AttachmentPath);

            if (safeName != message.AttachmentPath)
                return NotFound();

            var path = Path.Combine(UploadDirectory, safeName);

            if (!System.IO.File.Exists(path))
                return NotFound();

            return PhysicalFile(
                path,
                message.AttachmentContentType ??
                "application/octet-stream",
                message.AttachmentOriginalName ??
                "piece-jointe");
        }
    }
}