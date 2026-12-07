using RuTeams.Application.Common;
using Shouldly;
using Xunit;

namespace RuTeams.UnitTests.Files;

public sealed class FileRulesTests
{
    [Theory]
    [InlineData("malware.exe")]
    [InlineData("MALWARE.EXE")]
    [InlineData("script.Ps1")]
    [InlineData("library.dll")]
    [InlineData("archive.iso")]
    public void IsAllowed_blocks_forbidden_extensions_case_insensitively(string fileName)
    {
        FileRules.IsAllowed(fileName).ShouldBeFalse();
    }

    [Theory]
    [InlineData("report.pdf")]
    [InlineData("Slides.PPTX")]
    [InlineData("notes.txt")]
    [InlineData("no-extension")]
    public void IsAllowed_accepts_regular_files(string fileName)
    {
        FileRules.IsAllowed(fileName).ShouldBeTrue();
    }
}