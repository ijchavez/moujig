namespace MouJig.Core;

public sealed record SessionSnapshot(
    SessionState State,
    SessionOptions? Options,
    TimeSpan Elapsed,
    Exception? Failure);
