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
using Microsoft.Extensions.Configuration;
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
    private readonly bool _compilerEnabled;
    private readonly string? _javaBinPath;
    private bool _seeded;

    public int PrivateDeckId { get; private set; }
    public int PublicDeckId { get; private set; }
    public int RewardDeckId { get; private set; }
    public int SimpleDeckId { get; private set; }
    public int PracticeNodeId { get; private set; }
    public int PracticeQuestionId { get; private set; }
    public int ProjectNodeId { get; private set; }
    public int ProjectQuestionId { get; private set; }

    public ApiFactory() : this(false, null) { }

    internal ApiFactory(bool compilerEnabled, string? javaBinPath)
    {
        _compilerEnabled = compilerEnabled;
        _javaBinPath = javaBinPath;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Practice:EnableCompiler"] = _compilerEnabled ? "true" : "false"
            };
            if (_javaBinPath != null) settings["Java:BinPath"] = _javaBinPath;
            config.AddInMemoryCollection(settings);
        });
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
        var rewardCards = JsonSerializer.Serialize(new object[]
        {
            new { id = 1, type = "multiple-choice", question = "Question 1", options = new[] { "A", "B" }, correct = 1 },
            new { id = 2, type = "multiple-choice", question = "Question 2", options = new[] { "A", "B" }, correct = 1 },
            new { id = 3, type = "multiple-choice", question = "Question 3", options = new[] { "A", "B" }, correct = 1 },
            new { id = 4, type = "multiple-choice", question = "Question 4", options = new[] { "A", "B" }, correct = 1 },
            // answer=false makes selected=1 the correct answer, so the test
            // helper can use the same answer shape for both types.
            new { id = 5, type = "true-false", question = "Question 5", answer = false }
        });
        var rewardDeck = new Deck
        {
            OwnerUserId = owner.Id,
            Name = "Reward deck",
            CoverNumber = 3,
            ItemCount = 5,
            Share = "public",
            ShareCode = "REWD01",
            Cards = rewardCards,
            QuestionTypes = "[\"multiple-choice\",\"true-false\"]"
        };
        var simpleCards = JsonSerializer.Serialize(Enumerable.Range(1, 5).Select(i => new
        {
            id = i,
            type = "multiple-choice",
            question = "Simple " + i,
            options = new[] { "A", "B" },
            correct = 1
        }));
        var simpleDeck = new Deck
        {
            OwnerUserId = owner.Id,
            Name = "Simple deck",
            CoverNumber = 4,
            ItemCount = 5,
            Share = "public",
            ShareCode = "SIMP01",
            Cards = simpleCards,
            QuestionTypes = "[\"multiple-choice\"]"
        };

        db.Decks.AddRange(privateDeck, publicDeck, rewardDeck, simpleDeck);
        await db.SaveChangesAsync();

        PrivateDeckId = privateDeck.Id;
        PublicDeckId = publicDeck.Id;
        RewardDeckId = rewardDeck.Id;
        SimpleDeckId = simpleDeck.Id;

        // A small Learn path for the compiler-behavior tests: one practice node
        // and one Final Test node. The practice node is completed so the Final
        // Test is unlocked.
        var topic = new Topic { Title = "Test topic" };
        var section = new LearnSection { Title = "Test section", SortOrder = 1, IsPublished = true };
        var practiceNode = new LearnNode
        {
            Title = "Test Practice", NodeType = NodeType.Practice, SortOrder = 1, Topic = topic
        };
        var projectNode = new LearnNode
        {
            Title = "Test Final", NodeType = NodeType.Test, SortOrder = 2, Topic = topic
        };
        section.Nodes.AddRange(practiceNode, projectNode);

        var practiceQuestion = new Question
        {
            Code = "test.practice", Topic = topic, Type = QuestionType.FillBlank,
            Prompt = "Type the word right.", Payload = "{}",
            AnswerKey = "{\"accepted\":[\"right\"]}",
            Explanation = "The practice explanation.", IsActive = true
        };
        var projectQuestion = new Question
        {
            Code = "test.project", Topic = topic, Type = QuestionType.Project,
            Prompt = "Build the project.", Payload = "{}",
            AnswerKey = "{\"correctMessage\":\"Built it.\",\"output\":\"\"}",
            Explanation = "The project explanation.", IsActive = true
        };

        db.LearnSections.Add(section);
        db.Questions.AddRange(practiceQuestion, projectQuestion);
        await db.SaveChangesAsync();

        db.NodeQuestions.AddRange(
            new NodeQuestion { LearnNodeId = practiceNode.Id, QuestionId = practiceQuestion.Id, SortOrder = 1 },
            new NodeQuestion { LearnNodeId = projectNode.Id, QuestionId = projectQuestion.Id, SortOrder = 1 });
        db.UserNodeProgress.Add(new UserNodeProgress
        {
            UserId = me.Id, LearnNodeId = practiceNode.Id,
            Status = ProgressStatus.Completed, TimesCompleted = 1
        });
        await db.SaveChangesAsync();

        PracticeNodeId = practiceNode.Id;
        PracticeQuestionId = practiceQuestion.Id;
        ProjectNodeId = projectNode.Id;
        ProjectQuestionId = projectQuestion.Id;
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
