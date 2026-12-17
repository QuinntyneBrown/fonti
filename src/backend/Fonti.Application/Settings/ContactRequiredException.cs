namespace Fonti.Application.Settings;

/// <summary>A request was about to be made before the owner set a contact (L2-024).</summary>
public sealed class ContactRequiredException()
    : FontiException("Fonti makes no request until you set a contact. Run: fonti config set contact <email-or-url>");
