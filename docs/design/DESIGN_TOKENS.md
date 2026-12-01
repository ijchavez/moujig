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

H02.1 reads Windows app appearance at launch and applies the palette to the application content. Title bar and control behavior stay native. Microsoft's .NET 10 reference marks `Application.SetColorMode` experimental (`WFO5001`). The documented system mode requires setting it before UI creation, does not refresh on subsequent setting changes, and supports dark mode on Windows 11 and later outside high contrast. H02.1 uses managed palette application and Windows system colors. [Microsoft .NET 10 reference](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.application.setcolormode?view=windowsdesktop-10.0)
