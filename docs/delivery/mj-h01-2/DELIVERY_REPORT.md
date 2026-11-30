# Informe de entrega — MJ-H01.2

- **Encargo** Motor nativo Keep Awake para Windows, versión de desarrollo `0.1.0`.
- **Fecha** 30 de noviembre de 2026.
- **Baseline efectivo** `cada3c7fe3f628733d825c171b0be21987e81f7c`. GitHub confirmó el merge de la PR #1 por `ijchavez` y CI exitosa de `main` para ese SHA. El commit de H01.1 (`420d0d3e402ecf8e5a0f8124add29ddb6aeb47d8`) es el segundo padre del merge. `main` local avanzó por fast-forward. [PR #1](https://github.com/ijchavez/moujig/pull/1) · [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/46496227375)
- **Rama** `codex/mj-h01-2-keep-awake-engine`, creada desde ese baseline.
- **Commits** `ad60bff8182990ec6ef3f5ceb275a4c2ad2829ee` implementa el adaptador, las pruebas y la documentación técnica. `docs: record MJ-H01.2 verification` incorpora este informe. [Historial de la rama](https://github.com/ijchavez/moujig/commits/codex/mj-h01-2-keep-awake-engine/)
- **Estado de revisión objetivo** `READY_FOR_OWNER_KEEP_AWAKE_ENGINE_REVIEW`, con CI de rama y PR aprobadas en el head de la entrega. [Ejecuciones de la rama y la PR](https://github.com/ijchavez/moujig/actions/workflows/ci.yml?query=branch%3Acodex%2Fmj-h01-2-keep-awake-engine)

## Decisión y arquitectura

Se seleccionaron Power Requests. La propiedad por handle permite adquirir y liberar en distintos hilos. `SetThreadExecutionState` con `ES_CONTINUOUS` vincula el estado al hilo que lo establece. El binding usa `LibraryImport` con marshalling explícito de los `BOOL`, un `REASON_CONTEXT` con texto UTF-16 y captura de error Win32. `SafePowerRequestHandle` se ocupa del cierre y permite comunicar el fallo desde la ruta explícita de Stop. [ADR-004](../../adr/ADR-004-native-windows-integration.md)

`KeepAwakeOptions` siempre implica una solicitud de sistema y permite activar la solicitud de pantalla. El adaptador y el binding viven en `MouJig.Infrastructure.Windows`. Application conserva `ISessionStrategy` y la duración de sesión. Core y Application siguen en `net10.0` y el shell WinForms conserva su comportamiento de bootstrap. El proyecto de pruebas usa `net10.0-windows` para referenciar el adaptador. [Arquitectura](../../architecture/ARCHITECTURE.md) · [Guía para desarrolladores Java](../../learning/H01_2_WINDOWS_INTEROP_FOR_JAVA_DEVELOPERS.md)

## Propiedad y limpieza

Cada instancia pertenece a un motor. Start crea un handle por sesión y registra los incrementos exitosos conforme los adquiere. Run espera la cancelación con una tarea sin polling. Stop espera que el motor termine sus fases, intenta un clear por incremento en orden inverso y llama al cierre aunque falle algún clear. Solo usa el handle de la sesión. Conserva los fallos de liberación, incluidos varios fallos simultáneos. Si falta confirmar un cierre o clear, la sesión falla y el motor impide iniciar otra.

Los dobles comprobaron que la falla al crear no genera una obligación de cierre, la falla en el primer set requiere solo el cierre y la falla en el segundo set requiere limpiar el incremento del sistema y cerrar. También verificaron que ambos clears y el cierre se intentan ante errores, que un fallo de `CloseHandle` se propaga y que sesiones sucesivas usan handles distintos. Se ejecutó el camino administrado de `SafeHandle` con la función de cierre sustituida. [Contrato de sesión](../../architecture/SESSION_LIFECYCLE.md)

| Hallazgo | Tratamiento y evidencia |
| --- | --- |
| REV-01 | La carrera entre la comprobación de Stop y el comienzo de Run sigue siendo cooperativa. La estrategia comprueba el token antes y entre llamadas en Start. Run no toca recursos nativos. Stop espera la fase pendiente antes de limpiar. Una prueba detiene la sesión durante el set de sistema y verifica que se omiten el set de pantalla y Run. |
| REV-02 | Run espera un token cancelable sin actividad propia. La suite confirma que Stop y el vencimiento drenan esa espera y liberan la sesión. Una llamada síncrona a Windows que ya empezó debe devolver el control antes del cleanup. |
| REV-03 | Start y Stop encolan las llamadas Win32 en el pool. El prefijo síncrono de una estrategia todavía puede correr en el hilo llamador. La futura integración de escritorio debe hacer `await` de los comandos. |
| REV-04 | Con un callback que lanza, el motor conserva el error y ejecuta la limpieza. Si el cierre también falla, Stop propaga ese fallo y bloquea el siguiente Start. Las pruebas cubren ambas combinaciones usando el motor existente. |

## Verificación local

Windows x64 y SDK `10.0.404`. La apertura exclusiva de lectura y escritura del ejecutable habitual devolvió Win32 32 sin escribir en él. Restore, build y tests usaron `artifacts/mj-h01-2/build` para preservar los binarios existentes.

| Gate | Resultado observado |
| --- | --- |
| Restore `MouJig.slnx` | Cinco proyectos restaurados. El acceso a NuGet se verificó fuera del sandbox después de un error local de resolución DNS. |
| Build Release `--no-restore` | 0 errores y 0 advertencias. |
| Tests Release `--no-build` | **49 ejecutadas y 49 aprobadas**, 0 fallidas, 0 omitidas. 5 de arquitectura originales, 6 de opciones de sesión, 19 del motor administrado, 17 del adaptador y 2 de interop. |
| `scripts/Test-TrxResult.ps1` | Aprobó `TestResults/mj-h01-2/moujig.trx` y corroboró sus contadores. |
| `dotnet format MouJig.slnx --verify-no-changes --no-restore` | Código 0 con el layout aislado. VSTest y Roslyn requirieron ejecución fuera del sandbox para iniciar sus procesos y canales locales. |
| Dependencias | 0 paquetes NuGet directos o transitivos en los cuatro proyectos productivos. El grafo de pruebas conserva los mismos 16 paquetes resueltos que el baseline local de H01.1. La auditoría de NuGet no reportó vulnerabilidades en los orígenes consultados. |
| Enlaces relativos y `git diff --check` | Verificados en el checkout y en el diff preparado para commit. Los binarios y TRX son locales. |
| Ejemplo de validación Windows | Compiló en Release con 0 errores y 0 advertencias. Queda pendiente su ejecución autorizada. |

## Trazabilidad

| Requisitos | Evidencia |
| --- | --- |
| RF-01, RF-06 | El motor existente conserva Start, Stop y duración. La prueba con tiempo virtual verifica vencimiento y un nuevo handle en la siguiente sesión. |
| RF-05, RF-07 | El adaptador pide `SystemRequired` y opcionalmente `DisplayRequired`. La auditoría de imports del assembly verifica cuatro llamadas, dedicadas a energía y cierre de handles. |
| RF-14, RF-16 y RNF-06 | Las pruebas verifican el orden, el alcance y los resultados de limpieza con dobles. La liberación real en Windows y el Exit del producto siguen pendientes. |
| RNF-05, RNF-08 y RNF-09 | Interop en el pool, configuración inmutable, modo validado, errores Win32 observables y falla de Stop si el cierre no se confirma. |
| RNF-14, RNF-15 | El binding carece de mecanismo de elevación y el grafo productivo queda sin paquetes externos. El comportamiento bajo usuario estándar se verificará en Windows. |

## Validación pendiente en Windows

La aceptación de solicitudes depende de la política de Windows y del equipo. La suspensión explícita puede terminar las solicitudes. Modern Standby en batería puede terminar la solicitud de sistema cinco minutos después del timeout de suspensión. El bloqueo aplica políticas propias de Windows y el apagado termina el proceso. El adaptador preserva estas decisiones y no vuelve a emitir solicitudes tras un evento del sistema.

Para la futura prueba nativa, el propietario debe autorizar una ejecución fuera de CI. Compilar y ejecutar el [ejemplo acotado para Windows 11 x64](../../testing/TEST_STRATEGY.md#owner-approved-windows-check) con usuario estándar. Comparar `powercfg /requests` antes, durante y después, con la opción de retención de pantalla desactivada y activada. Probar Ctrl+C y vencimiento. Registrar la ausencia de solicitudes del proceso tras cada terminación, cualquier diagnóstico nativo y el comportamiento en batería, suspensión explícita, bloqueo y apagado. El laboratorio debe conservar el plan de energía y las solicitudes de otros procesos.

Para MJ-H01.3, una vez autorizado, conviene revisar la API de movimiento y probar sus límites con dobles antes de incorporar llamadas reales. Conservar la composición por estrategia y el contrato de cancelación y limpieza. La composición WinForms y el framework E2E permanecen en sus etapas correspondientes.
