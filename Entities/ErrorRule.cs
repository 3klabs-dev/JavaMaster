using System.ComponentModel.DataAnnotations;

namespace JavaMaster.Api.Entities;

/// <summary>
/// One row of the friendly-error table. The pattern is matched against a
/// normalized Java compiler error, and Message/Help become what the learner
/// sees in the practice output panel. Rows can be edited in SSMS without a
/// redeploy; FriendlyErrorService caches them for 10 minutes.
/// </summary>
public class ErrorRule
{
    public int Id { get; set; }

    /// <summary>Regex tested against the normalized javac error.</summary>
    [MaxLength(300)] public string Pattern { get; set; } = "";

    /// <summary>Friendly message. {1}, {2} are replaced by the regex groups.</summary>
    [MaxLength(300)] public string Message { get; set; } = "";

    [MaxLength(300)] public string Help { get; set; } = "";

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
