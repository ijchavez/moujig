# Informe de entrega — MJ-H01.3

- **Fecha** 30 de noviembre de 2026.
- **Baseline** `0e191f73b016647f54cf20c0dde58aa04f84ba14`. GitHub registró el merge de la PR #2 por `ijchavez`. El segundo padre del merge es `6daa1c8e241562eb9468c6425ac6930d3d898161`, el head de H01.2. El workflow de `main` para ese SHA terminó con éxito antes de implementar. El checkout estaba limpio y `main` local avanzó por fast-forward. [PR #2](https://github.com/ijchavez/moujig/pull/2) · [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/46513832651)
- **Rama** `codex/mj-h01-3-mouse-jiggler-engine`. El estado objetivo `READY_FOR_OWNER_MOUSE_JIGGLER_ENGINE_REVIEW` requiere CI aprobada para la rama y la PR en borrador. [Ejecuciones de la rama y la PR](https://github.com/ijchavez/moujig/actions/workflows/ci.yml?query=branch%3Acodex%2Fmj-h01-3-mouse-jiggler-engine)

## Decisión y arquitectura

Se seleccionó `SendInput` relativo, con un solo `INPUT_MOUSE` de movimiento horizontal por intento elegible. `GetCursorPos` permite comprobar si la posición cambia entre lecturas y `GetLastInputInfo` aporta una heurística de inactividad. `SetCursorPos` y la variante absoluta de `SendInput` quedaron fuera de la implementación porque un destino calculado a partir de una muestra anterior puede sobrescribir un movimiento reciente. La alternativa absoluta también requiere normalizar el destino según los límites del escritorio virtual. Windows aplica UIPI a la inserción. [ADR-004](../../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision)

`MouseJigglerStrategy` implementa `ISessionStrategy` y delega las operaciones de escritorio a `IMouseInput`. `NativeMouseInput` contiene las declaraciones P/Invoke, la unión `INPUT` y el constructor del evento de movimiento. Todo vive en `MouJig.Infrastructure.Windows`. Application conserva la coordinación y la duración máxima. Keep Awake conserva su adaptador y la propiedad de sus handles. El shell WinForms sigue en la fase de bootstrap. [Arquitectura](../../architecture/ARCHITECTURE.md) · [Guía para desarrolladores Java](../../learning/H01_3_MOUSE_INTEROP_FOR_JAVA_DEVELOPERS.md)

## Configuración y movimiento

| Opción | Predeterminado | Rango inclusivo |
| --- | --- | --- |
| Intervalo | 30 segundos | 5 segundos a 5 minutos |
| Desplazamiento nominal horizontal | 2 píxeles | 1 a 4 píxeles |

Los límites de intervalo acotan la frecuencia y permiten comprobaciones manuales con una sesión finita. Los límites de desplazamiento mantienen pequeño el delta solicitado. La dirección preferida alterna después de cada inserción y puede invertirse cerca de un borde. El motor verifica el monitor y la región de confinamiento en cada intento, con un margen de ocho veces el delta nominal para contemplar aceleración y escalado. Ese margen es una estimación de seguridad. El desplazamiento físico puede variar aunque Windows acepte el evento. [Decisión de movimiento](../../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision)

El intento requiere una sesión conectada a la consola física activa, el escritorio `Default` recibiendo entrada, un estado de primer plano conocido sin captura o menús y al menos diez segundos desde la última entrada reportada. Ante un cambio entre lecturas o una consulta inconclusa se omite el intento. Las muestras quedan dentro de la operación. La heurística puede incluir entrada sintética, perder cambios dentro del mismo tick o quedar desactualizada antes de insertar. Los resultados reales con aceleración, DPI mixto, cambios de monitor y bloqueo se medirán en Windows.

## Cancelación y errores

Start valida el modo y observa la cancelación sin acceder al escritorio. Run espera el primer intervalo completo y espera otro intervalo después de cada intento. Cada intento se ejecuta en el pool y comprueba la cancelación entre llamadas. Stop y el vencimiento del motor cancelan la espera y drenan la operación en curso. Un retorno de cero eventos o un conteo inválido deja un fallo en el snapshot. La estrategia carece de handles propios, reintentos de inserción y coordenadas guardadas que restaurar. Después de Stop exitoso del motor no se realizan más llamadas de esa sesión. Windows conserva el control sobre la entrega de un evento que ya aceptó. [Contrato de sesión](../../architecture/SESSION_LIFECYCLE.md#mouse-jiggler-strategy)

## Verificación local

Windows x64 con el SDK `10.0.404`. Una apertura exclusiva del ejecutable habitual confirmó que persistía el bloqueo Win32 32. Restore, build, test y format usaron el layout aislado de `artifacts/mj-h01-3/build`. Los binarios y TRX anteriores se conservaron.

| Gate | Resultado observado |
| --- | --- |
| Restore `MouJig.slnx` | Cinco proyectos restaurados. |
| Build Release `--no-restore` | 0 errores y 0 advertencias. |
| Test Release `--no-build` | **91 ejecutadas y aprobadas**, 0 fallidas, 0 omitidas. 42 casos nuevos. |
| Validación TRX | `scripts/Test-TrxResult.ps1` aprobó `TestResults/mj-h01-3/moujig.trx`. La comparación por nombre con el TRX de H01.2 confirmó 49 de 49 casos previos. |
| `dotnet format MouJig.slnx --verify-no-changes --no-restore` | Código 0 con `ArtifactsPath` apuntando al layout aislado. |
| Dependencias | 0 paquetes NuGet resueltos en los cuatro proyectos productivos. El grafo de pruebas conserva los 16 paquetes y versiones del baseline. |
| Enlaces y `git diff --check` | 73 enlaces y anclas locales válidos en 32 documentos. Los 43 destinos externos de la documentación modificada respondieron HTTP 200 tras actualizar una referencia de Microsoft. La comprobación de espacios en blanco pasó. |
| Host del procedimiento controlado | Compiló en Release con 0 errores y 0 advertencias. Su ejecución queda pendiente. |

El entorno restringido no ejecutó correctamente MSBuild al primer intento. Las ejecuciones finales de restore, build, test y format usaron los procesos y el acceso al SDK del host. La validación automatizada utiliza dobles para el escritorio y energía, e inspección estructural del assembly para los imports y layouts.

## Trazabilidad y hallazgos

| Requisitos | Evidencia |
| --- | --- |
| RF-01, RF-06 | Pruebas de activación explícita, vencimiento antes y después de un movimiento, detención y sesiones consecutivas. |
| RF-02, RF-03, RNF-08 | Opciones inmutables, pruebas de límites y secuencia determinista con reloj virtual. |
| RF-05, RNF-10, RNF-11, RNF-14 | El doble verifica supresión por actividad, escritorio y límites. El assembly restringe las llamadas autorizadas. Coordenadas, DPI y permisos reales requieren la prueba controlada. |
| RF-07, RF-14, RF-16, RNF-05, RNF-06, RNF-09 | Pruebas de independencia de ambos modos, cancelación antes y durante I/O nativa simulada, drenaje sin trabajo posterior y propagación de errores. Exit funcional y liberación de solicitudes reales quedan pendientes. |
| RNF-07, RNF-15 | Interop aislada y sin paquetes productivos. |

| Hallazgo | Tratamiento |
| --- | --- |
| REV-06 | La validación real de Power Requests sigue pendiente y figura en el procedimiento para ambos motores. |
| REV-07 | Windows puede terminar solicitudes por suspensión explícita. Verificarlo en el equipo de prueba con las políticas existentes. Keep Awake conserva su comportamiento de adquisición y liberación. |
| REV-08 | La configuración por sesión se tratará al diseñar la composición de H02. |
| REV-09 | La prueba original conserva los cuatro imports de Keep Awake. Otra prueba fija la lista exacta de funciones de Mouse Jiggler y exige que las demás clases del assembly carezcan de imports. |
| REV-10 | Se confirmó el bloqueo preexistente y se compilaron los nuevos binarios en la ruta aislada. |

## Validación nativa e integración

Antes de integrar WinForms, el propietario debe autorizar una ejecución en Windows 11 x64 con usuario estándar en el entorno interactivo de prueba. Compilar el host temporal del procedimiento y ejecutar un modo por vez. Para Keep Awake, comparar `powercfg /requests` antes, durante y después de Stop y vencimiento, con y sin retención de pantalla. Registrar también batería, AC y suspensión explícita. Para Mouse Jiggler, observar el desplazamiento con el puntero en reposo y cerca de bordes, con actividad, captura, varios monitores, DPI mixto, bloqueo y cambios de sesión. Registrar la configuración, los movimientos observados, los resultados de Stop y vencimiento y cualquier fallo en el snapshot. [Procedimiento reproducible](../../testing/TEST_STRATEGY.md#owner-approved-windows-check)

Para H02, usar los resultados nativos al diseñar la composición. Construir la estrategia y sus opciones validadas en el punto de composición que defina el propietario. Traducir las acciones explícitas de la UI a Start y Stop del motor, mostrar el estado y los fallos del snapshot y esperar Stop antes de Exit. H02 y el framework E2E permanecen diferidos.
