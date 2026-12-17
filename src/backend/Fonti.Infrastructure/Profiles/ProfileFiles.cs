using Fonti.Application;
using Fonti.Application.Profiles;
using Fonti.Domain.Profiles;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Files;

namespace Fonti.Infrastructure.Profiles;

/// <summary>Keeps each profile in profiles/&lt;profile-id&gt;.json in the data folder (L2-038).</summary>
public sealed class ProfileFiles(DataFolder folder) : IProfileStore
{
    private const string Shipped = "profiles/";

    /// <summary>
    /// Adds the profiles that Fonti ships if the folder has none. Once the owner has a profile,
    /// the folder is theirs: nothing is added or replaced.
    /// </summary>
    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        if (Files().Any())
        {
            return;
        }

        var assembly = typeof(ProfileFiles).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Shipped, StringComparison.Ordinal)))
        {
            await using var profile = assembly.GetManifestResourceStream(name)!;
            await AtomicFile.WriteAsync(Path.Combine(folder.Profiles, name[Shipped.Length..]), file => profile.CopyToAsync(file, cancellationToken));
        }
    }

    public async Task<Profile> LoadAsync(string id, CancellationToken cancellationToken)
    {
        var file = FileOf(id);
        var (profile, problems) = await ReadAsync(file, cancellationToken);
        return profile ?? throw new InvalidProfileException([new InvalidProfile(file, problems)]);
    }

    public async Task SetAutoApproveAsync(string id, bool isOn, CancellationToken cancellationToken)
    {
        await LoadAsync(id, cancellationToken);
        var file = FileOf(id);
        var text = ProfileReader.WithAutoApprove(await File.ReadAllTextAsync(file, cancellationToken), isOn);
        await AtomicFile.WriteAsync(file, stream => stream.WriteAsync(text, cancellationToken).AsTask());
    }

    public async Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken)
    {
        var profiles = new List<Profile>();
        var invalid = new List<InvalidProfile>();
        foreach (var file in Files())
        {
            var (profile, problems) = await ReadAsync(file, cancellationToken);
            if (profile is null)
            {
                invalid.Add(new InvalidProfile(file, problems));
            }
            else
            {
                profiles.Add(profile);
            }
        }

        return invalid.Count == 0 ? profiles : throw new InvalidProfileException(invalid);
    }

    private static async Task<(Profile? Profile, IReadOnlyList<string> Problems)> ReadAsync(string file, CancellationToken cancellationToken) =>
        ProfileReader.Read(await File.ReadAllTextAsync(file, cancellationToken), Path.GetFileNameWithoutExtension(file));

    // Compared with the files that exist, so that an ID can never lead out of the folder.
    private string FileOf(string id) =>
        Files().FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == id) ?? throw new InvalidInputException("No profile with that ID.");

    private IEnumerable<string> Files() => Directory.EnumerateFiles(folder.Profiles, "*.json").Order(StringComparer.Ordinal);
}
