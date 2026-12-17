namespace Fonti.Domain.Sources;

/// <summary>What a group of sources is about. A profile's topic has the profile's ID as its slug.</summary>
public sealed class Topic(string slug, string name)
{
    public string Slug { get; } = slug;

    public string Name { get; } = name;
}
