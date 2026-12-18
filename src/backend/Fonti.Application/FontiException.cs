namespace Fonti.Application;

/// <summary>A problem the owner can act on. Its message is shown as it is, without a stack trace.</summary>
public class FontiException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>The owner gave a value that Fonti does not accept.</summary>
public class InvalidInputException(string message) : FontiException(message);

/// <summary>Fonti is not set up to do this, such as when a key or the contact is missing. Every later step would fail the same way.</summary>
public class SetupException(string message) : FontiException(message);

/// <summary>A command named something that is not in the catalog, such as a collection.</summary>
public class NotFoundException(string message) : FontiException(message);
