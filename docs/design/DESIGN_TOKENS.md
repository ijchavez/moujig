# Desktop design tokens

| Token | Dark | Light |
| --- | --- | --- |
| Background | `#141820` | `#F4F6F8` |
| Surface | `#232933` | `#FFFFFF` |
| Accent | `#5EEAD4` | `#0F766E` |
| Primary text | `#F1F5F9` | `#172033` |
| Stopped | `#CBD5E1` | `#475569` |
| Running | `#86EFAC` | `#166534` |
| Starting / Stopping | `#FCD34D` | `#92400E` |
| Faulted | `#FCA5A5` | `#B91C1C` |

Use Segoe UI, line iconography, native keyboard focus indicators, and spacing on a 4- and 8-unit grid. Use the background for the canvas and the surface for the session panel and controls. Pair status colors with text and an icon. Use an appropriate foreground on the accent-filled primary button. Use Windows system colors for contrast themes.

H02.1 selects `Application.SetColorMode(SystemColorMode.System)` before creating the form and uses `Application.IsDarkModeEnabled` to select the content palette. Microsoft stabilized dark mode in .NET 10. The `WFO5001` requirement applied to .NET 9. WinForms system mode applies the initial appearance at launch. Native dark styling requires Windows 11 or later, and contrast themes take precedence. Native controls can render differently across Windows versions. [What's new in WinForms for .NET 10](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/whats-new/net100) · [API reference](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.application.setcolormode?view=windowsdesktop-10.0)
