namespace MouJig.Infrastructure.Windows;

/// <summary>Requests prevention of idle system sleep, with optional display retention.</summary>
public sealed record KeepAwakeOptions(bool KeepDisplayOn = false);
