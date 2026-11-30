using System.Reflection;
using System.Runtime.InteropServices;
using MouJig.Application;
using MouJig.Core;
using MouJig.Infrastructure.Windows;
using Xunit;

namespace MouJig.UnitTests;

public sealed class WindowsInteropTests
{
    [Fact]
    public void KeepAwakeImportsOnlyPowerRequestAndHandleFunctions()
    {
        Assert.Empty(GetNativeImports(typeof(SessionOptions).Assembly));
        Assert.Empty(GetNativeImports(typeof(SessionEngine).Assembly));

        DllImportAttribute[] imports = GetNativeImports(typeof(KeepAwakeStrategy).Assembly);
        Assert.All(imports, import => Assert.Equal("kernel32.dll", import.Value));
        Assert.Equal(
            ["CloseHandle", "PowerClearRequest", "PowerCreateRequest", "PowerSetRequest"],
            imports.Select(import => import.EntryPoint).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ReasonContextMatchesTheNativeUnionLayout()
    {
        Assert.Equal(IntPtr.Size == 8 ? 32 : 24, Marshal.SizeOf<NativePowerRequests.ReasonContext>());
        Assert.Equal(8, Marshal.OffsetOf<NativePowerRequests.ReasonContext>(nameof(NativePowerRequests.ReasonContext.Reason)).ToInt32());
        Assert.Equal(0, Marshal.OffsetOf<NativePowerRequests.ReasonData>(nameof(NativePowerRequests.ReasonData.SimpleReasonString)).ToInt32());
        Assert.Equal(IntPtr.Size == 8 ? 16 : 12,
            Marshal.OffsetOf<NativePowerRequests.DetailedReason>(nameof(NativePowerRequests.DetailedReason.ReasonStrings)).ToInt32());
    }

    private static DllImportAttribute[] GetNativeImports(Assembly assembly) => assembly.GetTypes()
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .Select(method => method.GetCustomAttribute<DllImportAttribute>())
        .OfType<DllImportAttribute>()
        .ToArray();
}
