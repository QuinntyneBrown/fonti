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

    /// <summary>Every profile, by ID.</summary>
    /// <exception cref="InvalidProfileException">A file has problems. Those of every file are named.</exception>
    Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken);
}
