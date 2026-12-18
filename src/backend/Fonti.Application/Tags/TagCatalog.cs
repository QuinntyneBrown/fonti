using Fonti.Domain;
using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>A tag as the owner typed it in the tag dialog, or sent it to the API.</summary>
public sealed record TagDraft(string? Name, string? Colour, string? Description);

/// <summary>
/// Creates a tag and changes its name, colour and description (L2-078). The name follows the one
/// rule of <see cref="Tag.NameOf"/>, as it does where a source is tagged (L2-063).
/// </summary>
public sealed class TagCatalog(ITagStore tags)
{
    public const string NoSuchTag = "No tag with that ID.";

    /// <exception cref="InvalidInputException">The name, the colour or the description breaks its rule, or another tag has the name.</exception>
    public async Task<TagView> CreateAsync(TagDraft draft, CancellationToken cancellationToken)
    {
        var (name, colour) = Checked(draft);
        return Shown(new TagUse(Kept(await tags.AddAsync(name, colour, draft.Description, cancellationToken)), 0, 0, 0));
    }

    /// <exception cref="InvalidInputException">The name, the colour or the description breaks its rule, or another tag has the name.</exception>
    /// <exception cref="NotFoundException">There is no tag with that ID.</exception>
    public async Task<TagView> EditAsync(string id, TagDraft draft, CancellationToken cancellationToken)
    {
        var (name, colour) = Checked(draft);
        var number = Tag.NumberIn(id) ?? throw new NotFoundException(NoSuchTag);
        var change = await tags.ChangeAsync(number, name, colour, draft.Description, cancellationToken) ?? throw new NotFoundException(NoSuchTag);
        Kept(change);
        return Shown((await tags.ListAsync(cancellationToken)).Single(use => use.Tag.Number == number));
    }

    internal static TagView Shown(TagUse use) => new(
        use.Tag.Id, use.Tag.Name, use.Tag.Colour.KebabName(), use.Tag.Description, use.Tag.CreatedBy, use.Tag.CreatedAt, use.Sources, use.Jobs, use.Campaigns);

    private static (string Name, TagColour Colour) Checked(TagDraft draft)
    {
        var name = Tag.NameOf(draft.Name ?? "") ?? throw new InvalidInputException(Tag.NameRule);
        var colours = EnumNames.All<TagColour>();
        var colour = colours.FirstOrDefault(c => c.Equals(draft.Colour?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidInputException(Tag.ColourRule);
        if (draft.Description?.Trim().Length > Tag.LongestDescription)
        {
            throw new InvalidInputException(Tag.DescriptionRule);
        }

        return (name, EnumNames.Parse<TagColour>(colour));
    }

    private static Tag Kept(TagChange change) =>
        change.Saved ?? throw new InvalidInputException(change.TakenBy is { } other ? Tag.Taken(other) : change.Refusal ?? Tag.NameRule);
}
