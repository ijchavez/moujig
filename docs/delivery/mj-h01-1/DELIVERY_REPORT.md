# Informe de entrega — MJ-H01.1

- **Encargo** Motor administrado de sesiones, versión de desarrollo 0.1.0
- **Fecha** 30 de noviembre de 2026
- **Base** `main` en `0a31fd65dbda1dea242729208907eb67a61465c3`
- **Rama** `codex/mj-h01-1-session-engine`
- **Estado de revisión local** `READY_FOR_OWNER_SESSION_ENGINE_REVIEW` tras los gates locales. La publicación debe verificar CI de la rama y de la Draft PR.

El preflight confirmó el mismo SHA en el checkout y en el remoto. La rama se creó desde ese baseline con el worktree limpio. El [workflow de la base](https://github.com/ijchavez/moujig/actions/runs/46481676634) había validado las cinco pruebas originales.

## Entrega y arquitectura

| Área | Archivos |
| --- | --- |
| Core | `SessionMode.cs`, `SessionState.cs`, `SessionOptions.cs` y `SessionSnapshot.cs`. |
| Application | `ISessionStrategy.cs`, `SessionEngine.cs` y referencia a Core. |
| Pruebas | `SessionEngineTests.cs`, `SessionOptionsTests.cs`, referencias a Core y Application y paquete de tiempo de pruebas. |
| Documentación | README, arquitectura, requisitos, roadmap, estrategia de QA, contrato de sesión, guía de aprendizaje e informe. |

Core y Application siguen en `net10.0`. Application depende únicamente de Core. Los cuatro proyectos de producción resuelven **0 paquetes NuGet**. Se verificó el grafo en `project.assets.json`. Desktop e Infrastructure.Windows no incorporaron cambios. Las cinco pruebas originales de arquitectura se preservaron sin modificaciones.

El [contrato de sesión](../../architecture/SESSION_LIFECYCLE.md) se escribió antes del código. El motor reserva un único modo desde **Stopped** hasta **Starting**. Informa **Running** después de que la estrategia termina su inicio. **Stopping** cancela y espera el trabajo antes de la limpieza. Al concluir pasa a **Stopped** o **Faulted** según el resultado. Tras una falla con limpieza exitosa, un Start explícito puede crear otra sesión. Una liberación fallida conserva **Faulted**, rechaza otro Start y devuelve la misma falla en futuros Stop.

La opción de duración es inmutable. `TimeProvider` mide el intervalo con timestamps monotónicos y `Task.Delay` proporciona un plazo cancelable de una sola ejecución. El tiempo en setup y cleanup queda fuera del intervalo. Una estrategia que no coopera con la cancelación puede prolongar Stopping. El motor espera su finalización antes de informar liberación. El contrato separa el ciclo de vida administrado de la futura afinidad de hilos y propiedad de recursos nativos.

## Evidencia local

Se utilizó Windows x64 y SDK **10.0.404**. El archivo en la ruta habitual `bin/Release` seguía sin admitir escritura (Win32 32). Se comprobó el bloqueo sin sobrescribir el ejecutable y se usó `artifacts/mj-h01-1/build` para conservar la evidencia de H00.1. Los comandos de MSBuild usaron `--disable-build-servers -m:1` en este entorno.

| Gate | Resultado |
| --- | --- |
| `dotnet restore MouJig.slnx --artifacts-path artifacts/mj-h01-1/build` | PASS. Cinco proyectos restaurados. |
| `dotnet build MouJig.slnx -c Release --no-restore --artifacts-path artifacts/mj-h01-1/build` | PASS. 0 errores y 0 advertencias. |
| `dotnet test MouJig.slnx -c Release --no-build --artifacts-path artifacts/mj-h01-1/build` | PASS. 30 ejecutadas y aprobadas. 0 fallidas y 0 omitidas. |
| Control de TRX | PASS. `TestResults/mj-h01-1/moujig.trx` con 5 pruebas de arquitectura, 6 de opciones y 19 del motor. |
| `dotnet format MouJig.slnx --verify-no-changes --no-restore` | PASS con `ArtifactsPath` y `UseArtifactsOutput` apuntando al layout aislado. |
| Dependencias, enlaces relativos y `git diff --check` | PASS. Los resultados de compilación y pruebas se excluyen del diff. |

Se agregó `Microsoft.Extensions.TimeProvider.Testing` **10.0.0** solo a pruebas. `FakeTimeProvider` avanza el tiempo virtual para vencimiento y ausencia de plazo, y `TaskCompletionSource` controla los interleavings. Los límites de espera detectan deadlocks. El script TRX corroboró los contadores de ejecución. [Paquete de pruebas de Microsoft](https://packages.nuget.org/packages/Microsoft.Extensions.TimeProvider.Testing/10.0.0).

## Trazabilidad

| Requisitos | Evidencia administrada |
| --- | --- |
| RF-01 | Start explícito, un modo, exclusión de Start simultáneos y Stop idempotente. |
| RF-06 | Duración opcional, horario de inicio de Running y expiración determinista. |
| RF-14 y RF-16 | Stop espera el trabajo, los callbacks de cancelación, y la liberación. Los tests verifican recursos parcialmente adquiridos. |
| RNF-05 y RNF-06 | Esperas asíncronas, transiciones cortas con lock y ausencia de actividad tras Stop exitoso. |
| RNF-08 y RNF-09 | Configuración inmutable validada, errores observables y recuperación condicionada a la limpieza. |

La evidencia cubre el componente administrado. La ejecución nativa, la restauración real del cursor o estado de energía, la afinidad de hilo, la respuesta de la UI, el Exit y E2E quedan sin ejecutar en H01.1. El shell se mantiene sin conexión al motor. La CI remota se verifica sobre los SHAs de la rama y la Draft PR tras su publicación.

La [guía para desarrolladores Java](../../learning/H01_1_SESSION_ENGINE_FOR_JAVA_DEVELOPERS.md) explica records, interfaces, enums, tareas asíncronas, señales de cancelación, tiempo monotónico y propiedad de recursos.

Para MJ-H01.2, revisar por separado el contrato de adquisición y liberación de cada adaptador Windows. Antes de conectarlo al escritorio, confirmar que su trabajo queda representado por las tareas de estrategia y documentar cómo cumple los requisitos nativos de limpieza y afinidad.
