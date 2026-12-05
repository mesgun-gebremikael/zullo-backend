using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using Xunit;
using Zullo.Api.Services;

namespace Zullo.Api.Tests;

public class VerificationEmailSenderTests
{
    private sealed class Transport(string failure = "") : IVerificationSmtpTransport
    {
        public bool Sent, Disposed;
        public MimeMessage? Message;
        public SecureSocketOptions Security;
        public Task ConnectAsync(string host, int port, SecureSocketOptions security, CancellationToken ct)
        { Security = security; return Step("connect", ct); }
        public Task AuthenticateAsync(string username, string password, CancellationToken ct) => Step("auth", ct);
        public Task SendAsync(MimeMessage message, CancellationToken ct)
        { Message = message; if (failure == "send") throw new IOException("send failure"); Sent = true; return Task.CompletedTask; }
        public Task DisconnectAsync(bool quit, CancellationToken ct) => Step("disconnect", ct);
        private Task Step(string stage, CancellationToken ct) => failure == "hang" ? Task.Delay(Timeout.Infinite, ct) : failure == stage ? throw new IOException(stage) : Task.CompletedTask;
        public void Dispose() => Disposed = true;
    }
    private static IConfiguration Settings(string mode = "StartTls") => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["EmailVerification:Smtp:Enabled"] = "true", ["EmailVerification:Smtp:Host"] = "smtp.example.test",
        ["EmailVerification:Smtp:Port"] = "587", ["EmailVerification:Smtp:FromAddress"] = "verification@example.test",
        ["EmailVerification:Smtp:Username"] = "configured-sender", ["EmailVerification:Smtp:Password"] = "test-only-secret",
        ["EmailVerification:Smtp:Security"] = mode,
    }).Build();

    [Theory]
    [InlineData("es", "es")]
    [InlineData("ar", "ar")]
    [InlineData("zh_Hant", "zh-Hant")]
    [InlineData(null, "en")]
    [InlineData("unsupported", "en")]
    public async Task VerificationBodyAndLanguageFollowRequestedLocaleWithoutNetwork(string? locale, string expected)
    {
        var transport = new Transport();
        var sender = new SmtpVerificationEmailSender(Settings(), () => transport);
        await sender.SendCodeAsync("owner@example.test", "123456", default, locale);
        Assert.NotNull(transport.Message);
        Assert.Equal(expected, transport.Message.Headers["Content-Language"]);
        Assert.Equal("ZULLO · 123456", transport.Message.Subject);
        var text = transport.Message.TextBody;
        Assert.Contains("123456", text);
        Assert.Contains("15", text);
        Assert.DoesNotContain("{value0}", text);
        if (expected == "es") Assert.Contains("caduca", text, StringComparison.OrdinalIgnoreCase);
        if (expected == "ar") Assert.DoesNotContain("Your ZULLO", text);
        if (expected == "en") Assert.Contains("Never share this code", text);
    }

    [Fact]
    public void EverySelectableLanguageHasACompleteVerificationTemplate()
    {
        Assert.Equal(40, VerificationEmailCopy.Languages.Count);
        foreach (var locale in VerificationEmailCopy.Languages)
        {
            var text = VerificationEmailCopy.Body("987654", locale);
            Assert.Contains("987654", text);
            var digits = string.Concat(text.Select(ch => char.IsDigit(ch)
                ? char.GetNumericValue(ch).ToString(System.Globalization.CultureInfo.InvariantCulture) : ch.ToString()));
            Assert.Contains("15", digits);
            Assert.DoesNotContain("{value0}", text);
            Assert.Equal(locale, VerificationEmailCopy.Normalize(locale.Replace('-', '_')));
        }
    }

    [Theory]
    [InlineData("connect")]
    [InlineData("auth")]
    [InlineData("send")]
    public async Task ConnectAuthenticationAndSendFailuresNeverClaimAcceptedDelivery(string stage)
    {
        var transport = new Transport(stage);
        var sender = new SmtpVerificationEmailSender(Settings(), () => transport);
        await Assert.ThrowsAsync<IOException>(() => sender.SendCodeAsync("owner@example.test", "123456", default));
        Assert.False(transport.Sent);
        Assert.True(transport.Disposed);
    }
    [Fact]
    public async Task EntireDeliveryHasABudgetEvenWhenProviderDoesNotRespond()
    {
        var transport = new Transport("hang");
        var sender = new SmtpVerificationEmailSender(Settings(), () => transport, TimeSpan.FromMilliseconds(25));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sender.SendCodeAsync("owner@example.test", "123456", default).WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.False(transport.Sent); Assert.True(transport.Disposed);
    }

    [Fact]
    public async Task AcceptedMessageRemainsAcceptedWhenDisconnectFails()
    {
        var transport = new Transport("disconnect");
        var sender = new SmtpVerificationEmailSender(Settings(), () => transport);
        await sender.SendCodeAsync("owner@example.test", "123456", default);
        Assert.True(transport.Sent); Assert.True(transport.Disposed);
        Assert.Equal(SecureSocketOptions.StartTls, transport.Security);
    }
    [Theory]
    [InlineData("EmailVerification:Smtp:Port", "not-a-port")]
    [InlineData("EmailVerification:Smtp:Port", "65536")]
    [InlineData("EmailVerification:Smtp:Enabled", "not-a-boolean")]
    public void InvalidConfigurationIsUnavailableInsteadOfCrashingRegistration(string key, string value)
    {
        var configuration = Settings();
        configuration[key] = value;
        var sender = new SmtpVerificationEmailSender(configuration);
        Assert.False(sender.IsConfigured);
    }

    [Theory]
    [InlineData("None")]
    [InlineData("Auto")]
    [InlineData("StartTlsWhenAvailable")]
    public async Task OpportunisticOrPlaintextTransportIsNotConfigured(string mode)
    {
        var factoryCalled = false;
        var sender = new SmtpVerificationEmailSender(Settings(mode), () => { factoryCalled = true; return new Transport(); });
        Assert.False(sender.IsConfigured);
        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendCodeAsync("owner@example.test", "123456", default));
        Assert.False(factoryCalled);
    }
}
