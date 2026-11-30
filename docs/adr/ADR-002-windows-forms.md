# ADR-002 — Windows Forms

**Status** — Approved.

## Context and alternatives

The Windows-only utility needs a small window and, later, notification-area integration. WPF offers richer styling with a different layout and rendering model. Cross-platform frameworks add tooling for platforms outside the initial target. WinForms is part of the .NET Windows Desktop stack and includes a form designer and tray component.

## Decision and trade-offs

Use WinForms exclusively in Desktop and use the standard STA entry point and generated application bootstrap. The H00 form displays the stage and version and closes normally. Future UI work must account for keyboard accessibility, DPI, and UI-thread responsiveness. WinForms reduces startup complexity and leaves custom theming and layout work to the desktop milestone.

See the [WinForms SDK configuration](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props-desktop) and [WinForms bootstrap and designer support](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/whats-new/net60).
