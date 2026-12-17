namespace Fonti.Domain.Sources;

/// <summary>What a source publishes (L2-002).</summary>
public enum SourceType
{
    Rss,
    Atom,
    JsonApi,
    Graphql,
    Sitemap,
    Csv,
    Download,
    Html,
}

/// <summary>What a source asks for before it can be read (L2-002).</summary>
public enum SourceAccess
{
    Open,
    ApiKey,
    SignIn,
}
