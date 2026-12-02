# Entrega MJ-H02.3 — Settings y persistencia

**Estado** REV-25, pruebas locales y smoke interactivo aprobados. La Draft PR #9 registra la verificación de CI del head definitivo y el estado respecto del objetivo `READY_FOR_OWNER_SETTINGS_PERSISTENCE_REVIEW`.

## Baseline y alcance

Se verificó que la PR #7 quedó integrada mediante el merge commit `2d365ee4d5ca00e134df0baa457e30c0c883f6ca` y que su CI de `main` terminó exitosamente. `main` local avanzó por fast-forward y se creó `codex/mj-h02-3-settings-persistence`. Se excluyó el backlog posterior a 1.0. Se conserva la evidencia aprobada de H01.4, H02.1 y H02.2. REV-24 sigue diferido a H03 y REV-23 sigue abierto. [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/46923526573) · [Backlog #8](https://github.com/ijchavez/moujig/issues/8) · [Entrega H02.2](../mj-h02-2/DELIVERY_REPORT.md)

## Implementación

- `SettingsForm` es un diálogo único desde la ventana principal y la bandeja. `Save settings` aplica el borrador, `Cancel` lo descarta y `Restore defaults` permite revisar el restablecimiento antes de confirmar. La apertura depende de la admisión del motor. Los comandos Start y Stop comparten el motor original y sus reglas de cierre.
- Las preferencias generales y operativas se guardan en JSON local de versión 1. Los cambios operativos válidos se agrupan antes de escribir y el cierre normal procesa los pendientes. El temporal se escribe junto al destino y se confirma con reemplazo o movimiento. La revisión del archivo y el bloqueo exclusivo detectan escritores simultáneos o desactualizados.
- La recuperación de un archivo inválido requiere un guardado explícito y conserva los bytes originales. Los archivos de versión desconocida o inaccesibles quedan protegidos. La duración indefinida se conserva como `null` y el estado de lanzamiento es siempre `Stopped`.
- Minimizar permite elegir bandeja o barra de tareas. `Follow Windows`, `Light` y `Dark` se aplican en el próximo lanzamiento. El inicio opcional de Windows usa una entrada propia de `HKCU Run` y el atajo global usa un registro de User32. Ambos se entregan desactivados. El guardado compensa cambios de Windows cuando falla una etapa posterior y comunica cualquier divergencia observada.
- REV-25 limita los atajos a Ctrl + Alt, Ctrl + Shift, Alt + Shift o Ctrl + Alt + Shift, junto con una letra o un número. Los selectores ofrecen las mismas combinaciones que la validación. Se conserva Ctrl + Alt + J como candidato deshabilitado. Un archivo de un build preliminar con un solo modificador entra en la recuperación existente, que conserva sus bytes. El smoke también permitió corregir dos textos de ayuda que se recortaban en Settings.

[Persistencia](../../adr/ADR-011-local-preferences.md) · [Inicio con Windows](../../adr/ADR-012-windows-startup.md) · [Atajo global](../../adr/ADR-013-global-shortcut.md) · [Contrato UX y nombres de controles](../../design/DESKTOP_UX_CONTRACT.md#settings)

## Verificación automatizada local

| Gate | Resultado |
| --- | --- |
| SDK, restore y Release | SDK 10.0.404. Restauración y build correctos, con cero errores y advertencias. |
| Suite y TRX | 157 pruebas ejecutadas y aprobadas en Release. Se preservaron por nombre los 147 casos del head revisado `2e42631`, incluidos los 120 del baseline anterior. |
| Persistencia e integraciones | Directorios temporales y dobles cubren valores permitidos, duración indefinida, revisiones obsoletas, interrupciones, archivo corrupto, versión desconocida, acceso denegado, conflictos y compensaciones. |
| Dependencias y APIs | Cero paquetes NuGet externos en los cuatro proyectos productivos. Las nuevas importaciones se limitan a `RegisterHotKey` y `UnregisterHotKey`. El registro usa la API administrada. |
| Formato y enlaces | `dotnet format --verify-no-changes`, enlaces relativos y `git diff --check` correctos. |

[Estrategia de pruebas](../../testing/TEST_STRATEGY.md#mj-h023-settings-and-persistence-verification) · [Guía para desarrolladores Java](../../learning/H02_3_SETTINGS_AND_PERSISTENCE_FOR_JAVA_DEVELOPERS.md)

El primer CI de rama, sobre `7d13777`, confirmó las 147 pruebas y el build Release con cero errores y advertencias. La Draft PR reúne los resultados de CI del commit publicado más reciente. [CI inicial de rama](https://github.com/ijchavez/moujig/actions/runs/46927302544) · [Draft PR #9](https://github.com/ijchavez/moujig/pull/9)

El CI de cierre sobre `6d0631b` compiló con cero errores y advertencias. Una prueba de instancia única detectó que un rechazo de otra sesión podía desconectar el pipe durante la verificación de propietario de .NET. El cliente ahora devuelve una restauración rechazada en ese caso y la prueba verifica 16 rechazos consecutivos. Se conservaron las comprobaciones de usuario, sesión y acceso. [CI que reprodujo la carrera](https://github.com/ijchavez/moujig/actions/runs/46931071886)

## Smoke interactivo del 2 de diciembre de 2026

La instancia anterior (PID `41056`) se cerró normalmente después de preservar su captura. Se recompiló Release en `artifacts/mj-h02-3/rev25-release` y se reutilizó el directorio aislado `artifacts/mj-h02-3/smoke-localappdata`. La prueba conservó el inicio con Windows y el atajo global deshabilitados. Las lecturas antes y después confirmaron que seguían ausentes la entrada real de inicio y el archivo de preferencias real del propietario. Los motores permanecieron en `Stopped`. [Captura del Release anterior](previous-release-stopped.jpg)

| Escenario | Resultado observado |
| --- | --- |
| Apertura y Settings desde MainForm | `Stopped`, valores predeterminados y acceso al diálogo desde el botón Settings. [Captura](rev25-settings.jpg) |
| Save settings y preferencias operativas | Guardar desactivó la minimización a bandeja. Un cambio desde MainForm guardó el intervalo operativo de 10 segundos. [JSON guardado](rev25-saved-settings.json) |
| Cancel | Se marcó de nuevo minimizar a bandeja en el borrador y se canceló. El JSON conservó el mismo SHA-256. |
| Minimizar a la barra de tareas | Con la opción desactivada, la ventana continuó registrada y el controlador informó que estaba minimizada. Se restauró en `Stopped`. |
| Relanzamiento y Settings desde System Tray | Tras cerrar el proceso anterior, el nuevo PID `36608` abrió en `Stopped` con el intervalo de 10 segundos. El propietario abrió Settings desde el menú de bandeja. El diálogo confirmó que la preferencia de minimización seguía desactivada. [Ventana relanzada](rev25-relaunched-stopped.jpg) · [Diálogo abierto desde la bandeja](rev25-settings-from-tray.jpg) |
| Restore defaults | La vista previa mantuvo el JSON guardado intacto. Save settings restituyó la minimización a bandeja y los 30 segundos. El JSON coincidió byte por byte con los valores predeterminados del inicio del smoke. [Vista previa](rev25-restore-defaults.jpg) · [JSON restablecido](rev25-default-settings.json) |
| Minimizar a bandeja y cierre | Con la opción activada, el proceso original quedó vivo sin una ventana principal visible. Una segunda ejecución restauró la misma ventana y salió con código 0. La X de la ventana principal cerró el PID `36608` con código 0. Inventario final de procesos MouJig igual a cero. |

Tras corregir el manejo del pipe rechazado se recompiló el mismo Release y se confirmó la apertura en `Stopped` con los valores restablecidos. El PID `41004` cerró normalmente y quedaron cero procesos de MouJig.

### Abrir el mismo Release aislado

Cerrar cualquier instancia de MouJig que ya esté abierta para que Windows cree un proceso nuevo con el entorno de prueba.

```powershell
$root = 'C:\Users\gccha\OneDrive\Documentos\ChatGPT\moujig'
$smoke = Join-Path $root 'artifacts\mj-h02-3\smoke-localappdata'
$exe = Join-Path $root 'artifacts\mj-h02-3\rev25-release\bin\MouJig.Desktop\release\MouJig.exe'
$launch = [System.Diagnostics.ProcessStartInfo]::new($exe)
$launch.UseShellExecute = $false
$launch.EnvironmentVariables['LOCALAPPDATA'] = $smoke
[System.Diagnostics.Process]::Start($launch) | Select-Object Id,SessionId,Path
```

## Procedimiento para autorizar la comprobación nativa

Las dos comprobaciones requieren autorización específica del propietario y se ejecutan por separado del smoke.

1. **Inicio con Windows.** Autorizar una cuenta de prueba, un cambio temporal de la entrada de inicio de MouJig y un cierre e inicio de sesión de esa cuenta. Registrar el JSON y la entrada de inicio antes de la prueba. Habilitar desde Settings, verificar la ruta absoluta entrecomillada y confirmar la apertura en `Stopped` tras iniciar sesión. Deshabilitar desde Settings, comprobar que la entrada propia desapareció y restituir las preferencias de prueba.
2. **Atajo global.** Autorizar el registro temporal de Ctrl + Alt + J en la consola física. Verificar guardado, conflicto si la combinación está ocupada y liberación al deshabilitar o salir. Para pulsar el atajo y comprobar su comando Start/Stop, autorizar también el motor, la duración máxima de la sesión y el método de detención. Restaurar la preferencia deshabilitada al terminar.

Las pruebas locales cubren estas rutas mediante dobles. La evidencia nativa anterior y REV-24 se conservan en sus entregas respectivas.
