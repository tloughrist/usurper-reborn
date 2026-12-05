using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace UsurperRemake.Server;

/// <summary>
/// Optional invite code for new accounts on a MUD server (--registration-code-file).
///
/// Off by default: with no file configured, registration is open as before. With a file
/// configured, the file is read at every registration attempt, so an operator can change
/// the code (or close registration) without restarting the server:
///   - the file holds a code: the interactive [R] Register flow asks for it first
///   - the file is empty or missing: registration is closed
/// A wrong code counts as a failed login for the per-IP throttle. Registrations sent in
/// an AUTH header (which cannot be asked for a code) are refused unless registration is open.
/// </summary>
public static class RegistrationCode
{
    public enum Mode { Open, CodeRequired, Closed }

    /// <summary>Path from --registration-code-file, or null when the option is not set.</summary>
    public static string? FilePath { get; internal set; }

    /// <summary>The current registration mode and, when one is required, the code.</summary>
    public static (Mode mode, string? code) Current()
    {
        if (string.IsNullOrWhiteSpace(FilePath)) return (Mode.Open, null);
        try
        {
            if (!File.Exists(FilePath)) return (Mode.Closed, null);
            var code = File.ReadAllText(FilePath).Trim();
            return code.Length == 0 ? (Mode.Closed, null) : (Mode.CodeRequired, code);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"[MUD] Registration code file unreadable ({ex.Message}); registration closed");
            return (Mode.Closed, null);
        }
    }

    /// <summary>Compares a typed code with the required one in constant time (case-sensitive, trimmed).</summary>
    public static bool Matches(string required, string? typed)
    {
        var a = Encoding.UTF8.GetBytes(required);
        var b = Encoding.UTF8.GetBytes((typed ?? "").Trim());
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
