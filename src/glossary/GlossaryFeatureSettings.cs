namespace J4JSoftware.BlazorSupport;

public interface IGlossaryFeatureSettings
{
    bool Enabled { get; }
    string ApiRoutePrefix { get; }
    bool MatchFirstOccurrenceOnly { get; }
}

public sealed record GlossaryFeatureSettings : IGlossaryFeatureSettings
{
    public const string SectionName = "Glossary";

    public bool Enabled { get; init; } = true;
    public string ApiRoutePrefix { get; init; } = "/glossary-api";
    public bool MatchFirstOccurrenceOnly { get; init; } = true;
}

