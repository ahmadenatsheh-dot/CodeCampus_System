using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CodeCampus.API.Models;

// A window belongs to an account and a purpose, never to an IP, browser or OTP.
// Link destinations share a window so changing the address cannot reset it.
public enum OtpUse { Activation, Login, Reset, Change, Link }

public sealed class OtpBlockedException(int seconds) : Exception("Verification temporarily paused.")
{
    public int Seconds { get; } = seconds;
}

public abstract partial class User
{
    [ConcurrencyCheck, JsonIgnore]
    public string? OtpWindows { get; private set; }

    public static int Lifetime(OtpUse use) => use is OtpUse.Activation or OtpUse.Reset ? 10 : 5;

    private sealed class Window
    {
        public List<long> Failures { get; set; } = new();
        public long BlockedUntil { get; set; }
        public long LastSend { get; set; }
        public int Delay { get; set; }
    }

    private Dictionary<OtpUse, Window> Windows() => OtpWindows == null
        ? new() : JsonSerializer.Deserialize<Dictionary<OtpUse, Window>>(OtpWindows)!;

    private static int Seconds(long until, DateTime now) =>
        (int)Math.Max(0, Math.Ceiling((until - now.Ticks) / (double)TimeSpan.TicksPerSecond));

    public int BlockedFor(OtpUse use, DateTime now) =>
        Windows().TryGetValue(use, out var w) ? Seconds(w.BlockedUntil, now) : 0;

    public void RequireVerificationAllowed(OtpUse use, DateTime now)
    {
        int seconds = BlockedFor(use, now);
        if (seconds > 0) throw new OtpBlockedException(seconds);
    }

    public int ResendIn(OtpUse use, DateTime now)
    {
        var w = Windows().GetValueOrDefault(use);
        if (w != null) return Math.Max(Seconds(w.BlockedUntil, now),
            Seconds(w.LastSend + w.Delay * TimeSpan.TicksPerSecond, now));
        if (OtpWindows != null && use is OtpUse.Reset or OtpUse.Change or OtpUse.Link &&
            PasswordResetCodeHash != null && RecoveryUse(PasswordResetCodeHash) != use) return 0;
        // Existing challenges issued before this migration.
        var deadline = use switch {
            OtpUse.Activation => EmailResendAt, OtpUse.Login => TwoFactorResendAt, _ => RecoveryResendAt
        };
        return deadline is DateTime end ? Math.Min(600, Seconds(end.Ticks, now)) : 0;
    }

    private DateTime Issue(OtpUse use, DateTime expiresAt)
    {
        var now = expiresAt.AddMinutes(-Lifetime(use));
        var all = Windows();
        var w = all.GetValueOrDefault(use) ?? new Window();
        RequireVerificationAllowed(use, now);
        w.Delay = now.Ticks >= w.LastSend + TimeSpan.FromMinutes(15).Ticks
            ? 60 : Math.Min(600, Math.Max(60, w.Delay * 2));
        w.LastSend = now.Ticks;
        all[use] = w;
        OtpWindows = JsonSerializer.Serialize(all);
        return now.AddSeconds(w.Delay);
    }

    private void CountFailure(OtpUse use, DateTime now)
    {
        var all = Windows();
        var w = all.GetValueOrDefault(use) ?? new Window();
        w.Failures.RemoveAll(time => time <= now.AddMinutes(-15).Ticks);
        w.Failures.Add(now.Ticks);
        if (w.Failures.Count >= 9)
        {
            w.BlockedUntil = now.AddMinutes(15).Ticks;
            w.Failures.Clear();
            // Invalidate even if the ninth failure is the first try on a fresh code.
            if (use == OtpUse.Login) TwoFactorCodeHash = null;
            else if (use == OtpUse.Activation) EmailVerificationCodeHash = null;
            else PasswordResetCodeHash = null;
        }
        all[use] = w;
        OtpWindows = JsonSerializer.Serialize(all);
    }

    public void VerificationSucceeded(OtpUse use)
    {
        var all = Windows();
        all.Remove(use);
        OtpWindows = all.Count == 0 ? null : JsonSerializer.Serialize(all);
    }
}
