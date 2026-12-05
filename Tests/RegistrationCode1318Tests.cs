using System;
using System.IO;
using FluentAssertions;
using UsurperRemake.BBS;
using UsurperRemake.Server;
using Xunit;

/// <summary>
/// --registration-code-file: an optional invite code for new accounts on a MUD server.
/// No option: registration open. A file with a code: the code is required. An empty or
/// missing file: registration closed. The file is read on every attempt.
/// </summary>
[Collection("SharedGameSingletons")]
public class RegistrationCode1318Tests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("regcode").FullName;
    private readonly string? _savedPath = RegistrationCode.FilePath;

    public void Dispose()
    {
        RegistrationCode.FilePath = _savedPath;
        Directory.Delete(_dir, recursive: true);
    }

    private string CodeFile(string? contents)
    {
        var path = Path.Combine(_dir, "code.txt");
        if (contents == null) { if (File.Exists(path)) File.Delete(path); }
        else File.WriteAllText(path, contents);
        return path;
    }

    [Fact]
    public void Without_the_option_registration_is_open()
    {
        RegistrationCode.FilePath = null;
        RegistrationCode.Current().mode.Should().Be(RegistrationCode.Mode.Open);
    }

    [Fact]
    public void A_code_in_the_file_is_required_trimmed()
    {
        RegistrationCode.FilePath = CodeFile("  tunnel-42 \n");
        var (mode, code) = RegistrationCode.Current();
        mode.Should().Be(RegistrationCode.Mode.CodeRequired);
        code.Should().Be("tunnel-42");
    }

    [Fact]
    public void An_empty_or_missing_file_closes_registration()
    {
        RegistrationCode.FilePath = CodeFile("   \n");
        RegistrationCode.Current().mode.Should().Be(RegistrationCode.Mode.Closed);
        RegistrationCode.FilePath = CodeFile(null);
        RegistrationCode.Current().mode.Should().Be(RegistrationCode.Mode.Closed);
    }

    [Fact]
    public void The_file_is_read_on_every_attempt()
    {
        RegistrationCode.FilePath = CodeFile("first");
        RegistrationCode.Current().code.Should().Be("first");
        CodeFile("second");
        RegistrationCode.Current().code.Should().Be("second");
    }

    [Theory]
    [InlineData("tunnel-42", true)]
    [InlineData("  tunnel-42  ", true)]
    [InlineData("Tunnel-42", false)]
    [InlineData("tunnel-4", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Codes_match_exactly_apart_from_surrounding_spaces(string? typed, bool expected)
    {
        RegistrationCode.Matches("tunnel-42", typed).Should().Be(expected);
    }

    [Fact]
    public void The_command_line_option_sets_the_file()
    {
        RegistrationCode.FilePath = null;
        DoorMode.ParseCommandLineArgs(new[] { "--registration-code-file", "/var/usurper/code.txt" });
        RegistrationCode.FilePath.Should().Be("/var/usurper/code.txt");
    }
}
