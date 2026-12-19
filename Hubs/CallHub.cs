using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SkillBridge.Hubs
{
    [Authorize]
    public sealed class CallHub : Hub
    {
        private string CurrentUserId =>
            Context.UserIdentifier
            ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? throw new HubException("Utilisateur non identifié.");

        private void ValidateTarget(int targetUserId)
        {
            if (targetUserId <= 0)
                throw new HubException("Destinataire invalide.");

            if (targetUserId.ToString() == CurrentUserId)
                throw new HubException("Vous ne pouvez pas vous appeler vous-même.");
        }

        private static void ValidateSignal(string signal)
        {
            if (string.IsNullOrWhiteSpace(signal) || signal.Length > 100_000)
                throw new HubException("Données de signalisation invalides.");
        }

        public async Task CallUser(int targetUserId, bool isVideo)
        {
            ValidateTarget(targetUserId);
            var callerName = Context.User?.FindFirst(ClaimTypes.Name)?.Value
                ?? Context.User?.Identity?.Name
                ?? "Membre SkillBridge";

            await Clients.User(targetUserId.ToString()).SendAsync(
                "IncomingCall", CurrentUserId, callerName, isVideo);
        }

        public async Task SendOffer(int targetUserId, string offer)
        {
            ValidateTarget(targetUserId);
            ValidateSignal(offer);
            await Clients.User(targetUserId.ToString()).SendAsync(
                "ReceiveOffer", CurrentUserId, offer);
        }

        public async Task SendAnswer(int targetUserId, string answer)
        {
            ValidateTarget(targetUserId);
            ValidateSignal(answer);
            await Clients.User(targetUserId.ToString()).SendAsync(
                "ReceiveAnswer", CurrentUserId, answer);
        }

        public async Task SendIceCandidate(int targetUserId, string candidate)
        {
            ValidateTarget(targetUserId);
            ValidateSignal(candidate);
            await Clients.User(targetUserId.ToString()).SendAsync(
                "ReceiveIceCandidate", CurrentUserId, candidate);
        }

        public async Task RejectCall(int targetUserId)
        {
            ValidateTarget(targetUserId);
            await Clients.User(targetUserId.ToString()).SendAsync("CallRejected", CurrentUserId);
        }

        public async Task EndCall(int targetUserId)
        {
            ValidateTarget(targetUserId);
            await Clients.User(targetUserId.ToString()).SendAsync("CallEnded", CurrentUserId);
        }
    }
}
