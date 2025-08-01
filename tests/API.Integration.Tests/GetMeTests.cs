using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace API.Integration.Tests;

[TestFixture]
public class GetMeTests
{
    private WebApplicationFactory<Program> _factory;

    [SetUp]
    public void Setup()
    {
        _factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices((context, services) =>
            {
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.TokenValidationParameters.ValidateIssuerSigningKey = false;
                    options.TokenValidationParameters.ValidateIssuer = false;
                    options.TokenValidationParameters.ValidateAudience = false;
                    options.TokenValidationParameters.ValidateLifetime = false;
                    options.TokenValidationParameters.RequireSignedTokens = false;
                });
            });
        });
    }

    [Test]
    public async Task GetMe_Should_ReturnOk()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", GetJwtToken());

        var response = await client.GetAsync("/me");

        Assert.Multiple(async () =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var content = await response.Content.ReadAsStringAsync();

            var result = JsonSerializer.Deserialize<JsonElement>(content);
            Assert.That(result.TryGetProperty("email", out var email), Is.True);
            Assert.That(email.GetString(), Is.EqualTo("test@example.com"));
        });
    }

    [TearDown]
    public void TearDown()
    {
        _factory?.Dispose();
    }

    private static string GetJwtToken()
    {
        var token = new JwtSecurityToken(
            issuer: "http://localhost",
            audience: "http://localhost",
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: null,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, "test@example.com")
            ]
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}