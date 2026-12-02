using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Services;

public interface ICurrentUserService
{
    Task<User> GetAsync();
}

// TEMPORARY: everyone is the test user until Google login is built.
// When login exists, this is the only file that changes.
public class CurrentUserService : ICurrentUserService
{
    public const string TestObjectId = "test-user";

    private readonly AppDbContext _db;
    public CurrentUserService(AppDbContext db) => _db = db;

    public async Task<User> GetAsync()
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.MicrosoftObjectId == TestObjectId);
        if (user != null) return user;

        user = new User
        {
            MicrosoftObjectId = TestObjectId,
            Email = "test.student@example.com",
            FullName = "Test Student",
            Coins = GameRules.StartingCoins
        };
        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two first requests can both try to create the test player. The
            // unique index lets only one win. Drop the failed copy and use the
            // row the other request created.
            _db.Entry(user).State = EntityState.Detached;
            return await _db.Users.FirstAsync(u => u.MicrosoftObjectId == TestObjectId);
        }

        await StartingKit.GiveAsync(_db, user);
        return user;
    }
}