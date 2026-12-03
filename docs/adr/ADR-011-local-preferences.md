# ADR-011 — Local preferences

**Status** — Accepted for MJ-H02.3.

Store preferences in `%LOCALAPPDATA%\MouJig\settings.json`. Use a UTF-8 JSON object with `schemaVersion: 1` and a `preferences` object. The latter contains `session`, `appearance`, `minimizeToTray`, `launchWithWindows`, `enableHotkey`, and `hotkey`. Session choices are mode, interval, displacement, maximum duration, and display retention. Displacement is a JSON integer. Durations use the .NET `TimeSpan` representation, with JSON `null` for “Until manually stopped.” The shortcut is a modifier combination and one letter or digit. Each launch constructs its own engine in Stopped. The schema holds only the inputs for future sessions. [Privacy](ADR-005-offline-first-and-privacy.md) · [Session composition](ADR-009-desktop-session-composition.md)

| File state | Behavior |
| --- | --- |
| Missing | Load defaults. Create the file on the first save. |
| Valid | Load all preferences and validate them against the choices the UI supports. |
| Malformed or invalid | Use defaults for the entire document. Preserve the original until the user previews and explicitly saves Restore defaults. The replacement retains a separate `settings.recovery-*.json` copy. |
| Unsupported schema | Use defaults for the launch and protect the original from writes. Open with a compatible MouJig version to recover the saved values. |
| Unreadable | Use defaults for the launch. Report the access problem and keep the file untouched. |

The store validates on read and write. Each write takes an exclusive handle to a sibling lock file, compares the current document's revision with the loaded revision, and stages JSON in a unique sibling file. It flushes the staging file before using a same-directory move for a new document or `File.Replace` for an existing one. An interrupted staging operation leaves the previous document authoritative. A temporary file left by process termination is ignored. [Flush](https://learn.microsoft.com/en-us/dotnet/api/system.io.filestream.flush?view=net-10.0) · [File.Replace](https://learn.microsoft.com/en-us/dotnet/api/system.io.file.replace?view=net-10.0)

The lock coordinates separate MouJig instances in Windows sessions sharing the same LocalAppData. A stale writer must reopen the app before saving. An editor outside MouJig may ignore the lock. MouJig rechecks the revision immediately before commit and reports observed changes. The lock remains held while an explicit Settings save applies Windows integrations, commits the document, or attempts compensation.

Operational field changes apply in memory immediately when the engine admits configuration. A debounce timer coalesces disk writes, and Exit awaits pending writes. A failed write leaves the preferences usable for that launch and reports the failure. Save stages the requested preferences first, applies the hotkey and any explicitly requested startup change, then commits the JSON. If an operation fails, it attempts to restore changed integrations and reports failures separately. Registry updates, hotkey registration, and a file replacement are distinct Windows operations. An abrupt process termination between them can leave a startup mismatch, which the next launch reports for explicit correction. Windows releases the process's hotkey when the receiving window terminates. [Startup](ADR-012-windows-startup.md) · [Shortcut](ADR-013-global-shortcut.md)
