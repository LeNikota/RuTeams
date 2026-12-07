using System.Text.RegularExpressions;
using RuTeams.Infrastructure.Common;
using Shouldly;
using Xunit;

namespace RuTeams.UnitTests.Domain;

public sealed partial class InviteCodeGeneratorTests
{
    [Fact]
    public void Generate_returns_eight_characters_from_the_alphabet()
    {
        var code = new InviteCodeGenerator().Generate();

        code.Length.ShouldBe(8);
        InviteCodePattern().IsMatch(code).ShouldBeTrue();
    }

    [Fact]
    public void Generate_produces_mostly_distinct_codes()
    {
        var generator = new InviteCodeGenerator();

        var distinct = Enumerable.Range(0, 1000).Select(_ => generator.Generate()).Distinct().Count();

        distinct.ShouldBeGreaterThanOrEqualTo(990);
    }

    [GeneratedRegex("^[A-HJ-NP-Z2-9]{8}$")]
    private static partial Regex InviteCodePattern();
}