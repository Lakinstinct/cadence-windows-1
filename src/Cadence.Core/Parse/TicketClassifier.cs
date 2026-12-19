namespace Cadence.Core.Parse;

/// <summary>
/// Ticket classifier: assigned vs self-initiated based on placeholder ticket.
/// Matches macOS Cadence: ACME-000000 = self-initiated, real pattern = assigned.
/// </summary>
public static class TicketClassifier
{
    public const string SelfInitiatedPlaceholder = "ACME-000000";

    public static bool IsSelfInitiated(string? ticket) =>
        ticket == SelfInitiatedPlaceholder;

    public static bool IsAssigned(string? ticket) =>
        !string.IsNullOrEmpty(ticket) && ticket != SelfInitiatedPlaceholder;
}
