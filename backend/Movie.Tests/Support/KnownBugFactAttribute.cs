namespace Movie.Tests.Support;

/// <summary>
/// A test for the correct behaviour of something that is broken today. It is skipped, with the reason,
/// so the suite stays green but the bug stays visible. Set RUN_KNOWN_BUGS=1 to run these tests.
/// When a bug is fixed, replace the attribute with [Fact].
/// </summary>
public sealed class KnownBugFactAttribute : FactAttribute
{
    public KnownBugFactAttribute(string reason)
    {
        if (Environment.GetEnvironmentVariable("RUN_KNOWN_BUGS") != "1")
            Skip = $"Known bug: {reason}";
    }
}
