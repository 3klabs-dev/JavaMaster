using System.Security.Cryptography;
using System.Text.Json;
using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;
using JavaMaster.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Controllers;

[ApiController]
[Route("api/decks")]
public class DecksController : ControllerBase
{
    private static readonly string[] ShareValues = { "public", "private" };

    // No 0/O or 1/I, so a code is easy to read out loud.
    private const string ShareCodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly AppDbContext _db;
    private readonly ICurrentUserService _me;

    public DecksController(AppDbContext db, ICurrentUserService me)
    {
        _db = db;
        _me = me;
    }

    // Every field is optional because the deck builder saves partial changes:
    // the older Create Deck page sends Items + Types, the builder sends Cards.
    public record DeckRequest(
        string? Name,
        string? Description,
        int? Cover,
        int? Items,
        string[]? Types,
        string? Share,
        JsonElement? Cards);

    public record DeckCheckRequest(Guid SessionId, int CardIndex, JsonElement Answer);
    public record DeckRevealRequest(Guid SessionId, int CardIndex);
    public record DeckHintRequest(Guid SessionId, int CardIndex, int[]? Exclude);
    public record DeckFinishRequest(Guid SessionId);

    private record StudyAnswerState(bool FirstTryCorrect, int Attempts);

    // The player's own decks, newest edited first.
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var user = await _me.GetAsync();
        var decks = await _db.Decks
            .AsNoTracking()
            .Where(d => d.OwnerUserId == user.Id)
            .OrderByDescending(d => d.UpdatedAt)
            .ToListAsync();

        return Ok(decks.Select(d => Summary(d, user.Id)));
    }

    // A deck opens for its owner, and for anyone with the link when it is public.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var user = await _me.GetAsync();
        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (deck == null) return NotFound(new { error = "Deck not found." });
        if (deck.OwnerUserId != user.Id && deck.Share != "public")
            return NotFound(new { error = "Deck not found." });

        return deck.OwnerUserId == user.Id
            ? Ok(Summary(deck, user.Id))
            : Ok(PublicSummary(deck));
    }

    // A shared deck shows its details but not its cards or answer keys.
    [HttpGet("code/{code}")]
    public async Task<IActionResult> FindByCode(string code)
    {
        var clean = (code ?? "").Trim().ToUpperInvariant();
        if (clean.Length != GameRules.DeckShareCodeLength)
            return NotFound(new { error = "No public deck matches that code." });

        var found = await _db.Decks
            .AsNoTracking()
            .Where(d => d.ShareCode == clean && d.Share == "public")
            .Select(d => new { d.Id })
            .FirstOrDefaultAsync();

        if (found == null) return NotFound(new { error = "No public deck matches that code." });
        return Ok(new { id = found.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] DeckRequest req)
    {
        var user = await _me.GetAsync();

        var applied = Apply(req, null);
        if (applied.error != null) return BadRequest(new { error = applied.error });

        var deck = applied.deck!;
        deck.OwnerUserId = user.Id;
        deck.ShareCode = await NewShareCodeAsync();
        deck.CreatedAt = DateTime.UtcNow;
        deck.UpdatedAt = deck.CreatedAt;

        _db.Decks.Add(deck);
        await _db.SaveChangesAsync();

        return StatusCode(201, Summary(deck, user.Id));
    }

    // Publishes or saves a deck. Only the fields that were sent are replaced.
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] DeckRequest req)
    {
        var user = await _me.GetAsync();
        var deck = await _db.Decks.FirstOrDefaultAsync(d => d.Id == id && d.OwnerUserId == user.Id);
        if (deck == null) return NotFound(new { error = "Deck not found." });

        var applied = Apply(req, deck);
        if (applied.error != null) return BadRequest(new { error = applied.error });

        deck.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(Summary(deck, user.Id));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _me.GetAsync();
        var deck = await _db.Decks.FirstOrDefaultAsync(d => d.Id == id && d.OwnerUserId == user.Id);
        if (deck == null) return NotFound(new { error = "Deck not found." });

        _db.Decks.Remove(deck);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Public or Private. This does not move UpdatedAt, because changing who can
    // see a deck is not an edit of its cards.
    [HttpPatch("{id:int}/share")]
    public async Task<IActionResult> SetShare(int id, [FromBody] DeckRequest? req)
    {
        var share = req?.Share ?? "";
        if (!ShareValues.Contains(share))
            return BadRequest(new { error = "Share must be public or private." });

        var user = await _me.GetAsync();
        var deck = await _db.Decks.FirstOrDefaultAsync(d => d.Id == id && d.OwnerUserId == user.Id);
        if (deck == null) return NotFound(new { error = "Deck not found." });

        deck.Share = share;
        await _db.SaveChangesAsync();
        return Ok(new { id = deck.Id, share = deck.Share });
    }

    // Starts a study session. The browser gets questions without answer keys.
    [HttpGet("{id:int}/study")]
    public async Task<IActionResult> Study(int id)
    {
        var user = await _me.GetAsync();
        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (deck == null || (deck.OwnerUserId != user.Id && deck.Share != "public"))
            return NotFound(new { error = "Deck not found." });

        var questions = DeckStudy.Questions(deck.Cards);
        if (questions.Count == 0)
            return BadRequest(new { error = "This deck has no playable cards yet." });

        var session = new DeckStudySession { UserId = user.Id, DeckId = deck.Id };
        _db.DeckStudySessions.Add(session);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            sessionId = session.Id,
            deck = DeckInfo(deck, user.Id, questions.Count),
            rules = new
            {
                passAccuracy = GameRules.DeckPassAccuracy,
                xpReward = GameRules.DeckCompletionXp,
                coinsReward = GameRules.DeckCompletionCoins,
                refillCost = GameRules.DeckRefillCost,
                maxHintsPerQuestion = GameRules.DeckMaxHintsPerQuestion
            },
            questions
        });
    }

    // One answer. The server checks it and remembers whether the first try was right.
    [HttpPost("{id:int}/check")]
    public async Task<IActionResult> Check(int id, [FromBody] DeckCheckRequest? req)
    {
        if (req == null) return BadRequest(new { error = "Missing answer." });

        var user = await _me.GetAsync();
        var session = await FindSessionAsync(id, req.SessionId, user.Id);
        if (session == null || session.CompletedAt != null)
            return BadRequest(new { error = "This study session is not active." });

        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        var card = deck == null ? null : DeckStudy.CardAt(deck.Cards, req.CardIndex);
        if (card == null || DeckStudy.Reveal(card.Value) == null)
            return BadRequest(new { error = "Unknown card." });

        var result = DeckStudy.Check(card.Value, req.Answer);
        var key = req.CardIndex.ToString();
        var answers = ReadAnswers(session.AnswersJson);
        if (answers.TryGetValue(key, out var existing))
            answers[key] = existing with { Attempts = existing.Attempts + 1 };
        else
            answers[key] = new StudyAnswerState(result.Correct, 1);

        session.AnswersJson = JsonSerializer.Serialize(answers);
        await _db.SaveChangesAsync();
        return Ok(new { correct = result.Correct, wrong = result.Wrong });
    }

    // Reveal is an explicit hint, so it marks the card as not correct on the first try.
    [HttpPost("{id:int}/reveal")]
    public async Task<IActionResult> Reveal(int id, [FromBody] DeckRevealRequest? req)
    {
        if (req == null) return BadRequest(new { error = "Missing card." });

        var user = await _me.GetAsync();
        var session = await FindSessionAsync(id, req.SessionId, user.Id);
        if (session == null || session.CompletedAt != null)
            return BadRequest(new { error = "This study session is not active." });

        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        var card = deck == null ? null : DeckStudy.CardAt(deck.Cards, req.CardIndex);
        var answer = card == null ? null : DeckStudy.Reveal(card.Value);
        if (answer == null) return BadRequest(new { error = "Unknown card." });

        var key = req.CardIndex.ToString();
        var answers = ReadAnswers(session.AnswersJson);
        if (!answers.ContainsKey(key))
            answers[key] = new StudyAnswerState(false, 0);   // not right on the first try
        session.AnswersJson = JsonSerializer.Serialize(answers);
        await _db.SaveChangesAsync();
        return Ok(new { answer });
    }

    // A hint only names a wrong option; it never sends the correct answer.
    [HttpPost("{id:int}/hint")]
    public async Task<IActionResult> Hint(int id, [FromBody] DeckHintRequest? req)
    {
        if (req == null) return BadRequest(new { error = "Missing card." });

        var user = await _me.GetAsync();
        var session = await FindSessionAsync(id, req.SessionId, user.Id);
        if (session == null || session.CompletedAt != null)
            return BadRequest(new { error = "This study session is not active." });

        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        var card = deck == null ? null : DeckStudy.CardAt(deck.Cards, req.CardIndex);
        if (card == null) return BadRequest(new { error = "Unknown card." });

        var index = DeckStudy.Hint(card.Value, req.Exclude ?? Array.Empty<int>());
        if (index == null) return Ok(new { index = (int?)null, quantity = (int?)null });

        // The server spends the hint, so calling this endpoint directly cannot
        // bypass the inventory the way a browser-only check could.
        await using var tx = await _db.Database.BeginTransactionAsync();
        var lockedUser = await UserRowLock.AcquireAsync(_db, _me);
        var hintItem = await _db.ShopItems.FirstOrDefaultAsync(s => s.Code == "HINT" && s.IsActive);
        if (hintItem == null)
            return BadRequest(new { error = "Hints are not available right now." });

        var inventory = await _db.UserInventory.FindAsync(lockedUser.Id, hintItem.Id);
        var owned = inventory?.Quantity ?? 0;
        if (owned < 1)
            return BadRequest(new { error = "You have no hints left.", owned });

        inventory!.Quantity = owned - 1;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new { index, quantity = inventory.Quantity });
    }

    // Finishing a deck pays XP and coins once. The score comes from the
    // server-side first-try results, never from a number sent by the browser.
    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> Complete(int id, [FromBody] DeckFinishRequest? req)
    {
        if (req == null || req.SessionId == Guid.Empty)
            return BadRequest(new { error = "Missing study session." });

        var access = await _me.GetAsync();
        var session = await FindSessionAsync(id, req.SessionId, access.Id);
        if (session == null) return NotFound(new { error = "Study session not found." });
        if (session.CompletedAt != null)
            return BadRequest(new { error = "This study session is already finished." });

        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (deck == null) return NotFound(new { error = "Deck not found." });

        var total = DeckStudy.Questions(deck.Cards).Count;
        var answers = ReadAnswers(session.AnswersJson);
        var correct = answers.Values.Count(a => a.FirstTryCorrect);
        var accuracy = total == 0 ? 0 : (int)Math.Round(correct * 100.0 / total);

        if (accuracy < GameRules.DeckPassAccuracy)
        {
            // Leave the session open so the same attempt can be retried.
            return BadRequest(new
            {
                error = $"You need at least {GameRules.DeckPassAccuracy}% accuracy to pass.",
                accuracy
            });
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        var user = await UserRowLock.AcquireAsync(_db, _me);

        var progress = await _db.UserDeckProgress.FindAsync(user.Id, deck.Id);
        var firstTime = progress == null;
        var xp = firstTime ? GameRules.DeckCompletionXp : 0;
        var coins = firstTime ? GameRules.DeckCompletionCoins : 0;

        var ranks = await _db.Ranks.ToListAsync();
        var rankBefore = RankCalculator.For(user.TotalXp, ranks);
        var xpBefore = user.TotalXp;

        user.TotalXp += xp;
        user.XpUpdatedAt = DateTime.UtcNow;
        user.Coins += coins;

        if (progress == null)
        {
            progress = new UserDeckProgress { UserId = user.Id, DeckId = deck.Id };
            _db.UserDeckProgress.Add(progress);
        }
        progress.TimesCompleted++;
        progress.BestAccuracy = Math.Max(progress.BestAccuracy, accuracy);
        progress.LastPlayedAt = DateTime.UtcNow;
        session.CompletedAt = DateTime.UtcNow;

        var rankAfter = RankCalculator.For(user.TotalXp, ranks);
        if (firstTime)
            NotificationService.Add(
                _db, user.Id,
                $"You finished {deck.Name}. +{xp} XP, +{coins} coins.",
                "🎉", "deck");
        if (rankAfter.Name != rankBefore.Name)
            NotificationService.Add(
                _db, user.Id,
                $"You reached the {rankAfter.Name} rank!",
                "⭐", "rank");

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new
        {
            xpBefore,
            xpAfter = user.TotalXp,
            xpEarned = xp,
            rankBefore = rankBefore.Name,
            rankAfter = rankAfter.Name,
            rankIcon = "/rank titles/" + rankAfter.IconFile,
            rankMinXp = rankAfter.RankMinXp,
            rankMaxXp = rankAfter.RankMaxXp,
            coinsEarned = coins,
            coinsTotal = user.Coins,
            firstTime,
            accuracy,
            bestAccuracy = progress.BestAccuracy
        });
    }

    // Leaderboard: one row per player, using their best passed run. Failed runs
    // (at or below 40%) are left out. Your own row is returned even if it is
    // outside the top ten.
    [HttpGet("{id:int}/leaderboard")]
    public async Task<IActionResult> Leaderboard(int id)
    {
        var user = await _me.GetAsync();
        var deck = await _db.Decks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (deck == null || (deck.OwnerUserId != user.Id && deck.Share != "public"))
            return NotFound(new { error = "Deck not found." });

        var ranks = await _db.Ranks.AsNoTracking().ToListAsync();

        var rows = await _db.UserDeckProgress
            .Where(p => p.DeckId == id && p.BestAccuracy > 40)
            .Join(_db.Users.Where(u => !u.IsDeleted), p => p.UserId, u => u.Id,
                  (p, u) => new
                  {
                      p.UserId,
                      u.FullName,
                      u.AvatarPath,
                      u.TotalXp,
                      p.BestAccuracy,
                      p.LastPlayedAt
                  })
            .ToListAsync();

        // Highest accuracy first; the earlier run wins a tie. The order is
        // decided here, not in SQL, so the rank number and "isYou" stay in sync.
        var board = rows
            .OrderByDescending(r => r.BestAccuracy)
            .ThenBy(r => r.LastPlayedAt)
            .Select((r, i) =>
            {
                var rank = RankCalculator.For(r.TotalXp, ranks);
                return new
                {
                    rank = i + 1,
                    name = r.FullName,
                    avatar = r.AvatarPath ?? MeController.DefaultAvatar,
                    rankName = rank.Name,
                    rankIcon = "/rank titles/" + rank.IconFile,
                    accuracy = r.BestAccuracy,
                    isYou = r.UserId == user.Id
                };
            })
            .ToList();

        return Ok(new
        {
            entries = board.Take(10),
            you = board.FirstOrDefault(b => b.isYou),
            players = board.Count
        });
    }

    private Task<DeckStudySession?> FindSessionAsync(int deckId, Guid sessionId, int userId) =>
        _db.DeckStudySessions.FirstOrDefaultAsync(s =>
            s.Id == sessionId && s.UserId == userId && s.DeckId == deckId);

    private static Dictionary<string, StudyAnswerState> ReadAnswers(string json)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, StudyAnswerState>>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    private static object DeckInfo(Deck deck, int userId, int items)
    {
        string[] types;
        try { types = JsonSerializer.Deserialize<string[]>(deck.QuestionTypes) ?? Array.Empty<string>(); }
        catch (JsonException) { types = Array.Empty<string>(); }

        return new
        {
            id = deck.Id,
            name = deck.Name,
            cover = deck.CoverNumber,
            items,
            share = deck.Share,
            shareCode = deck.ShareCode,
            isOwner = deck.OwnerUserId == userId,
            types
        };
    }

    private record Applied(Deck? deck, string? error);

    // Validates the request and applies it to a new deck (create) or a stored deck (update).
    private static Applied Apply(DeckRequest req, Deck? target)
    {
        var deck = target ?? new Deck();
        var isCreate = target == null;

        if (isCreate || req.Name != null)
        {
            var name = req.Name?.Trim() ?? "";
            if (name.Length == 0)
                return new(null, "Enter a deck name.");
            if (name.Length > GameRules.DeckNameMaxLength)
                return new(null, $"Deck name can be at most {GameRules.DeckNameMaxLength} characters.");
            deck.Name = name;
        }

        if (req.Description != null)
        {
            var description = req.Description.Trim();
            if (description.Length > GameRules.DeckDescriptionMaxLength)
                return new(null, $"Description can be at most {GameRules.DeckDescriptionMaxLength} characters.");
            deck.Description = description.Length == 0 ? null : description;
        }

        if (isCreate || req.Cover != null)
        {
            if (req.Cover == null || req.Cover < 1 || req.Cover > GameRules.DeckCoverCount)
                return new(null, "Choose a cover image.");
            deck.CoverNumber = req.Cover.Value;
        }

        if (req.Share != null)
        {
            if (!ShareValues.Contains(req.Share))
                return new(null, "Choose who can see this deck.");
            deck.Share = req.Share;
        }

        if (req.Cards != null)
        {
            // The builder saves the card list as JSON. Keep the important checks here
            // (a real list, the allowed types, a size limit) so the API cannot be used
            // to store an arbitrary blob.
            if (req.Cards.Value.ValueKind != JsonValueKind.Array)
                return new(null, "The cards must be a list.");

            var cards = req.Cards.Value;
            var count = cards.GetArrayLength();
            if (count < 1)
                return new(null, "Add at least one card.");
            if (count > GameRules.DeckCardMaxCount)
                return new(null, $"A deck can have at most {GameRules.DeckCardMaxCount} cards.");

            var json = cards.GetRawText();
            if (json.Length > GameRules.DeckCardsMaxJsonLength)
                return new(null, "This deck is too large to save.");

            var types = new List<string>();
            foreach (var card in cards.EnumerateArray())
            {
                if (card.ValueKind != JsonValueKind.Object ||
                    !card.TryGetProperty("type", out var typeElement) ||
                    typeElement.ValueKind != JsonValueKind.String)
                    return new(null, "Every card needs a type.");

                var type = typeElement.GetString() ?? "";
                if (!GameRules.DeckQuestionTypes.Contains(type))
                    return new(null, $"Unknown card type: {type}");
                if (!types.Contains(type)) types.Add(type);
            }

            deck.Cards = json;
            deck.ItemCount = count;
            deck.QuestionTypes = JsonSerializer.Serialize(
                GameRules.DeckQuestionTypes.Where(types.Contains));
        }
        else if (isCreate)
        {
            // The older Create Deck page sends a target item count and a type list
            // instead of cards. It still works, so that page is not broken.
            if (req.Items == null || !GameRules.DeckItemOptions.Contains(req.Items.Value))
                return new(null, "Select the number of items.");

            var chosen = req.Types ?? Array.Empty<string>();
            if (chosen.Length == 0 || chosen.Any(t => !GameRules.DeckQuestionTypes.Contains(t)))
                return new(null, "Keep at least one question type.");

            deck.ItemCount = req.Items.Value;
            deck.QuestionTypes = JsonSerializer.Serialize(
                GameRules.DeckQuestionTypes.Where(chosen.Contains));
        }

        return new(deck, null);
    }

    private static object Summary(Deck deck, int userId)
    {
        JsonElement cards;
        string[] types;
        try { cards = JsonSerializer.Deserialize<JsonElement>(deck.Cards); }
        catch (JsonException) { cards = JsonSerializer.Deserialize<JsonElement>("[]"); }
        try { types = JsonSerializer.Deserialize<string[]>(deck.QuestionTypes) ?? Array.Empty<string>(); }
        catch (JsonException) { types = Array.Empty<string>(); }

        // Epoch milliseconds keep the browser-side sorting simple (newest edited first).
        static long Ms(DateTime t) =>
            new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

        return new
        {
            id = deck.Id,
            name = deck.Name,
            description = deck.Description,
            cover = deck.CoverNumber,
            items = deck.ItemCount,
            share = deck.Share,
            shareCode = deck.ShareCode,
            isOwner = deck.OwnerUserId == userId,
            types,
            cards,
            createdAt = Ms(deck.CreatedAt),
            updatedAt = Ms(deck.UpdatedAt)
        };
    }

    // A public deck that belongs to someone else: metadata only, no cards.
    private static object PublicSummary(Deck deck)
    {
        string[] types;
        try { types = JsonSerializer.Deserialize<string[]>(deck.QuestionTypes) ?? Array.Empty<string>(); }
        catch (JsonException) { types = Array.Empty<string>(); }

        static long Ms(DateTime t) =>
            new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

        return new
        {
            id = deck.Id,
            name = deck.Name,
            description = deck.Description,
            cover = deck.CoverNumber,
            items = deck.ItemCount,
            share = deck.Share,
            shareCode = deck.ShareCode,
            isOwner = false,
            types,
            cards = Array.Empty<object>(),
            createdAt = Ms(deck.CreatedAt),
            updatedAt = Ms(deck.UpdatedAt)
        };
    }

    // A new random code that is not already used by another deck.
    private async Task<string> NewShareCodeAsync()
    {
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var code = new string(Enumerable.Range(0, GameRules.DeckShareCodeLength)
                .Select(_ => ShareCodeChars[RandomNumberGenerator.GetInt32(ShareCodeChars.Length)])
                .ToArray());
            if (!await _db.Decks.AnyAsync(d => d.ShareCode == code)) return code;
        }
        throw new InvalidOperationException("Could not create a unique deck code.");
    }
}
