using System.Text.Json;
using System.Net.Http.Json;
using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JavaMaster.Api.Tests.Integration;

/// <summary>
/// Starts the real API with an in-memory database and the real controllers.
/// The startup seeder is skipped because the environment is "Testing".
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string TestUsername = "teststudent";
    public const string TestPassword = "Test1234!";

    private readonly string _databaseName = "JavaMasterTests-" + Guid.NewGuid();
    private bool _seeded;

    public int PrivateDeckId { get; private set; }
    public int PublicDeckId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    public async Task SeedAsync()
    {
        if (_seeded) return;

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        // RankCalculator needs at least one rank, and the real app seeds these
        // at startup. The test host skips startup seeding, so add them here.
        db.Ranks.AddRange(
            new Rank { Name = "Starter", MinXp = 0, MaxXp = 300, IconFile = "starter.png" },
            new Rank { Name = "Legend", MinXp = 300, MaxXp = 999999, IconFile = "legend.png" });
        await db.SaveChangesAsync();

        var me = new User
        {
            Username = TestUsername,
            MicrosoftObjectId = "test-user",
            Email = "test.student@example.com",
            FullName = "Test Student",
            Coins = 80
        };
        me.PasswordHash = new PasswordHasher<User>().HashPassword(me, TestPassword);
        var owner = new User
        {
            MicrosoftObjectId = "owner",
            Email = "owner@example.com",
            FullName = "Deck Owner"
        };
        db.Users.AddRange(me, owner);
        await db.SaveChangesAsync();

        var hint = new ShopItem
        {
            Code = "HINT",
            Name = "Hints",
            Description = "Test hint",
            Price5Pack = 30,
            Price10Pack = 55
        };
        db.ShopItems.Add(hint);
        await db.SaveChangesAsync();
        db.UserInventory.Add(new UserInventory
        {
            UserId = me.Id,
            ShopItemId = hint.Id,
            Quantity = 10
        });
        await db.SaveChangesAsync();

        var cards = JsonSerializer.Serialize(new[]
        {
            new
            {
                id = 1,
                type = "multiple-choice",
                question = "Pick the correct option",
                options = new[] { "A", "B" },
                correct = 1
            }
        });

        var privateDeck = new Deck
        {
            OwnerUserId = owner.Id,
            Name = "Private deck",
            CoverNumber = 1,
            ItemCount = 1,
            Share = "private",
            ShareCode = "PRIV01",
            Cards = cards,
            QuestionTypes = "[\"multiple-choice\"]"
        };
        var publicDeck = new Deck
        {
            OwnerUserId = owner.Id,
            Name = "Public deck",
            CoverNumber = 2,
            ItemCount = 1,
            Share = "public",
            ShareCode = "PUB001",
            Cards = cards,
            QuestionTypes = "[\"multiple-choice\"]"
        };
        db.Decks.AddRange(privateDeck, publicDeck);
        await db.SaveChangesAsync();

        PrivateDeckId = privateDeck.Id;
        PublicDeckId = publicDeck.Id;
        _seeded = true;
    }

    /// <summary>
    /// A client that has signed in as the seeded test student, so it can call
    /// the authenticated API the way the browser does.
    /// </summary>
    public async Task<HttpClient> CreateSignedInClientAsync()
    {
        await SeedAsync();

        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            username = TestUsername,
            password = TestPassword
        });
        login.EnsureSuccessStatusCode();
        return client;
    }
}
