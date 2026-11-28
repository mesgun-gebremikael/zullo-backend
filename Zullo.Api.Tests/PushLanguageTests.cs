using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Zullo.Api.Services;
using static Zullo.Api.Tests.ChatAuthorizationTests;

namespace Zullo.Api.Tests;

public class PushLanguageTests
{
    [Fact]
    public async Task LocaleIsVersionedAndOwnedByInstallationNotPreviousAccount()
    {
        await using var app = await TestApp.Start();
        var install = Guid.NewGuid();
        var a = app.Client(app.A); var b = app.Client(app.B);
        async Task<HttpStatusCode> Claim(HttpClient client, long version, string? locale) =>
            (await client.PostAsJsonAsync("/me/device-token", new { token = "localized-token", installationId = install, version, locale })).StatusCode;
        Assert.Equal(HttpStatusCode.OK, await Claim(a, 1, "es"));
        Assert.Equal(HttpStatusCode.OK, await Claim(a, 1, "es"));
        Assert.Equal(HttpStatusCode.Conflict, await Claim(a, 1, "de"));
        Assert.Equal(HttpStatusCode.OK, await Claim(a, 2, "zh_Hant"));
        await using (var db = app.Db())
        {
            Assert.Equal("zh-Hant", (await db.PushInstallations.SingleAsync()).Locale);
            var push = new PushNotificationService(db);
            Assert.Equal("zh-Hant", await push.InstallationLocale("localized-token", app.A.ToString(), default));
            Assert.Null(await push.InstallationLocale("localized-token", app.B.ToString(), default));
            Assert.Null(await push.InstallationLocale("another-token", app.A.ToString(), default));
        }
        Assert.Equal(HttpStatusCode.OK, await Claim(a, 3, null));
        await using (var db = app.Db()) Assert.Equal("zh-Hant", (await db.PushInstallations.SingleAsync()).Locale);
        Assert.Equal(HttpStatusCode.OK, await Claim(a, 4, "system"));
        await using (var db = app.Db()) Assert.Null((await db.PushInstallations.SingleAsync()).Locale);
        Assert.Equal(HttpStatusCode.OK, await Claim(a, 5, "de"));
        Assert.Equal(HttpStatusCode.OK, await Claim(b, 6, null));
        Assert.Equal(HttpStatusCode.Conflict, await Claim(a, 5, "es"));
        await using (var db = app.Db())
        {
            var row = await db.PushInstallations.SingleAsync();
            Assert.Equal(app.B, row.UserId);
            Assert.Null(row.Locale);
        }
        Assert.Equal(HttpStatusCode.OK, await Claim(b, 7, "ar"));
        Assert.Equal(HttpStatusCode.OK, (await b.PostAsJsonAsync("/me/device-token/clear", new { installationId = install, version = 8 })).StatusCode);
        await using var final = app.Db();
        Assert.Null((await final.PushInstallations.SingleAsync()).Locale);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("es-ES")]
    [InlineData("")]
    public async Task InvalidLocaleDoesNotMutateBinding(string locale)
    {
        await using var app = await TestApp.Start();
        var client = app.Client(app.A);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/me/device-token", new {
            token = "token", installationId = Guid.NewGuid(), version = 1, locale
        })).StatusCode);
        await using var db = app.Db();
        Assert.Empty(await db.PushInstallations.ToListAsync());
        Assert.Null((await db.Users.FindAsync(app.A))!.DeviceToken);
    }

    [Theory]
    [InlineData("es")]
    [InlineData("de")]
    [InlineData("nl")]
    [InlineData("ar")]
    [InlineData("zh_Hant")]
    public void ExplicitAppLanguageUsesGenericTranslatedAlertWithoutOsLocaleKeys(string locale)
    {
        var copy = PushNotificationCopy.For(locale)!;
        var message = PushNotificationService.CreateMessage("token", "peer", "PRIVATE NAME", "PRIVATE TEXT", "PRIVATE PHOTO", "recipient", locale);
        Assert.Equal(copy.MessageBody, message.Android.Notification.Body);
        Assert.Equal(copy.MessageBody, message.Apns.Aps.Alert.Body);
        Assert.Null(message.Android.Notification.BodyLocKey);
        Assert.Null(message.Apns.Aps.Alert.LocKey);
        Assert.False(message.Data.ContainsKey("messageText"));
        Assert.False(message.Data.ContainsKey("senderName"));
        var match = PushNotificationService.CreateMatch("token", "peer", "recipient", "match", locale);
        Assert.Equal(copy.MatchTitle, match.Android.Notification.Title);
        Assert.Equal(copy.MatchBody, match.Apns.Aps.Alert.Body);
        Assert.Null(match.Android.Notification.TitleLocKey);
        Assert.Null(match.Apns.Aps.Alert.LocKey);
        var superlike = PushNotificationService.CreateSuperLike("token", "recipient", "event", locale);
        Assert.Equal(copy.SuperLikeBody, superlike.Android.Notification.Body);
        Assert.Equal(copy.SuperLikeBody, superlike.Apns.Aps.Alert.Body);
        Assert.Null(superlike.Android.Notification.BodyLocKey);
    }

    [Fact]
    public void OlderInstallationsRetainNativeLocalizedResources()
    {
        var message = PushNotificationService.CreateMessage("token", "peer", "", "", null, "recipient");
        Assert.Null(message.Android.Notification.Body);
        Assert.Equal("zullo_message_body", message.Android.Notification.BodyLocKey);
        var unknown = PushNotificationService.CreateMatch("token", "peer", "recipient", "match", "unsupported");
        Assert.Equal("zullo_match_title", unknown.Android.Notification.TitleLocKey);
    }
}
