# Entrega MJ-H02.4 — Refinamiento visual y accesibilidad

**Estado** Candidata R1.1 para revisión del propietario. El objetivo de la rama es `READY_FOR_OWNER_VISUAL_ACCESSIBILITY_REVIEW`. La Draft PR registra el estado de CI y los controles pendientes.

## Baseline

`main` local avanzó por fast-forward a `d1c52cff4b68ecb6f6ef8b0627f0d9dbad603239`, merge de la PR #9. El preflight confirmó el merge y consultó Actions y los checks para ese SHA. GitHub devolvió cero ejecuciones `push` y cero checks para ese commit. La última ejecución publicada de `main` que devolvió la consulta correspondía a `2d365ee`. El Release del baseline se compiló y aprobó las 157 pruebas localmente. [PR #9](https://github.com/ijchavez/moujig/pull/9) · [Última CI de main observada en el preflight](https://github.com/ijchavez/moujig/actions/runs/46923526573) · [Captura del baseline](baseline-main-stopped.jpg) · [Backlog posterior a 1.0](https://github.com/ijchavez/moujig/issues/8)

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
- Las capturas de Settings con error se generaron con JSON deliberadamente inválido en una carpeta de diagnóstico. El lector de pantalla, el contraste real de Windows, la bandeja visual y el Designer quedan pendientes.
- En los tamaños mínimos, MainForm mantuvo Start y el footer a la vista. Settings llegó a Privacy con Save y Cancel visibles. About llegó a la licencia y el enlace con Close visible. [MainForm mínimo](diagnostic-minimum-main.jpg) · [Settings mínimo](diagnostic-minimum-settings.jpg) · [About mínimo](diagnostic-minimum-about.jpg)

### Monitor y DPI

La sesión interactiva 2 ejecutó Windows 11, build 26300. El host expuso dos pantallas de 1920 × 1080 con área de trabajo de 1920 × 1032 y una de 2560 × 1600 con área de trabajo de 2560 × 1540. La sonda PerMonitorV2 movió MainForm a las tres y registró 96, 120 y 96 DPI. Los límites de la ventana cambiaron de 398 × 521 píxeles en 96 DPI a 498 × 651 en 120 DPI. Los formularios se observaron al 100 % y al 125 % efectivo. El controlador devuelve capturas en unidades lógicas, por lo que sus dimensiones no determinan la escala real. El entorno observado no tenía monitores a 150 % ni 200 %. [Tras el movimiento](diagnostic-after-monitor-move.jpg) · [MainForm 125 %](diagnostic-125-main.jpg) · [Settings 125 %](diagnostic-125-settings.jpg) · [About 125 %](diagnostic-125-about.jpg)

[Matriz de aceptación y capturas](../../testing/VISUAL_ACCESSIBILITY_MATRIX.md) · [Guía para desarrolladores Java](../../learning/H02_4_WINFORMS_VISUAL_ACCESSIBILITY_FOR_JAVA_DEVELOPERS.md)
