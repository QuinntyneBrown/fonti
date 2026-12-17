using Fonti.Application;

namespace Fonti.Infrastructure.Catalog;

/// <summary>The catalog could not be opened or migrated.</summary>
public sealed class CatalogException(string message, Exception? cause = null) : FontiException(message, cause);
