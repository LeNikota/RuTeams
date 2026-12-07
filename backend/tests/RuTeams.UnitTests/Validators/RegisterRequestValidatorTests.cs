using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Validators.Auth;
using Shouldly;
using Xunit;

namespace RuTeams.UnitTests.Validators;

public sealed class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    [Theory]
    [InlineData("short1")]
    [InlineData("alllettersonly")]
    [InlineData("12345678")]
    public void Rejects_passwords_that_are_too_short_or_lack_letter_and_digit(string password)
    {
        var result = _validator.Validate(new RegisterRequest("user@example.com", "User", password));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Password");
    }

    [Fact]
    public void Accepts_a_valid_request()
    {
        var result = _validator.Validate(new RegisterRequest("user@example.com", "User", "Password1"));

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Rejects_invalid_email(string email)
    {
        var result = _validator.Validate(new RegisterRequest(email, "User", "Password1"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void Rejects_blank_display_name()
    {
        var result = _validator.Validate(new RegisterRequest("user@example.com", "  ", "Password1"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Fact]
    public void Rejects_display_name_longer_than_50_characters()
    {
        var result = _validator.Validate(new RegisterRequest("user@example.com", new string('a', 51), "Password1"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Fact]
    public void Rejects_password_longer_than_128_characters()
    {
        var result = _validator.Validate(new RegisterRequest("user@example.com", "User", $"a1{new string('x', 128)}"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Password");
    }

    [Fact]
    public void Rejects_email_longer_than_256_characters()
    {
        var email = $"{new string('a', 250)}@example.com";

        var result = _validator.Validate(new RegisterRequest(email, "User", "Password1"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void Accepts_boundary_lengths()
    {
        var request = new RegisterRequest($"{new string('a', 240)}@example.com", new string('b', 50), "Password1");

        _validator.Validate(request).IsValid.ShouldBeTrue();
    }
}