# Informe de entrega — MJ-H01.4

- **Fecha de actualización** 1 de diciembre de 2026.
- **Estado** `NATIVE_VALIDATION_BLOCKED`. El propietario autorizó las seis corridas esenciales. El host está verificado y falta disponer de una consola interactiva controlada para el host y de una segunda consola que pueda consultar solicitudes de energía.
- **Baseline** `e291baf57b4f93575f292142aae872f7073a434d`. GitHub confirmó el merge autorizado de la PR #3. `origin/main` apuntaba a ese SHA y su Windows CI terminó con `success`. `main` local avanzó desde `0e191f73b016647f54cf20c0dde58aa04f84ba14` mediante fast-forward. [PR #3](https://github.com/ijchavez/moujig/pull/3) · [CI posterior al merge](https://github.com/ijchavez/moujig/actions/runs/46538095945)
- **Rama** `codex/mj-h01-4-native-engines-validation`. Los tres documentos preparados se conservaron byte por byte al cambiar de rama. El árbol del baseline coincide con el del head revisado `da0e915c8edb4f2baca8811500dd8562657ca4e0`. Se reutilizaron el host compilado y los resultados locales de ese árbol. [CI de rama H01.3](https://github.com/ijchavez/moujig/actions/runs/46517948727) · [CI de PR H01.3](https://github.com/ijchavez/moujig/actions/runs/46517999033) · [CI de H01.4](https://github.com/ijchavez/moujig/actions/workflows/ci.yml?query=branch%3Acodex%2Fmj-h01-4-native-engines-validation)

## Entorno y ejecución

La preparación se hizo con Windows x64, build `26300.10075`, y SDK x64 `10.0.404` desde `C:\Program Files\dotnet\dotnet.exe`. El token del proceso de preparación no tenía el rol de administrador activo. El shell tenía entrada y salida redirigidas y no se confirmó un escritorio físico dedicado con una ventana de prueba. Se confirmó la presencia de `powercfg.exe`. Los datos de alimentación, disposición de monitores, DPI y políticas del equipo de prueba se registrarán en la ejecución controlada.

El host se generó en `artifacts/mj-h01-4/native-engine-check`, con el ejecutable x64 en `artifacts/mj-h01-4/host-build/bin/MouJig.NativeEngineCheck/release`. Al retomar se verificó el mismo SHA-256 del ejecutable preparado, `BA9BCEB14E9026497E5FAB9AD29566ECF45528E9EA6FDC08DE468EBDC0E38323`. El procedimiento reproduce el proyecto y su código desde el checkout. El host queda fuera de la solución y de la distribución. Cada sesión tiene un límite de 120 segundos en Running. `power --twice` permite observar dos sesiones en el mismo motor con hasta 240 segundos acumulados en Running. El host espera la limpieza y muestra el estado final y los errores. El modo de energía deja 15 segundos de observación con el PID vivo después de cada limpieza. [Comandos para autorización, efectos y cancelación](../../testing/TEST_STRATEGY.md#essential-runs-for-owner-authorization)

Se ejecutaron la compilación del host, `--help` y el rechazo de un argumento inválido. En una copia temporal con una estrategia administrada de prueba se observaron ocho casos, con limpieza esperada en todos. Vencimiento, cancelación en Running y dos sesiones consecutivas devolvieron `0`. Cancelación durante Start, fallos de Start, Run y Stop, y terminación prematura devolvieron `1`. En el fallo de Run, el snapshot final conservó `Faulted` aunque el motor completó la limpieza. Estos resultados comprueban el criterio del host y el contrato administrado.

El 1 de diciembre se confirmó de nuevo el hash del host. Windows identificó la sesión `1` como consola física activa y el proceso de Codex pertenecía a esa sesión. Su entrada y salida estaban redirigidas y su token carecía del rol Administrador activo. La inspección de ventanas no encontró una consola o ventana de prueba identificable. `powercfg /a` devolvió `0` y mostró S3 e hibernación disponibles. `powercfg /requests` devolvió `1` con un mensaje de permisos insuficientes. El preflight quedó registrado localmente en `artifacts/mj-h01-4/native-evidence`. Ninguna de las seis corridas se inició.

Hay 16 escenarios esenciales bloqueados y cuatro adicionales sin ejecutar. KA-01 conserva la evidencia parcial de los estados de suspensión disponibles. Falta la línea base de solicitudes existentes. El recolector local `artifacts/mj-h01-4/Collect-NativeEvidence.ps1` comprueba el hash y, desde una consola con permiso de diagnóstico, registra muestras de solicitudes, timestamps, PID y salida. Las muestras durante la vida del proceso permiten comprobar liberación antes de que Windows cierre el proceso. `artifacts/mj-h01-4/Invoke-AuthorizedRun.ps1` comprueba la consola física, la arquitectura, el token sin elevación y el hash, y registra la salida del host en un transcript. Ambos scripts pasaron la comprobación de sintaxis. El recolector reprodujo el bloqueo de permisos en su modo de solo lectura. El propietario aporta las observaciones del puntero y las interacciones físicas. La observación de una solicitud registrada y la de suspensión realmente evitada requieren evidencias distintas. [Matriz de escenarios](../../testing/NATIVE_VALIDATION_MATRIX.md)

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
