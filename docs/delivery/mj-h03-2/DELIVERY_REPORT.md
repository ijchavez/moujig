# MJ-H03.2 — Perfilado de rendimiento y recursos

**Estado** `PERFORMANCE_REVIEW_INTERMEDIATE_NATIVE_PENDING`

Se verificó la base `4c361679dc088427f5007612b4b4c9d507241538` y el resultado exitoso de su CI. La base corresponde al merge de la PR #12. `main` local avanzó por fast-forward y se creó `codex/mj-h03-2-performance-resource-profiling`. El propietario mantuvo pendiente el perfilado de motores reales. El freeze R1.1 y el alcance de 1.0 se conservan. [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/47158946626) · [Freeze R1.1](../../design/DESKTOP_UI_FREEZE_R1_1.md) · [Backlog posterior a 1.0](https://github.com/ijchavez/moujig/issues/8)

## Rendimiento y recursos

- **Release productivo en Stopped.** Tres procesos nuevos por condición. CPU media normalizada de **0,00253% visible** y **0,00181% oculto**. Working set mediano de **70,93 MB visible** y **70,80 MB oculto**. El working set quedó por encima de la aspiración de 50 MB. Los private bytes medianos fueron 22,36 MB y 21,61 MB, respectivamente.
- **Sesiones y diálogos administrados.** El host ejecutó 30 ciclos consecutivos, verificó una sola admisión y confirmó Stop y controles editables. En una repetición de About a 96 DPI el conteo de GDI bajó de 425 a 80 al coincidir con la primera recolección natural de generación 0. A 120 DPI se estabilizó en 59. La retención a corto plazo queda abierta para seguimiento. Los resultados administrados corresponden al host de diagnóstico y sus estrategias cooperativas.
- **REV-21.** Durante la limpieza administrada retenida, 30 callbacks llegaron al hilo UI con P95 de **0,543 ms** y máximo de **0,871 ms**. Se midió por separado la duración después de liberar cada barrera y el trabajo del timer de 250 ms en la UI. La evidencia respalda la capacidad de respuesta en los recorridos observados.
- **Lanzamiento y Exit.** Tres segundas instancias restauraron el mismo PID y devolvieron código 0. Las seis instancias primarias en Stopped también cerraron con código 0. El host confirmó el guardado de una edición pendiente antes de salir.

Se trabajó en Windows 11 Home 26H2 build 26300.10075 con 32 procesadores lógicos, SDK 10.0.404 y runtime Desktop 10.0.15. El host estaba con alimentación AC y el plan Equilibrado, con el escritorio y las aplicaciones existentes. Se usaron ventanas secuenciales de 45 segundos para Stopped y de 30 segundos para estrategias administradas, con tres procesos independientes por escenario. El protocolo explica la reducción respecto de la propuesta de 120 segundos. El tiempo transcurrido, los contadores y la carga total se midieron en cada ejecución. [Protocolo](../../testing/PERFORMANCE_MEASUREMENT_PROTOCOL.md) · [Matriz y datos](../../testing/PERFORMANCE_RESOURCE_MATRIX.md) · [Entorno](data/environment.json)

## Corrección medida de REV-21

WinForms devolvía visibilidad efectiva falsa para la etiqueta del contador mientras la ventana estaba oculta. El refresco volvía a aplicar la visibilidad y provocaba trabajo de layout. La regresión registró dos eventos de visibilidad en dos refrescos del baseline y pasó al conservar por separado el valor solicitado. El contador siguió actualizándose con la ventana oculta.

Las seis corridas comparables en bandeja midieron una mediana del callback de **1,202 a 0,057 ms** en Mouse y de **0,869 a 0,057 ms** en Keep Awake. Una corrida posterior usó 120 DPI y se conservó en los datos. La CPU total media subió durante esas repeticiones. La mejora comprobada corresponde al callback. Cada corrida confirmó Stop, mostró el contador correcto al restaurarse y cerró normalmente. [Comparación de REV-21](../../testing/PERFORMANCE_RESOURCE_MATRIX.md#comparison-after-the-visibility-fix)

## REV-23

**`NOT_REPRODUCED` para la incidencia intermitente original.** El build estándar terminó sin errores. El control descartable retuvo un handle de solo lectura que impedía escritura o eliminación. MSBuild identificó al proceso controlador y devolvió MSB3027 y MSB3021. El mismo comando terminó correctamente al disponer el handle. La evidencia histórica conserva su causa abierta y el workaround de salidas aisladas. [Investigación](../../testing/PERFORMANCE_RESOURCE_MATRIX.md#rev-23--original-incident-not-reproduced)

## Gates locales

| Control | Resultado |
| --- | --- |
| Restore y build Release | Pasaron con SDK 10.0.404. El build final de la solución terminó con cero advertencias y errores. |
| Suite y nombres TRX | **183 aprobadas**, sin fallos ni omitidas. El validador TRX pasó. Se preservaron los 182 nombres y se agregó la regresión de visibilidad. |
| Formato y dependencias | `dotnet format --verify-no-changes --no-restore` pasó. El grafo evaluado conservó cero dependencias NuGet directas o transitivas en producción. La consulta de advisories no informó hallazgos, incluidas las dependencias de pruebas. |
| Imports y recursos | Se confirmaron 19 importaciones de producción, los once ICO y el ZIP del Brand Kit. Se cotejaron los 125 hashes del manifiesto interno. |
| Enlaces y diferencias | Se validaron 439 enlaces locales, incluidas 56 anclas, y 113 páginas externas por HTTPS. `git diff --check` pasó. |

Los TRX locales se conservaron en `TestResults/mj-h03-2`, incluidos el fallo dirigido antes de la corrección y la suite final. También pasó el smoke en Stopped de la copia Release corregida, con restauración por segunda instancia y cierres normales. Los resultados de CI del head publicado se registran en la Draft PR. [Datos de las mediciones](../../testing/PERFORMANCE_RESOURCE_MATRIX.md#reviewable-evidence)

La verificación final encontró cero procesos de MouJig o del host de diagnóstico. Se usaron configuraciones aisladas con inicio automático y atajo deshabilitados. El plan de energía, DPI y apariencia global se consultaron en modo lectura.

## Publicación y continuidad

La rama incluye la corrección acotada del contador, el perfilado y herramientas fuera de la solución productiva. Se mantiene el alcance aprobado de H03.3 y de los soak tests de H03.4. La decisión del propietario deja PERF-03 a PERF-06 en el Release con motores reales pendientes. El protocolo conserva la configuración, el presupuesto y las comprobaciones de cierre para cuando se autoricen.

[Registro de riesgos](../../testing/H03_RISK_REGISTER.md) · [Guía para desarrolladores Java](../../learning/H03_2_PERFORMANCE_PROFILING_FOR_JAVA_DEVELOPERS.md)
