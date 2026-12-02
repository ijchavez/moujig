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

Use Segoe UI, line iconography and spacing on a 4- and 8-unit grid. Use the background for the canvas and the surface for the session panel and controls. Pair status colors with text and an icon. Windows contrast themes use system foregrounds, backgrounds and native focus.

## R1.1 candidate refinements

| Token | Dark | Light | Use |
| --- | --- | --- | --- |
| Border | `#76869B` | `#788596` | Secondary action outline and section divider |
| Secondary hover and pressed | `#364253` | `#E2E8F0` | Secondary action under the pointer |
| Start hover and pressed | `#99F6E4` | `#115E59` | Accent action under the pointer |
| Stop hover and pressed | `#FECACA` | `#991B1B` | Stop or Cancel startup under the pointer |
| Read-only surface | `#2D3644` | `#EAEFF4` | Locked options with primary text |
| Filled-action foreground | `#141820` | `#FFFFFF` | Action text, glyph and inset focus |

Start and Save use Accent. Stop and Cancel startup use Faulted. Secondary focus uses Primary text against Surface or Secondary hover. WinForms owns the selection and focus rendering inside native selectors.

| Calculated pair | Dark | Light |
| --- | ---: | ---: |
| Primary text on canvas | 16.23:1 | 15.02:1 |
| Primary text on read-only surface | 11.13:1 | 14.06:1 |
| Secondary action focus on surface / hover | 13.34:1 / 9.30:1 | 16.27:1 / 13.20:1 |
| Start glyph, text and focus on normal / hover | 12.02:1 / 14.10:1 | 5.47:1 / 7.58:1 |
| Stop glyph, text and focus on normal / hover | 9.37:1 / 12.29:1 | 6.47:1 / 8.31:1 |
| Border on canvas / surface | 4.79:1 / 3.94:1 | 3.47:1 / 3.75:1 |
| Stopped / Running on surface | 9.85:1 / 10.41:1 | 7.58:1 / 7.13:1 |
| Transition / Faulted on surface | 10.14:1 / 7.70:1 | 7.09:1 / 6.47:1 |

The ratios cover application-owned solid colors. Rendering and keyboard behavior are recorded in the [visual and accessibility matrix](../testing/VISUAL_ACCESSIBILITY_MATRIX.md).

The preference maps to `Application.SetColorMode` before the first form. Content uses the effective WinForms color mode and gives Windows contrast themes priority. Follow Windows samples the app appearance at launch. Changing the preference or the Windows app appearance takes effect on the next launch. Native dark styling requires Windows 11 or later. The tray icon independently follows the Windows shell appearance. [What's new in WinForms for .NET 10](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/whats-new/net100) · [API reference](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.application.setcolormode?view=windowsdesktop-10.0)
