using Fonti.Domain.Profiles;

namespace Fonti.Application.Profiles;

/// <summary>Reads the topic profiles in the data folder. Each read sees the files as they are now.</summary>
public interface IProfileStore
{
    /// <exception cref="InvalidInputException">There is no profile with that ID.</exception>
    /// <exception cref="InvalidProfileException">The file has problems.</exception>
    Task<Profile> LoadAsync(string id, CancellationToken cancellationToken);

    /// <summary>Turns automatic approval on or off (L2-048). Nothing else in the owner's file changes.</summary>
    /// <exception cref="InvalidInputException">There is no profile with that ID.</exception>
    /// <exception cref="InvalidProfileException">The file has problems.</exception>
    Task SetAutoApproveAsync(string id, bool isOn, CancellationToken cancellationToken);

    /// <summary>Every profile file, by ID, each read or with its problems, so that one broken file hides no other.</summary>
    Task<IReadOnlyList<ProfileFile>> ReadAllAsync(CancellationToken cancellationToken);

    /// <summary>One profile file, read or with its problems.</summary>
    /// <exception cref="InvalidInputException">There is no profile with that ID.</exception>
    Task<ProfileFile> ReadAsync(string id, CancellationToken cancellationToken);

    /// <summary>Every profile, by ID.</summary>
    /// <exception cref="InvalidProfileException">A file has problems. Those of every file are named.</exception>
    Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken);
}

/// <summary>A profile file as it was read: the profile, or the problems that stop it, each starting with its JSON path (L2-038).</summary>
/// <param name="Id">The file's name without .json.</param>
/// <param name="File">Its path in the data folder, such as profiles/gta-pregnancy-early-years.json.</param>
public sealed record ProfileFile(string Id, string File, Profile? Profile, IReadOnlyList<string> Problems);
