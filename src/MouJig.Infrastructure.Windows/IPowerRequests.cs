namespace MouJig.Infrastructure.Windows;

internal interface IPowerRequests
{
    SafePowerRequestHandle Create();
    void Set(SafePowerRequestHandle request, PowerRequestType type);
    void Clear(SafePowerRequestHandle request, PowerRequestType type);
}

internal enum PowerRequestType
{
    DisplayRequired = 0,
    SystemRequired = 1
}
