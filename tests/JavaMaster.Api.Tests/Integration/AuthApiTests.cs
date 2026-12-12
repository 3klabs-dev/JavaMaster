using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace JavaMaster.Api.Tests.Integration;

public class AuthApiTests
{
    [Fact]
    public async Task Api_WithoutLogin_Returns401()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var me = await client.GetAsync("/api/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Signup_CreatesTheAccount_AndSignsThePlayerIn()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var signup = await client.PostAsJsonAsync("/api/auth/signup", new
        {
            username = "newlearner",
            password = "Passw0rd!"
        });
        signup.EnsureSuccessStatusCode();

        var me = await client.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal("newlearner", me.GetProperty("fullName").GetString());
        Assert.True(me.GetProperty("coins").GetInt32() > 0);
    }

    [Fact]
    public async Task Signup_RejectsADuplicateUsername_RegardlessOfCase()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/auth/signup", new
        {
            username = "learner.one",
            password = "Passw0rd!"
        });
        first.EnsureSuccessStatusCode();

        var duplicate = await client.PostAsJsonAsync("/api/auth/signup", new
        {
            username = "LEARNER.ONE",
            password = "Passw0rd!"
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Login_WithTheWrongPassword_IsRejected_AndLocksTheUsername()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var signup = await client.PostAsJsonAsync("/api/auth/signup", new
        {
            username = "throttled",
            password = "Passw0rd!"
        });
        signup.EnsureSuccessStatusCode();
        await client.PostAsync("/api/auth/logout", null);

        for (var i = 0; i < 5; i++)
        {
            var bad = await client.PostAsJsonAsync("/api/auth/login", new
            {
                username = "throttled",
                password = "wrong-password"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        }

        // Even the right password is refused while the lockout is active.
        var locked = await client.PostAsJsonAsync("/api/auth/login", new
        {
            username = "throttled",
            password = "Passw0rd!"
        });
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = await factory.CreateSignedInClientAsync();

        var before = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        var logout = await client.PostAsync("/api/auth/logout", null);
        logout.EnsureSuccessStatusCode();

        var after = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Signup_RejectsWeakOrInvalidInput()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var shortPassword = await client.PostAsJsonAsync("/api/auth/signup", new
        {
            username = "validname",
            password = "short"
        });
        var badName = await client.PostAsJsonAsync("/api/auth/signup", new
        {
            username = "not allowed!",
            password = "Passw0rd!"
        });

        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badName.StatusCode);
    }
}
