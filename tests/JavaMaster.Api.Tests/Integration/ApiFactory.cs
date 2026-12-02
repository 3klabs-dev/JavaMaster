using System.Text.Json;
using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;
using Microsoft.AspNetCore.Hosting;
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

        var me = new User
        {
            MicrosoftObjectId = "test-user",
            Email = "test.student@example.com",
            FullName = "Test Student",
            Coins = 80
        };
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
}
