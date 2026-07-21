using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using FluentAssertions;
using Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace API.Tests;

public class TestingWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor is not null) services.Remove(descriptor);

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseInMemoryDatabase("integration-tests"));

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        });
    }
}

public class ProductsControllerIntegrationTests : IClassFixture<TestingWebAppFactory>
{
    private readonly TestingWebAppFactory _factory;

    public ProductsControllerIntegrationTests(TestingWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithoutToken_Returns_Unauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/products");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Health_Returns_Ok()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_And_Access_Products_EndToEnd()
    {
        var client = _factory.CreateClient();

        // Register
        var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Username = $"user_{Guid.NewGuid():N}".Substring(0, 20),
            Email = $"{Guid.NewGuid():N}@test.io",
            Password = "Password123!"
        });
        reg.EnsureSuccessStatusCode();

        var token = await reg.Content.ReadFromJsonAsync<TokenResponse>();
        token!.AccessToken.Should().NotBeNullOrEmpty();

        // Call protected endpoint with token
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.AccessToken);
        var getAll = await client.GetAsync("/api/v1/products");
        getAll.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
