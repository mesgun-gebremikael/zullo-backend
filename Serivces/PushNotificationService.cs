using FirebaseAdmin.Messaging;
using Microsoft.EntityFrameworkCore;
using Zullo.Api.Data;

namespace Zullo.Api.Services;

public class PushNotificationService(AppDbContext? db = null)
{
    internal async Task<string?> InstallationLocale(string token, string recipient, CancellationToken cancellation)
    {
        if (db == null || !Guid.TryParse(recipient, out var user)) return null;
        var hash = PushInstallationService.Hash(token);
        // Callers hold the token lease and verify ownership before invoking send.
        // Never borrow a locale from another account or a previous token binding.
        return await db.PushInstallations.AsNoTracking()
            .Where(i => i.UserId == user && i.TokenHash == hash && i.Token == token)
            .Select(i => i.Locale).SingleOrDefaultAsync(cancellation);
    }

    public virtual async Task SendMessageNotificationAsync(string deviceToken,
        string senderUserId, string senderName, string messageText,
        string? senderPhotoUrl, string recipientUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceToken)) return;
        await FirebaseMessaging.DefaultInstance.SendAsync(CreateMessage(deviceToken,
            senderUserId, senderName, messageText, senderPhotoUrl, recipientUserId,
            await InstallationLocale(deviceToken, recipientUserId, cancellationToken)), cancellationToken);
    }

    public virtual async Task SendMatchNotificationAsync(string deviceToken,
        string otherUserId, string recipientUserId, string matchId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceToken)) return;
        await FirebaseMessaging.DefaultInstance.SendAsync(CreateMatch(deviceToken,
            otherUserId, recipientUserId, matchId, await InstallationLocale(deviceToken, recipientUserId, cancellationToken)), cancellationToken);
    }

    public virtual async Task SendSuperLikeNotificationAsync(string deviceToken,
        string recipientUserId, string eventId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceToken)) return;
        await FirebaseMessaging.DefaultInstance.SendAsync(CreateSuperLike(deviceToken,
            recipientUserId, eventId, await InstallationLocale(deviceToken, recipientUserId, cancellationToken)), cancellationToken);
    }

    internal static Message CreateMessage(string deviceToken, string senderUserId,
        string senderName, string messageText, string? senderPhotoUrl, string recipientUserId, string? locale = null)
    {
        // An already queued OS alert can outlive logout/account switching. Never
        // put another account's sender name, photo or message text in that alert.
        var copy = PushNotificationCopy.For(locale);
        var android = Android("ZULLO", copy?.MessageBody);
        android.Notification.BodyLocKey = copy == null ? "zullo_message_body" : null;
        return new Message {
            Token = deviceToken,
            Android = android,
            Apns = new ApnsConfig {
                Headers = new Dictionary<string, string> { ["apns-push-type"] = "alert", ["apns-priority"] = "10" },
                Aps = new Aps { Sound = "default", Alert = new ApsAlert { Title = "ZULLO", Body = copy?.MessageBody, LocKey = copy == null ? "zullo_message_body" : null } }
            },
            Data = new Dictionary<string, string> {
                ["type"] = "message", ["recipientUserId"] = recipientUserId,
                ["senderUserId"] = senderUserId
            }
        };
    }

    internal static Message CreateMatch(string token, string peer, string recipient, string matchId, string? locale = null)
    {
        var collapse = $"match-{matchId}";
        var copy = PushNotificationCopy.For(locale);
        var android = Android(copy?.MatchTitle, copy?.MatchBody);
        android.CollapseKey = collapse;
        android.Notification.Tag = collapse;
        android.Notification.TitleLocKey = copy == null ? "zullo_match_title" : null;
        android.Notification.BodyLocKey = copy == null ? "zullo_match_body" : null;
        return new Message {
            Token = token,
            Android = android,
            Apns = new ApnsConfig {
                Headers = new Dictionary<string, string> { ["apns-collapse-id"] = collapse, ["apns-push-type"] = "alert", ["apns-priority"] = "10" },
                Aps = new Aps { Sound = "default", Alert = new ApsAlert { Title = copy?.MatchTitle, Body = copy?.MatchBody, TitleLocKey = copy == null ? "zullo_match_title" : null, LocKey = copy == null ? "zullo_match_body" : null } }
            },
            Data = new Dictionary<string, string> {
                ["type"] = "match", ["recipientUserId"] = recipient,
                ["senderUserId"] = peer, ["matchId"] = matchId,
                ["eventId"] = collapse
            }
        };
    }

    internal static Message CreateSuperLike(string token, string recipient, string eventId, string? locale = null)
    {
        var collapse = $"superlike-{eventId}";
        var copy = PushNotificationCopy.For(locale);
        var android = Android("ZULLO ⭐", copy?.SuperLikeBody);
        android.CollapseKey = collapse;
        android.Notification.Tag = collapse;
        android.Notification.BodyLocKey = copy == null ? "zullo_superlike_body" : null;
        return new Message {
            Token = token,
            Android = android,
            Apns = new ApnsConfig {
                Headers = new Dictionary<string, string> { ["apns-collapse-id"] = collapse, ["apns-push-type"] = "alert" },
                Aps = new Aps { Sound = "default", Alert = new ApsAlert { Title = "ZULLO ⭐", Body = copy?.SuperLikeBody, LocKey = copy == null ? "zullo_superlike_body" : null } }
            },
            Data = new Dictionary<string, string> { ["type"] = "super_like", ["recipientUserId"] = recipient, ["eventId"] = collapse }
        };
    }

    private static AndroidConfig Android(string? title, string? body) => new() {
        Priority = Priority.High,
        Notification = new AndroidNotification {
            Title = title, Body = body, Sound = "default", ChannelId = "messages",
            DefaultSound = true, DefaultVibrateTimings = true, DefaultLightSettings = true
        }
    };
}
