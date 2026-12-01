# Informe de entrega — MJ-H01.4

- **Fecha de actualización** 1 de diciembre de 2026.
- **Estado** `PARTIAL_NATIVE_VALIDATION`. El propietario autorizó seis corridas esenciales y completó las cinco primeras. Hay 13 escenarios esenciales aprobados. Quedan pendientes confirmar el contexto de MJ-03 y MJ-04 y ejecutar la corrida de bordes.
- **Baseline** `e291baf57b4f93575f292142aae872f7073a434d`. GitHub confirmó el merge autorizado de la PR #3. `origin/main` apuntaba a ese SHA y su Windows CI terminó con `success`. `main` local avanzó desde `0e191f73b016647f54cf20c0dde58aa04f84ba14` mediante fast-forward. [PR #3](https://github.com/ijchavez/moujig/pull/3) · [CI posterior al merge](https://github.com/ijchavez/moujig/actions/runs/46538095945)
- **Rama** `codex/mj-h01-4-native-engines-validation`. Los tres documentos preparados se conservaron byte por byte al cambiar de rama. El árbol del baseline coincide con el del head revisado `da0e915c8edb4f2baca8811500dd8562657ca4e0`. Se reutilizaron el host compilado y los resultados locales de ese árbol. [CI de rama H01.3](https://github.com/ijchavez/moujig/actions/runs/46517948727) · [CI de PR H01.3](https://github.com/ijchavez/moujig/actions/runs/46517999033) · [CI de H01.4](https://github.com/ijchavez/moujig/actions/workflows/ci.yml?query=branch%3Acodex%2Fmj-h01-4-native-engines-validation)

## Entorno y ejecución

La preparación se hizo con Windows x64, build `26300.10075`, y SDK x64 `10.0.404` desde `C:\Program Files\dotnet\dotnet.exe`. El token del proceso de preparación no tenía el rol de administrador activo. El shell tenía entrada y salida redirigidas y no se confirmó un escritorio físico dedicado con una ventana de prueba. Se confirmó la presencia de `powercfg.exe`. Los datos de alimentación, disposición de monitores, DPI y políticas del equipo de prueba se registrarán en la ejecución controlada.

El host se generó en `artifacts/mj-h01-4/native-engine-check`, con el ejecutable x64 en `artifacts/mj-h01-4/host-build/bin/MouJig.NativeEngineCheck/release`. Al retomar se verificó el mismo SHA-256 del ejecutable preparado, `BA9BCEB14E9026497E5FAB9AD29566ECF45528E9EA6FDC08DE468EBDC0E38323`. El procedimiento reproduce el proyecto y su código desde el checkout. El host queda fuera de la solución y de la distribución. Cada sesión tiene un límite de 120 segundos en Running. `power --twice` permite observar dos sesiones en el mismo motor con hasta 240 segundos acumulados en Running. El host espera la limpieza y muestra el estado final y los errores. El modo de energía deja 15 segundos de observación con el PID vivo después de cada limpieza. [Comandos para autorización, efectos y cancelación](../../testing/TEST_STRATEGY.md#essential-runs-for-owner-authorization)

Se ejecutaron la compilación del host, `--help` y el rechazo de un argumento inválido. En una copia temporal con una estrategia administrada de prueba se observaron ocho casos, con limpieza esperada en todos. Vencimiento, cancelación en Running y dos sesiones consecutivas devolvieron `0`. Cancelación durante Start, fallos de Start, Run y Stop, y terminación prematura devolvieron `1`. En el fallo de Run, el snapshot final conservó `Faulted` aunque el motor completó la limpieza. Estos resultados comprueban el criterio del host y el contrato administrado.

El 1 de diciembre se confirmó de nuevo el hash del host. Windows identificó la sesión `1` como consola física activa. El proceso de Codex pertenecía a esa sesión, con I/O redirigida y sin acceso a `powercfg /requests`. El propietario abrió dos consolas en la sesión física. La consola estándar ejecutó el host con token sin elevación y la administradora se usó para diagnóstico de solo lectura. En esa segunda consola, `powercfg /a` y `powercfg /requests` devolvieron `0`. La línea base de las 10:33:01 ART registró S3, hibernación y solicitudes preexistentes de sistema, sin entradas atribuibles a MouJig. Los registros completos quedaron en `artifacts/mj-h01-4/native-evidence`.

| Corrida | Evidencia observada el 1 de diciembre, hora argentina |
| --- | --- |
| 1 · `power` | PID `37668`, inicio a las 10:41:00, token sin elevación. `SYSTEM` presente y `DISPLAY` ausente para el host. El propietario observó el puntero quieto. Ctrl+C terminó la sesión con `Stopped`, sin fallo y con `00:01:53.1255117` transcurridos. `SYSTEM` ya estaba ausente a las 10:42:54 con el PID vivo. El proceso salió a las 10:43:08 con código `0`. |
| 2 · `power --display` | PID `41408`, inicio a las 10:44:01, token sin elevación. `SYSTEM` y `DISPLAY` presentes. Vencimiento automático con `Stopped`, sin fallo y con `00:02:00.0004262` transcurridos. Ambas solicitudes estaban ausentes a las 10:46:01 con el PID vivo. El proceso salió a las 10:46:16 con código `0`. |
| 3 · `power --twice` | PID `36052`, token sin elevación. Una entrada propia `SYSTEM` durante cada sesión. Ambas vencieron con `Stopped` y sin fallo. La solicitud estaba ausente entre sesiones a las 10:52:24 y después de la segunda a las 10:54:38 con el PID vivo. El proceso salió a las 10:54:53 con código `0`. |
| 4 · `mouse` | PID `8612`, inicio a las 10:55:54, token sin elevación. El puntero se estabilizó durante el primer segundo. Se midió un desplazamiento horizontal de 1 píxel físico a los 30,073 s, desde `(-1358, 258)` hasta `(-1357, 258)`. Queda por confirmar con el propietario el foco y la ausencia de intervención en ese momento. Ctrl+C dejó `Stopped` sin fallo a los `00:01:45.9769745`. El proceso salió con código `0`. No aparecieron solicitudes propias en 54 muestras. Hubo desplazamientos grandes tras Stop. Un muestreo posterior de solo lectura registró 52 segundos con el puntero quieto y sin errores de lectura. |
| 5 · `mouse` | PID `37876`, inicio a las 12:34:45, token sin elevación. Las coordenadas no cambiaron alrededor de los segundos 30 y 60. A los 90,095 s se observó un desplazamiento horizontal de 1 píxel físico, desde `(-1366, 1090)` hasta `(-1365, 1090)`. Falta confirmar el momento y tipo de interacción del propietario. La sesión venció con `Stopped`, sin fallo, a los `00:02:00.0036919`. El proceso salió a las 12:36:45 con código `0`. El muestreo posterior de 32 segundos no detectó cambios de posición ni errores de lectura. |
| 6 · `mouse` | Pendiente de ejecución y observación física de los bordes de un mismo monitor. |

Los ocho escenarios esenciales de Keep Awake y cinco de Mouse Jiggler tienen `PASS`. Tres escenarios esenciales quedan bloqueados y los cuatro adicionales siguen sin ejecutar. Las solicitudes registradas acreditan adquisición y liberación. La prevención efectiva de suspensión requiere observar un timeout de inactividad comparable. En las corridas de puntero, el recolector usa lecturas pasivas de coordenadas físicas. La atribución considera la intervención del propietario y el momento observado. [Matriz de escenarios](../../testing/NATIVE_VALIDATION_MATRIX.md) · [GetPhysicalCursorPos](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getphysicalcursorpos)

El recolector local `artifacts/mj-h01-4/Collect-NativeEvidence.ps1` registra muestras de solicitudes, timestamps, PID, terminación y código de salida. `artifacts/mj-h01-4/Invoke-AuthorizedRun.ps1` comprueba la consola física, arquitectura, token y hash, y registra los snapshots en un transcript. Dos intentos previos a la primera sesión terminaron antes de activar el motor. El primero se detuvo en el control de arquitectura del lanzador. Se sustituyó por una consulta de arquitectura nativa de Windows, que devolvió `0x8664` en Windows PowerShell. El segundo devolvió código `2` al descomponer `power` como caracteres por el uso de splatting con un valor escalar. Se cambió el lanzador local a una matriz de argumentos y se verificaron las seis invocaciones con un proceso de prueba. La primera sesión real confirmó el funcionamiento del lanzador, del transcript y del recolector. El binario del host conservó el hash documentado.

## Quality gates

| Gate | Resultado observado |
| --- | --- |
| Restore de `MouJig.slnx` | Cinco proyectos restaurados. |
| Build Release | 0 errores y 0 advertencias. |
| Test Release | **91 ejecutadas y aprobadas**, 0 fallidas, 0 omitidas. |
| Control TRX | `scripts/Test-TrxResult.ps1` aprobó `TestResults/mj-h01-4/moujig.trx`. Coinciden los 91 nombres de prueba del TRX de H01.3. |
| Formato | `dotnet format MouJig.slnx --verify-no-changes --no-restore` devolvió `0`, con `ArtifactsPath` aislado. |
| Dependencias | 0 paquetes NuGet resueltos en los cuatro proyectos productivos. El proyecto de pruebas conserva los mismos 16 paquetes y versiones de H01.3. |
| Host x64 temporal | Compiló en Release con 0 errores y 0 advertencias. Ayuda `0`, argumento inválido `2`. |
| Enlaces y espacios en blanco | 84 enlaces y anclas locales válidos en 34 documentos, incluidos 14 de esta entrega. Se verificaron los destinos externos de los tres documentos y `git diff --check`. |

Las verificaciones locales de la solución usaron `artifacts/mj-h01-4/build` para preservar los binarios y TRX anteriores. La prueba de apertura exclusiva del ejecutable habitual no reprodujo el bloqueo histórico. La suite ordinaria usa dobles e inspección del interop. Los checks remotos acreditan los SHA indicados arriba. La validación nativa queda fuera de GitHub Actions.

## Hallazgos y riesgos residuales

El ejemplo anterior podía devolver `0` ante un fallo de Run. La condición revisaba `Stopped` al vencimiento, pero la ruta de Ctrl+C omitía esa comprobación. Si el motor ya estaba en `Faulted` y la limpieza había terminado correctamente, `StopAsync` podía retornar sin excepción. Se clasifica como un defecto mayor del diagnóstico porque podía dar un resultado favorable falso para RF-14 y RNF-09. La comprobación reproducible usa una estrategia que falla en Run y completa Stop. El contrato del host exige un snapshot limpio y un código `1` ante el fallo. La prueba con el doble observó ambos resultados esperados. No se identificaron defectos concretos del producto durante las comprobaciones administradas y estáticas. [Ciclo de vida](../../architecture/SESSION_LIFECYCLE.md) · [Requisitos](../../architecture/REQUIREMENTS.md)

| Hallazgo | Tratamiento y riesgo pendiente |
| --- | --- |
| REV-06, REV-16 | Adquisición, liberación y efectos reales de ambos motores pendientes. La matriz especifica evidencia antes, durante y después de la limpieza. |
| REV-07 | Windows puede terminar las solicitudes ante Sleep explícito. Lock, Sleep y shutdown requieren autorización específica. AC y batería dependen del equipo y de la configuración de Modern Standby. |
| REV-08 | La composición de opciones por sesión se resolverá en H02 con el diseño aprobado de WinForms. |
| REV-10 | El bloqueo histórico no se reprodujo. Se conservaron los artefactos previos utilizando una ruta aislada. |
| REV-11 | El desplazamiento efectivo puede diferir de los 2 píxeles nominales según los ajustes del puntero, DPI y límites. Hay que medirlo. |
| REV-12, REV-14 | Las muestras de actividad, geometría y escritorio son no atómicas. El margen de borde es heurístico y quedan carreras inherentes con la interacción y los cambios de pantalla. |
| REV-13 | El movimiento requiere la consola física activa y el escritorio de entrada admitido. Un terminal con I/O redirigida no verifica esas condiciones. |
| REV-15 | Windows puede entregar después de Stop un evento que ya aceptó. Hay que contrastar cualquier movimiento cercano a Stop con los tiempos de cancelación y limpieza. |

## Condiciones para revisar la integración con WinForms

Cerrar los escenarios esenciales de ambos motores con evidencia nativa antes de declarar `READY_FOR_OWNER_DESKTOP_INTEGRATION_REVIEW`. Registrar disponibilidad y riesgos de las pruebas adicionales. En H02, componer las estrategias y opciones en Desktop, iniciar en `Stopped`, aplicar los cambios de configuración en la siguiente sesión y observar Stop y los fallos del snapshot. Mantener Start y Stop asincrónicos en la UI y esperar la limpieza durante Exit. Ante un fallo de limpieza, mostrarlo y conservar la regla de bloqueo de nuevos Starts del motor. [Arquitectura](../../architecture/ARCHITECTURE.md) · [Roadmap](../../architecture/ROADMAP.md)
