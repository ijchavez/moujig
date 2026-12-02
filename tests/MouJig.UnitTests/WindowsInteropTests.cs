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

        DllImportAttribute[] imports = GetNativeImports(typeof(NativePowerRequests));
        Assert.All(imports, import => Assert.Equal("kernel32.dll", import.Value));
        Assert.Equal(
            ["CloseHandle", "PowerClearRequest", "PowerCreateRequest", "PowerSetRequest"],
            imports.Select(import => import.EntryPoint).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void MouseJigglerImportsOnlyApprovedDesktopActivityAndMotionFunctions()
    {
        Assert.Equal(
            [
                "kernel32.dll!GetCurrentThreadId", "kernel32.dll!GetTickCount",
                "kernel32.dll!ProcessIdToSessionId", "kernel32.dll!WTSGetActiveConsoleSessionId",
                "user32.dll!GetClipCursor", "user32.dll!GetCursorPos", "user32.dll!GetGUIThreadInfo",
                "user32.dll!GetLastInputInfo", "user32.dll!GetThreadDesktop", "user32.dll!GetUserObjectInformationW",
                "user32.dll!MonitorFromPoint", "user32.dll!SendInput"
            ],
            GetNativeImports(typeof(NativeMouseInput))
                .Select(import => $"{import.Value}!{import.EntryPoint}").Order(StringComparer.Ordinal));

        Assembly windows = typeof(MouseJigglerStrategy).Assembly;
        Assert.Empty(windows.GetTypes()
            .Where(type => type != typeof(NativeMouseInput) && type != typeof(NativePowerRequests) &&
                type != typeof(NamedPipeSession) && type != typeof(NativeHotkeys))
            .SelectMany(GetNativeImports));
    }

    [Fact]
    public void RestoreChannelImportsOnlyTheNamedPipeClientSessionQuery()
    {
        DllImportAttribute import = Assert.Single(GetNativeImports(typeof(NamedPipeSession)));
        Assert.Equal("kernel32.dll", import.Value);
        Assert.Equal("GetNamedPipeClientSessionId", import.EntryPoint);
    }

    [Fact]
    public void ShortcutImportsOnlyUser32RegistrationAndRelease()
    {
        DllImportAttribute[] imports = GetNativeImports(typeof(NativeHotkeys)).ToArray();
        Assert.All(imports, import => Assert.Equal("user32.dll", import.Value));
        LibraryImportAttribute[] bindings = typeof(NativeHotkeys)
            .GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
            .Select(method => method.GetCustomAttribute<LibraryImportAttribute>())
            .OfType<LibraryImportAttribute>().ToArray();
        Assert.Equal(2, bindings.Length);
        Assert.All(bindings, import => Assert.True(import.SetLastError));
        Assert.Equal(["RegisterHotKey", "UnregisterHotKey"], imports.Select(import => import.EntryPoint).Order(StringComparer.Ordinal));
        Assert.Equal(0x4000u, NativeHotkeys.NoRepeat);
    }

    [Fact]
    public void HorizontalMoveUsesTheNativeInputUnionAndOnlyTheMoveFlag()
    {
        Assert.Equal(8, Marshal.SizeOf<CursorPoint>());
        Assert.Equal(16, Marshal.SizeOf<ScreenRectangle>());
        Assert.Equal(IntPtr.Size == 8 ? 40 : 28, Marshal.SizeOf<NativeMouseInput.Input>());
        Assert.Equal(IntPtr.Size, Marshal.OffsetOf<NativeMouseInput.Input>(nameof(NativeMouseInput.Input.Data)).ToInt32());
        Assert.Equal(0, Marshal.OffsetOf<NativeMouseInput.InputData>(nameof(NativeMouseInput.InputData.Mouse)).ToInt32());
        Assert.Equal(IntPtr.Size == 8 ? 32 : 24, Marshal.SizeOf<NativeMouseInput.MouseInput>());
        Assert.Equal(IntPtr.Size == 8 ? 24 : 20,
            Marshal.OffsetOf<NativeMouseInput.MouseInput>(nameof(NativeMouseInput.MouseInput.ExtraInfo)).ToInt32());

        NativeMouseInput.Input input = NativeMouseInput.CreateHorizontalMove(-2);
        Assert.Equal(0u, input.Type);
        Assert.Equal(-2, input.Data.Mouse.X);
        Assert.Equal(0, input.Data.Mouse.Y);
        Assert.Equal(0u, input.Data.Mouse.MouseData);
        Assert.Equal(1u, input.Data.Mouse.Flags);
        Assert.Equal(0u, input.Data.Mouse.Time);
        Assert.Equal((nuint)0, input.Data.Mouse.ExtraInfo);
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

    private static IEnumerable<DllImportAttribute> GetNativeImports(Assembly assembly) => assembly.GetTypes()
        .SelectMany(GetNativeImports);

    private static DllImportAttribute[] GetNativeImports(Type type) => type
        .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Select(method => method.GetCustomAttribute<DllImportAttribute>())
        .OfType<DllImportAttribute>()
        .ToArray();
}
