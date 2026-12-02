# Entrega MJ-H02.4 — Refinamiento visual y accesibilidad

**Estado** `READY_FOR_OWNER_VISUAL_ACCESSIBILITY_MERGE`. El propietario confirmó los ocho escenarios manuales en la bandeja real de Explorer. La PR #10 sigue en borrador, con REV-26 y REV-27 diferidos a H02.5. [Draft PR #10](https://github.com/ijchavez/moujig/pull/10)

## Baseline

`main` local avanzó por fast-forward a `d1c52cff4b68ecb6f6ef8b0627f0d9dbad603239`, merge de la PR #9. El preflight confirmó el merge y consultó Actions y los checks para ese SHA. GitHub devolvió cero ejecuciones `push` y cero checks para ese commit. La última ejecución publicada de `main` que devolvió la consulta correspondía a `2d365ee`. El Release del baseline se compiló y aprobó las 157 pruebas localmente. [PR #9](https://github.com/ijchavez/moujig/pull/9) · [Última CI de main observada en el preflight](https://github.com/ijchavez/moujig/actions/runs/46923526573) · [Captura del baseline](baseline-main-stopped.jpg) · [Backlog posterior a 1.0](https://github.com/ijchavez/moujig/issues/8)

Durante el cierre de validación se verificó la CI posterior al merge de H02.3. La ejecución `46947248426` corresponde al evento `push` de `main` sobre `d1c52cff4b68ecb6f6ef8b0627f0d9dbad603239`. El build Release terminó con cero advertencias y errores. El TRX registró 157 pruebas ejecutadas y aprobadas. El párrafo anterior conserva lo observado durante el preflight. [CI posterior al merge](https://github.com/ijchavez/moujig/actions/runs/46947248426)

## Decisiones de implementación

- **REV-17 a REV-19.** El estado gana jerarquía y conserva el contador existente. Start y Stop se distinguen por texto, símbolo y color. Conservé el selector nativo `ModeSelector` por su navegación con teclado, sus opciones existentes y su identificador estable. Los valores bloqueados pasan a campos de solo lectura con el mismo valor. Start, Settings, About y Repository quedan visibles al desplazar la configuración.
- **REV-20.** Centralicé la paleta efectiva, el estilo interactivo y la prioridad de los temas de contraste. Conservé la aplicación de la preferencia al próximo lanzamiento. Cambiarla en vivo exigiría coordinar tanto el chrome y los controles nativos como los formularios existentes. El motor, los datos y las integraciones quedan en la instancia actual. [Documentación de SetColorMode](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.application.setcolormode?view=windowsdesktop-10.0)
- **Settings.** Las secciones usan encabezados y separadores con las acciones fijas. La advertencia de recuperación queda al comienzo. Se conserva el guardado explícito, la compensación de cambios y el manejo del borrador.
- **About y bandeja.** About obtiene la versión del ensamblado. Windows abre el repositorio solo en respuesta al enlace. La bandeja conserva los 11 ICO originales y elige variantes por apariencia del shell. La captura de confirmación de salida muestra que el MessageBox nativo se presentó claro sobre el formulario oscuro.
- **Capturas y diseño.** R1 sigue aprobado. R1.1 queda como candidato. Los wireframes indican jerarquía y distribución. Las capturas muestran la tipografía, los controles de Windows y el comportamiento del candidato en ejecución. [Tokens](../../design/DESIGN_TOKENS.md) · [Contrato UX](../../design/DESKTOP_UX_CONTRACT.md)

## Quality gates locales

| Gate | Resultado observado |
| --- | --- |
| SDK, Restore y Release | SDK 10.0.404. Restore y build Release correctos. Cero advertencias y errores de compilación. |
| Suite y TRX | 170 pruebas ejecutadas y aprobadas. Comparación por nombre de los TRX de baseline y candidato preservó las 157 previas. |
| Formato y diff | `dotnet format --verify-no-changes --no-restore` y `git diff --check` correctos. |
| Dependencias y APIs | Cero paquetes NuGet externos en los cuatro proyectos productivos. Sin cambios en las importaciones nativas, Core, Application o Infrastructure.Windows. |
| Assets | Los 11 ICO y el ZIP original conservan los bytes del baseline. SHA-256 del ZIP `6d27416c68899db0e40fcd99de21e6d9d5cf1ad06ea4a5e6c54dfabf45ac278f`. |
| Enlaces | Se comprobaron los destinos relativos de la documentación y las capturas nuevas. Las referencias de Microsoft y GitHub se consultaron durante el desarrollo. |

El build y las pruebas usaron `artifacts/mj-h02-4` para aislar salidas. REV-23 sigue abierto. REV-21, REV-24 y el lanzamiento efectivo al iniciar sesión continúan en H03.

## Validación visual en Windows

El Release de producción abrió en Stopped con `LOCALAPPDATA` aislado, inicio con Windows y atajo deshabilitados. La composición temporal de diagnóstico ejecutó el mismo ensamblado Desktop Release y un único motor con estrategias administradas. Su registro de startup era un doble y su atajo estaba desactivado. Estas capturas validan presentación y comandos de la UI.

- Dark y Light mostraron ambos modos, Settings y About. Se observaron los nombres de los controles en el árbol accesible. Alt+M y las flechas cambiaron el modo. Alt+S y Alt+A abrieron sus respectivos diálogos. Cancel y Close devolvieron la interacción a la ventana.
- Con el doble activo, el contador avanzó, Settings quedó deshabilitado y About abrió y cerró conservando Running. Tab dejó el foco visible en Stop y Espacio regresó a Stopped con el modo seleccionado. Alt+F4 abrió la confirmación nativa con No seleccionado. [Foco de Stop](diagnostic-light-stop-focus.jpg) · [Confirmación](diagnostic-exit-confirmation.jpg)
- Starting mostró Cancel startup y regresó a Stopped al activarlo. Un fallo controlado mostró Faulted, el error y su enlace. El diálogo técnico abrió con el tema oscuro y se cerró con Close. [Starting](diagnostic-dark-starting.jpg) · [Faulted](diagnostic-dark-fault.jpg)
- Las capturas de Settings con error se generaron con JSON deliberadamente inválido en una carpeta de diagnóstico. En esa primera pasada quedaron pendientes el lector de pantalla, el contraste real de Windows, la bandeja visual y el Designer.
- En los tamaños mínimos, MainForm mantuvo Start y el footer a la vista. Settings llegó a Privacy con Save y Cancel visibles. About llegó a la licencia y el enlace con Close visible. [MainForm mínimo](diagnostic-minimum-main.jpg) · [Settings mínimo](diagnostic-minimum-settings.jpg) · [About mínimo](diagnostic-minimum-about.jpg)

### Monitor y DPI

La sesión interactiva 2 ejecutó Windows 11, build 26300. El host expuso dos pantallas de 1920 × 1080 con área de trabajo de 1920 × 1032 y una de 2560 × 1600 con área de trabajo de 2560 × 1540. La sonda PerMonitorV2 movió MainForm a las tres y registró 96, 120 y 96 DPI. Los límites de la ventana cambiaron de 398 × 521 píxeles en 96 DPI a 498 × 651 en 120 DPI. Los formularios se observaron al 100 % y al 125 % efectivo. El controlador devuelve capturas en unidades lógicas, por lo que sus dimensiones no determinan la escala real. El entorno observado no tenía monitores a 150 % ni 200 %. [Tras el movimiento](diagnostic-after-monitor-move.jpg) · [MainForm 125 %](diagnostic-125-main.jpg) · [Settings 125 %](diagnostic-125-settings.jpg) · [About 125 %](diagnostic-125-about.jpg)

[Matriz de aceptación y capturas](../../testing/VISUAL_ACCESSIBILITY_MATRIX.md) · [Guía para desarrolladores Java](../../learning/H02_4_WINFORMS_VISUAL_ACCESSIBILITY_FOR_JAVA_DEVELOPERS.md)

## Cierre de validación

### DPI efectivo al 150 % y 200 %

Con autorización específica del propietario, se cambió temporalmente la escala de la pantalla principal de 2560 × 1600 desde 125 % a 150 % y luego a 200 %. La sonda PerMonitorV2 informó 144 DPI y 192 DPI en `DISPLAY1`, con ventanas de 593 × 770 y 786 × 1024 píxeles físicos, respectivamente. Las otras dos pantallas siguieron en 96 DPI. Al terminar se restauró y verificó 125 % en Configuración, con la resolución original.

En ambas escalas Start y Stop se ejecutaron con una estrategia administrada. About abrió y cerró durante Running, y Settings conservó las acciones visibles y accesibles después de Stop. Se verificó el diálogo de salida al 150 % y el de restauración de valores al 200 %, con ambas opciones visibles. Se cancelaron las confirmaciones de prueba. [Evidencia al 150 %](closure-150-running.jpg) · [Evidencia al 200 %](closure-200-running.jpg)

### Alto contraste real

Con autorización del propietario, se activó Acuático desde el valor original Ninguno. La sonda registró `SystemInformation.HighContrast=True`. El candidato con apariencia Dark usó los colores priorizados por Windows en MainForm, los valores bloqueados, Settings, About y la confirmación nativa. Se verificaron Start y Stop con el doble administrado. Se restauró Ninguno. [Running](closure-hc-running.jpg) · [Settings](closure-hc-settings.jpg) · [About](closure-hc-about.jpg) · [Confirmación](closure-hc-confirmation.jpg)

### Menú e iconos de la bandeja

Con autorización, se cambió únicamente el modo del shell de Oscuro a Claro con las apps en Oscuro. El mismo proceso de diagnóstico registró `SystemUsesLightTheme=1` y `AppsUseLightTheme=0` durante la prueba clara. La sonda observó el icono asignado al `NotifyIcon` de MouJig, de 20 × 20 píxeles, para Stopped y Keep Awake Running en ambas variantes. El modo original Oscuro quedó restaurado para Windows y las apps.

El controlador siguió sin exponer la barra de tareas o el área de iconos ocultos de Explorer. La sonda abrió el menú contextual real del `NotifyIcon` desde el formulario. Se ejecutaron Start y Stop con un doble administrado y se abrió About durante Running. Close devolvió la interacción a la sesión activa. Exit cerró el proceso detenido. La comprobación posterior en la bandeja de Explorer consta en la confirmación directa del propietario. [Menú Stopped](closure-tray-stopped-menu.jpg) · [Menú Running](closure-tray-running-menu.jpg) · [About desde el menú](closure-tray-about-running.jpg)

### Visual Studio WinForms Designer

El Designer reprodujo un error al interpretar la declaración local del panel de acciones en `InitializeComponent`. El panel ahora tiene un campo del formulario y Settings y About usan manejadores con nombre. Tras reabrir la vista, el Designer cargó MainForm. En una sesión de Visual Studio con `/noscale` se inspeccionaron el selector nativo `ModeSelector`, el panel de acciones, Start, Settings y About en el árbol de diseño. La vista previa tiene el aspecto de diseño del IDE. Las capturas de DPI documentan la presentación del Release. Se descartó la serialización automática de la vista y se conservó la edición de código ya guardada. [Error original](closure-designer-before.jpg) · [Vista de diseño recuperada](closure-designer-loaded.jpg) · [Documentación del Designer y DPI](https://learn.microsoft.com/en-us/visualstudio/designers/disable-dpi-awareness?view=visualstudio)

### Pruebas del cierre

Restore, compilación y suite Release completaron localmente. El build tuvo cero advertencias y errores. El TRX registró 171 pruebas ejecutadas y aprobadas. Se preservaron por nombre las 170 del head revisado. La regresión nueva verifica el campo del panel de acciones y su acoplamiento inferior. Las ejecuciones de Windows CI del commit publicado se registran en la [Draft PR #10](https://github.com/ijchavez/moujig/pull/10).

### Confirmación directa del propietario

El 2 de diciembre de 2026, el propietario confirmó **OWNER PASS (8/8)** en la bandeja real de Explorer. La evidencia de esta ronda es su confirmación directa. Las capturas anteriores corresponden a la sonda de diagnóstico.

| Escenario | Resultado |
| --- | --- |
| Localizar el icono de MouJig en la bandeja | OWNER PASS |
| Verificar el tooltip y el menú contextual en Stopped | OWNER PASS |
| Iniciar desde Start en la bandeja | OWNER PASS |
| Verificar el icono activo y la disponibilidad de Stop | OWNER PASS |
| Abrir About desde la bandeja durante Running | OWNER PASS |
| Cerrar About y ejecutar Stop desde la bandeja | OWNER PASS |
| Comprobar el retorno a Stopped | OWNER PASS |
| Cerrar MouJig con Exit desde la bandeja | OWNER PASS |

### Diferidos a H02.5

| Revisión | Alcance pendiente | Estado en H02.4 |
| --- | --- | --- |
| REV-26 | Validar con Narrador los anuncios de estado y error, los nombres de controles, los valores bloqueados, el foco modal y la ausencia de anuncios espontáneos del contador. | NOT_EXECUTED |
| REV-27 | Inspeccionar directamente la legibilidad del icono en Stopped y Running sobre el shell claro de Explorer. | NOT_EXECUTED |

Se conserva la evidencia previa de UI Automation, el alto contraste real y los cálculos de contraste. La sonda también conserva la selección observada de variantes clara y oscura y las capturas de los comandos del menú. El Narrador quedó apagado antes de capturar su salida de voz.

### Estado de Windows y procesos al cierre

La lectura en la sesión interactiva 2 confirmó la configuración original. La pantalla principal de 2560 × 1600 estaba en 120 DPI (125 %) y ambas secundarias de 1920 × 1080 en 96 DPI (100 %), con sus posiciones originales. El shell y las apps estaban en Oscuro y el contraste de Windows en Ninguno. Se verificó que quedaban cero procesos de MouJig, de la sonda, de Narrador y del Designer usado en la prueba. El cierre documental se hizo con comprobaciones de solo lectura.

### Reproducción en un entorno aislado

**Release aislado.** Ejecutar desde la raíz del repositorio. El directorio de prueba contiene preferencias de inicio y atajo deshabilitadas. Usar este Release para revisar ventanas en Stopped.

```powershell
$out = Join-Path $PWD 'artifacts\mj-h02-4\closure'
dotnet build MouJig.slnx -c Release --artifacts-path $out
if ($LASTEXITCODE) { throw 'Release build failed' }
$localData = Join-Path $out 'owner-localappdata'
$settings = Join-Path $localData 'MouJig\settings.json'
New-Item -ItemType Directory -Path (Split-Path $settings) -Force | Out-Null
Copy-Item 'docs\delivery\mj-h02-3\rev25-default-settings.json' $settings
$launch = [Diagnostics.ProcessStartInfo]::new((Join-Path $out 'bin\MouJig.Desktop\release\MouJig.exe'))
$launch.UseShellExecute = $false
$launch.EnvironmentVariables['LOCALAPPDATA'] = $localData
[Diagnostics.Process]::Start($launch)
```

La sonda local de estados administrados se inicia con `& .\artifacts\mj-h02-4\Launch-Smoke.ps1 -Appearance dark -Diagnostic tray-owner`. La variante `-Diagnostic fault` genera un fallo controlado. Para REV-26, `Narrador+Alt+X` abre el historial de voz y `Narrador+Esc` apaga el lector. [Comandos e historial de voz de Microsoft](https://support.microsoft.com/en-us/accessibility/windows/narrator/chapter-2-narrator-basics)
