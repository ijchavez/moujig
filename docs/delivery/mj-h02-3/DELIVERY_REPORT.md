# Entrega MJ-H02.3 — Settings y persistencia

**Estado** Implementación y verificación automatizada completas. Smoke interactivo pendiente de cierre. El estado objetivo es `READY_FOR_OWNER_SETTINGS_PERSISTENCE_REVIEW`.

## Baseline y alcance

Se verificó que la PR #7 quedó integrada mediante el merge commit `2d365ee4d5ca00e134df0baa457e30c0c883f6ca` y que su CI de `main` terminó exitosamente. `main` local avanzó por fast-forward y se creó `codex/mj-h02-3-settings-persistence`. Se excluyó el backlog posterior a 1.0. Se conserva la evidencia aprobada de H01.4, H02.1 y H02.2. REV-24 sigue diferido a H03 y REV-23 sigue abierto. [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/46923526573) · [Backlog #8](https://github.com/ijchavez/moujig/issues/8) · [Entrega H02.2](../mj-h02-2/DELIVERY_REPORT.md)

## Implementación

- `SettingsForm` es un diálogo único desde la ventana principal y la bandeja. `Save settings` aplica el borrador, `Cancel` lo descarta y `Restore defaults` permite revisar el restablecimiento antes de confirmar. La apertura depende de la admisión del motor. Los comandos Start y Stop comparten el motor original y sus reglas de cierre.
- Las preferencias generales y operativas se guardan en JSON local de versión 1. Los cambios operativos válidos se agrupan antes de escribir y el cierre normal procesa los pendientes. El temporal se escribe junto al destino y se confirma con reemplazo o movimiento. La revisión del archivo y el bloqueo exclusivo detectan escritores simultáneos o desactualizados.
- La recuperación de un archivo inválido requiere un guardado explícito y conserva los bytes originales. Los archivos de versión desconocida o inaccesibles quedan protegidos. La duración indefinida se conserva como `null` y el estado de lanzamiento es siempre `Stopped`.
- Minimizar permite elegir bandeja o barra de tareas. `Follow Windows`, `Light` y `Dark` se aplican en el próximo lanzamiento. El inicio opcional de Windows usa una entrada propia de `HKCU Run` y el atajo global usa un registro de User32. Ambos se entregan desactivados. El guardado compensa cambios de Windows cuando falla una etapa posterior y comunica cualquier divergencia observada.

[Persistencia](../../adr/ADR-011-local-preferences.md) · [Inicio con Windows](../../adr/ADR-012-windows-startup.md) · [Atajo global](../../adr/ADR-013-global-shortcut.md) · [Contrato UX y nombres de controles](../../design/DESKTOP_UX_CONTRACT.md#settings)

## Verificación automatizada local

| Gate | Resultado |
| --- | --- |
| SDK, restore y Release | SDK 10.0.404. Restauración y build correctos, con cero errores y advertencias. |
| Suite y TRX | 147 pruebas ejecutadas y aprobadas. Se preservaron por nombre las 120 del baseline. |
| Persistencia e integraciones | Directorios temporales y dobles cubren valores permitidos, duración indefinida, revisiones obsoletas, interrupciones, archivo corrupto, versión desconocida, acceso denegado, conflictos y compensaciones. |
| Dependencias y APIs | Cero paquetes NuGet externos en los cuatro proyectos productivos. Las nuevas importaciones se limitan a `RegisterHotKey` y `UnregisterHotKey`. El registro usa la API administrada. |
| Formato y enlaces | `dotnet format --verify-no-changes` y `git diff --check` correctos. Se verificaron 70 enlaces relativos y sus anclas en 11 documentos. |

[Estrategia de pruebas](../../testing/TEST_STRATEGY.md#mj-h023-settings-and-persistence-verification) · [Guía para desarrolladores Java](../../learning/H02_3_SETTINGS_AND_PERSISTENCE_FOR_JAVA_DEVELOPERS.md)

El primer CI de rama, sobre `7d13777`, confirmó las 147 pruebas y el build Release con cero errores y advertencias. La Draft PR reúne los resultados de CI del commit publicado más reciente. [CI inicial de rama](https://github.com/ijchavez/moujig/actions/runs/46927302544) · [Draft PR #9](https://github.com/ijchavez/moujig/pull/9)

## Smoke visual y validaciones pendientes

Se abrió el ejecutable Release en una sesión interactiva de Windows con `LOCALAPPDATA` aislado para el proceso. Se observó la ventana principal en `Stopped`, con Mouse Jiggler, 30 segundos, 2 px, 30 minutos y el botón `Settings`. El controlador de escritorio se detuvo antes de abrir el diálogo y siguió reportando el bloqueo al intentar reanudar. Quedaron pendientes la revisión visual de Settings, Save, Cancel, Restore defaults, relanzamiento con preferencias guardadas, las capturas del recorrido y el cierre de esa instancia. La comprobación posterior encontró el PID de prueba `41056` aún abierto y el directorio de preferencias aislado sin archivos de preferencias.

Los efectos de inicio con Windows y registro de un atajo real quedan pendientes de autorización específica. Las pruebas de desarrollo ejercitan esas rutas mediante dobles. Las corridas nativas de los hitos anteriores conservan sus resultados y evidencias.
