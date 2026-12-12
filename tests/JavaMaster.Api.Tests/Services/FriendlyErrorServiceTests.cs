using JavaMaster.Api.Data;
using JavaMaster.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace JavaMaster.Api.Tests.Services;

public class FriendlyErrorServiceTests
{
    private static async Task<FriendlyErrorService> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("friendly-" + Guid.NewGuid())
            .Options;

        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();   // this seeds the 15 ErrorRules

        return new FriendlyErrorService(db, new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    public async Task MissingSemicolon_UsesTheFirstRule()
    {
        var service = await CreateAsync();
        var stderr = "Practice.java:3: error: ';' expected\r\n    System.out.println(\"Hi\")\r\n    ^\r\n1 error";

        var friendly = await service.TranslateAsync(stderr, "class Main {}");

        Assert.Equal(3, friendly.Line);
        Assert.Equal("Java needs a ; at the end of this line.", friendly.Message);
        Assert.Equal("Add the missing ; and run it again.", friendly.Help);
    }

    [Fact]
    public async Task UnclosedString_UsesTheSecondRule()
    {
        var service = await CreateAsync();

        var friendly = await service.TranslateAsync(
            "Practice.java:2: error: unclosed string literal", "class Main {}");

        Assert.Equal(2, friendly.Line);
        Assert.Contains("closing quotation mark", friendly.Message);
    }

    [Fact]
    public async Task LowercaseString_SuggestsTheCapitalLetter()
    {
        var service = await CreateAsync();
        var stderr = "Practice.java:2: error: cannot find symbol\r\n  symbol:   class string\r\n  location: class Main";

        var friendly = await service.TranslateAsync(stderr, "string name = \"x\";");

        Assert.Equal(2, friendly.Line);
        Assert.Contains("String", friendly.Message);
        Assert.Contains("capital", friendly.Help);
    }

    [Fact]
    public async Task DecimalIntoInt_ExplainsDouble()
    {
        var service = await CreateAsync();

        var friendly = await service.TranslateAsync(
            "Practice.java:4: error: incompatible types: possible lossy conversion from double to int",
            "class Main {}");

        Assert.Equal(4, friendly.Line);
        Assert.Contains("double", friendly.Message);
    }

    [Fact]
    public void RuntimeError_IsFriendly()
    {
        var friendly = FriendlyErrorService.FromRuntimeError(
            "Error: Could not find or load main class Main");

        Assert.Contains("Main", friendly.Message);
    }
}
