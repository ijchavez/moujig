using MouJig.Core;

namespace MouJig.Application;

public interface ISessionStrategy
{
    // Complete once resources are ready for RunAsync.
    Task StartAsync(SessionOptions options, CancellationToken cancellationToken);

    // Own all work until completion or cooperative cancellation using the supplied token.
    Task RunAsync(CancellationToken cancellationToken);

    // Release resources, including any acquired before a failed or canceled startup.
    Task StopAsync();
}
