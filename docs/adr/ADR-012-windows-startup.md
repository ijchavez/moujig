# ADR-012 — Per-user Windows startup

**Status** — Accepted for MJ-H02.3.

Use the `MouJig` value in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, with the quoted absolute executable path followed by `--moujig-windows-startup`. The marker identifies an entry produced by MouJig. The command takes the ordinary application startup path and opens Stopped. Reject a command over the Run key's 260-character limit. Use the managed `Microsoft.Win32.Registry` API in Infrastructure.Windows with the current user's privileges. [Windows Run keys](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys)

Startup is off by default. The app reads the entry to report a missing, moved, disabled-in-preferences, or unrecognized entry. An explicit saved change to the startup checkbox or **Apply Windows startup preference** requests an update. An entry at the same value name with a different format or registry type is left intact. Portable distributions can be moved, so the registered path may be stale. The owner can open the executable at the new path and choose to update the entry. Windows determines when the entry is honored at logon and may suppress it through user or system policy.

The app checks the prior registry value before changing it and when applying compensation. An external registry editor can update the value outside the preferences file lock. There is no transaction across the registry and the settings file. A failed compensation is reported, and the next launch compares the saved desire with the registered entry. [Preferences transaction](ADR-011-local-preferences.md)
