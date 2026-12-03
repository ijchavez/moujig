# Entrega MJ-H02.5 — Integración de escritorio y revisión de R1.1

DI-01 a DI-04 aprobados, REV-26 con PASS en el resumen de voz de Narrador y REV-27 con OWNER PASS. El objetivo `READY_FOR_OWNER_DESKTOP_INTEGRATION_MERGE` se verifica en la Draft PR una vez aprobadas las dos corridas de CI del head. La aceptación final del freeze corresponde al propietario. [Draft PR #11](https://github.com/ijchavez/moujig/pull/11) · [Matriz de integración](../../testing/DESKTOP_INTEGRATION_MATRIX.md) · [Freeze R1.1](../../design/DESKTOP_UI_FREEZE_R1_1.md)

## Baseline y alcance

GitHub Actions confirmó `success` para `46974558969`, evento `push`, filtrado por `ff91a9f5b9bd0f376dce6c049be47ab40a6069f7`. La referencia remota `main` coincidió con el SHA y el mensaje del commit confirmó el merge de la PR #10. Se verificó la relación de ancestro antes de avanzar `main` local por fast-forward y crear `codex/mj-h02-5-desktop-integration-review`. El issue #8 confirma el alcance de 1.0 y el backlog posterior. [CI de main](https://github.com/ijchavez/moujig/actions/runs/46974558969) · [PR #10](https://github.com/ijchavez/moujig/pull/10) · [Issue #8](https://github.com/ijchavez/moujig/issues/8)

La aprobación de R1.1 se refleja en el diseño y en el roadmap. Se conserva la evidencia de H02.4 sobre DPI efectivo de 100%, 125%, 150% y 200%, alto contraste, recuperación del Designer y OWNER PASS 8/8 en la bandeja oscura de Explorer. El código productivo y las pruebas automatizadas coinciden con el baseline. La sonda local quedó en `artifacts/mj-h02-5/probe`, fuera del ejecutable y de la publicación. [Evidencia visual](../../testing/VISUAL_ACCESSIBILITY_MATRIX.md)

## Resultados de integración

| Escenario | Resultado observado |
| --- | --- |
| DI-01 | La ventana inició y la bandeja detuvo la primera sesión. La bandeja inició la segunda y el despacho de un mensaje de atajo con registro simulado la detuvo. La tercera se detuvo desde la bandeja. Se verificaron los 10 segundos capturados, el valor de solo lectura, el editor recuperado, el reloj virtual y el rechazo de comandos obsoletos. Hubo tres inicios y tres limpiezas administradas. Las pruebas existentes verifican la admisión concurrente. |
| DI-02 | Settings deshabilitó Start en bandeja y ventana, y el atajo simulado no inició sesión. Las solicitudes repetidas y Restore conservaron un solo diálogo activo. Cancel conservó las preferencias. Con About abierto se detuvo una sesión por atajo simulado y otra por bandeja. Un guardado demorado mediante un doble conservó Settings abierto ante Close y tray Exit hasta completar. Tray Exit cerró la sonda ya en Stopped. |
| DI-03 | Release abrió en Stopped con una copia de `LOCALAPPDATA` de H02.3. Se guardó minimizar a la barra de tareas, se minimizó y restauró, y se cerró normalmente. El siguiente proceso recuperó esa preferencia y abrió en Stopped. Las preferencias reales y la entrada real de inicio estaban ausentes antes y después. |
| DI-04 | Se probó también minimizar ocultando la ventana en la bandeja. Un segundo lanzamiento salió con código 0 y restauró el mismo PID primario. El primario cerró normalmente. La composición de `Program` confirma que la ruta secundaria vuelve antes de construir el motor o la bandeja, con el mismo contrato restringido de IPC. |

No se reprodujo una discrepancia que requiriera corrección de producción. El primer intento de la sonda usó `Control.Enabled` para observar la deshabilitación modal de la ventana propietaria. Se corrigió la comprobación a `CanFocus`. Un intento posterior agotó la espera del guardado y la corrida instrumentada completó el bloqueo y el guardado. El resultado de H02.5 corresponde a esa corrida aprobada y queda en `artifacts/mj-h02-5/integration-185148/probe.log`.

## Narrador y bandeja clara

El propietario autorizó ambos escenarios. El registro previo mostró Narrador apagado y los modos de apps y shell en Oscuro.

**REV-26 · PASS.** Dos observaciones breves usaron el Resumen de voz real de Narrador, con estrategias administradas para Running y Faulted. En la primera se detuvo la sesión y se generó un fallo controlado. El historial mostró `Session status: Stopped`, `Start session, botón`, `Session status: Faulted` y `The session ended with an error.` En la segunda, el historial completo desde el arranque del lector mostró `Mode, Mouse Jiggler`, `Stop session, botón`, `Session status: Running`, `Interval, editar, read-only, 30 seconds` y `About MouJig ventana, View source code panel, Close, botón`. El foco entró a About y volvió al botón About al cerrar. El contador pasó de `00:00:00` a `00:00:15` mientras Narrador estaba activo. El historial de esa observación no contiene anuncios espontáneos del contador. Los avisos de estado aparecieron más de una vez en el historial. Se apagó Narrador con `Insert+Escape` después de cada observación y se comprobó que terminó su proceso. [Resumen de voz de Microsoft](https://support.microsoft.com/en-us/accessibility/windows/narrator/chapter-2-narrator-basics)

**REV-27 · OWNER PASS.** El controlador no expuso la bandeja de Explorer. El propietario confirmó el 2 de diciembre de 2026 que observó los iconos en Stopped y Running sobre el fondo Claro de la bandeja y pudo identificar cada estado. Running se produjo mediante la estrategia administrada. El log acreditó Running y registró la paleta oscura al despachar la transición. La evidencia del fondo Claro es la observación directa del propietario. Después se comprobó que `AppsUseLightTheme` y `SystemUsesLightTheme` recuperaron sus valores originales `0`, y que la sonda había cerrado. [Matriz visual](../../testing/VISUAL_ACCESSIBILITY_MATRIX.md)

## Quality gates locales

| Control | Resultado |
| --- | --- |
| SDK, restore, build Release | SDK `10.0.404`. Restore desde caché local con auditoría remota de NuGet deshabilitada para ese restore. Build Release con cero advertencias y errores. |
| Suite y TRX | `171/171` aprobadas en baseline y revisión. El comparador de TRX confirmó los 171 nombres sin diferencias. |
| Formato y diff | `dotnet format MouJig.slnx --verify-no-changes --no-restore` y `git diff --check` exitosos. |
| Dependencias | Cero paquetes NuGet directos o transitivos resueltos en los cuatro proyectos productivos según `project.assets.json`. |
| APIs nativas | 19 importaciones idénticas al baseline, todas en Infrastructure.Windows. Pruebas de allowlist e IPC aprobadas. |
| Identidad | Once ICO y SVG de R1 coinciden con sus blobs del baseline. El ZIP original coincide con el blob del baseline y con el SHA-256 `6d27416c68899db0e40fcd99de21e6d9d5cf1ad06ea4a5e6c54dfabf45ac278f`. Verificados los 125 hashes del manifiesto interno. |
| Enlaces | Se comprobaron destinos locales y anclas en los Markdown afectados. El conector de GitHub confirmó la corrida del baseline y el issue #8. |

La CI de rama y pull request se registra por SHA en la [Draft PR #11](https://github.com/ijchavez/moujig/pull/11). Las observaciones de Windows y del propietario corresponden a la validación local.

La [estrategia de pruebas](../../testing/TEST_STRATEGY.md#mj-h03-review-inventory) contiene el inventario de H03. El smoke de H02.5 permaneció en Stopped y la prueba de sesión usó dobles. El rendimiento, los casos de hardware, el inicio real de sesión y las campañas nativas, disruptivas y de larga duración quedan en H03.

## Cómo se conectan las piezas

`Program` crea un `SessionEngine` para el proceso primario y se lo pasa a `DesktopSession`. El botón, el menú de bandeja y el atajo terminan en el mismo método de `MainForm`. Este consulta el estado actual y captura las opciones válidas al iniciar. El motor decide si puede aceptar ese comando y conserva la estrategia admitida hasta terminar la limpieza. La ventana y la bandeja leen el mismo estado, por eso una sesión iniciada en una superficie se puede detener desde otra.

`using` vincula la vida de los recursos a quien los creó. `Program` libera el canal de restauración, la bandeja y la ventana al terminar el bucle de mensajes. La ventana libera sus temporizadores y el receptor del atajo. El segundo lanzamiento sale por una ruta corta que pide restauración al primario. Los datos de sesión activos pertenecen al motor y la configuración persistida pertenece a `PreferencesStore`. El próximo lanzamiento construye un motor nuevo en `Stopped`.
