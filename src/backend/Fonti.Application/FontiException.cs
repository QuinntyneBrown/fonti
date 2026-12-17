namespace Fonti.Application;

/// <summary>A problem the owner can act on. Its message is shown as it is, without a stack trace.</summary>
public class FontiException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>The owner gave a value that Fonti does not accept.</summary>
public sealed class InvalidInputException(string message) : FontiException(message);
