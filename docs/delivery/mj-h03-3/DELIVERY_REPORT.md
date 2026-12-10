# MJ-H03.3 | Validación nativa de Windows y hardware

**Bloque D.1 · `OWNER_REVIEW_PASS` al 8 de diciembre de 2026.** El propietario aprobó técnicamente el head `0b4aa82699468fa8395896e9ce9c447fc18f590f`. La CI de push y la del PR registraron 183 pruebas aprobadas cada una, con cero fallos y cero omisiones. La aceptación cubre la instancia única, Restore, salida normal y recuperación dentro de la misma cuenta estándar y sesión, y el solapamiento de cierre observado en las rondas 1–3. Las rondas 4–6 siguen `INCONCLUSIVE` para el solapamiento. [Evidencia de D.1](data/BLOCK_D1_EVIDENCE.md) · [CI de push](https://github.com/ijchavez/moujig/actions/runs/48108039614) · [CI de pull request](https://github.com/ijchavez/moujig/actions/runs/48108054295)

## MJ-06 · Confinamiento del cursor

**Aceptación del 8 de diciembre de 2026 · `MJ06_CURSOR_CONFINEMENT_OWNER_REVIEW_PASS`.** El propietario aprobó el head `0f15b5727dba6abd842d142d8e0081178e4e6b48`, con 183 pruebas aprobadas en cada CI. La campaña con el panel actualizado pasó los tres escenarios en una sola activación adicional autorizada. Registró +1 px horizontal con el clip amplio, dos pulsos elegibles consecutivos con cero movimientos inyectados dentro del clip estrecho y recuperación horizontal de −1 y +1 px a 30,003 s entre eventos, sin movimientos inyectados adicionales tras la liberación. Los dos intentos anteriores conservan el resultado histórico `INCONCLUSIVE`. [Evidencia del cierre](data/BLOCK_C_MJ06_CONFINEMENT_PASS.md) · [CI de push](https://github.com/ijchavez/moujig/actions/runs/48143909381) · [CI de pull request](https://github.com/ijchavez/moujig/actions/runs/48143920996)

El propietario verificó Escape en Stopped e hizo Start, Stop y Exit manuales. La campaña duró 208,747 s con un máximo observado de 163,770 s activos. Después de Stop se registraron 649 muestras estacionarias en 31,017 s en Stopped. Exit devolvió código 0. La lectura independiente posterior confirmó los límites originales del cursor, la topología, las resoluciones, el DPI y la política del puntero. [Trazas verificadas](data/block-c-mj06-confinement-pass/verification.json)

**Primera repetición del 8 de diciembre de 2026 · `INCONCLUSIVE`.** En esa activación, el observador corregido registró +1 px horizontal dentro del clip amplio y un pulso elegible sin eventos de movimiento inyectados dentro del clip estrecho. Después de esa ventana, el hook registró una pulsación del botón izquierdo sin marca de inyección y el fixture liberó el cursor. El segundo pulso estrecho y la recuperación de la cadencia quedaron sin observar en esa ejecución. [Evidencia de la repetición](data/BLOCK_C_MJ06_CONFINEMENT_REPEAT_EVIDENCE.md)

El propietario verificó Escape en Stopped e hizo Start, Stop y Exit manuales. La repetición ocupó 67,289 s activos y 133,440 s de campaña. Hubo 644 muestras estacionarias en 31,011 s en Stopped, y Exit devolvió código 0. Las lecturas finales coincidieron con los límites del cursor, la topología, las resoluciones, el DPI y la política del puntero iniciales. [Trazas verificadas](data/block-c-mj06-confinement-repeat/verification.json)

**8 de diciembre de 2026 · `INCONCLUSIVE`.** Se usó la única activación autorizada, con intervalo de 30 s y desplazamiento nominal de 2 px. En Stopped se verificaron aplicación y liberación por Escape, pérdida de foco, cierre, error y timeout local. El propietario confirmó Escape antes de Start. Con el clip amplio se midió +1 px horizontal y un evento inyectado. Con el clip estrecho, las lecturas y el hook corroboraron un pulso elegible sin eventos de movimiento inyectados. Un error del observador al registrar las dos coordenadas preventivas liberó el cursor antes del segundo pulso. La restauración se verificó por lectura. La recuperación de movimiento y su cadencia quedan pendientes.

La activación duró como máximo 95,580 s en una campaña de 165,870 s. El propietario hizo Stop manual. Hubo 645 muestras estacionarias en 31,018 s en Stopped y Exit manual con código 0. Coincidieron los límites originales del cursor, la topología, las resoluciones, el DPI y la política del puntero. Se corrigió localmente la expresión del observador y se redujo el ancho del clip futuro a 15 px. La corrección se comprobó fuera de campaña. El Release y el freeze R1.1 se verificaron contra su referencia. [Evidencia de la campaña](data/BLOCK_C_MJ06_CONFINEMENT_EVIDENCE.md) · [Trazas verificadas](data/block-c-mj06-confinement/verification.json)

**Estado al 8 de diciembre de 2026.** MJ-06 pasó para los puntos autorizados de la topología existente tras la recuperación física. MJ-07 conserva el `PASS` para la configuración evaluada y REV-24 conserva el `OWNER PASS`. KA-09 mantiene su `PASS` y KA-IDLE queda `DEFERRED` por disponibilidad del propietario hasta nueva autorización expresa. [Matriz de escenarios](../../testing/H03_NATIVE_HARDWARE_MATRIX.md) · [Recuperación de MJ-06](data/BLOCK_C_MJ06_RECOVERY_EVIDENCE.md)

**Estado al 4 de diciembre de 2026** `KA_09_PASS`. El dueño aprobó B.2 como requisito para continuar la validación nativa. El PASS original en AC y el PASS de recuperación en batería cierran KA-09 en el host S3 evaluado. La primera corrida en batería conserva su resultado inconcluso. H03.2c y los demás escenarios del Bloque C siguen pendientes. [Matriz de escenarios](../../testing/H03_NATIVE_HARDWARE_MATRIX.md) · [Evidencia de B.2](data/BLOCK_B2_EVIDENCE.md) · [Recuperación en batería](data/BLOCK_C_KA09_BATTERY_PASS.md)

## Inventario pendiente para aprobación

### H03.3 en la estación principal

**9 de diciembre de 2026 · `MJ06_TOPOLOGY_TRANSITION_OWNER_REVIEW_PASS`.** El propietario aprobó técnicamente `0e92d263137ade5c721a1e7b0790e22f4367feef` para el alcance funcional observado. Verificó las 19 entradas del ZIP contra el manifiesto SHA-256 y las trazas originales, además de las 183 pruebas aprobadas en cada CI. El alcance cubre un desplazamiento físico en la topología original y uno dentro de la nueva franja. El segundo evento en la topología nueva aporta evidencia de cadencia, con desplazamiento físico observado de 0 px. La carrera interna entre muestreo e inserción sigue sin medirse. [Evidencia de la transición](data/BLOCK_C_MJ06_TOPOLOGY_TRANSITION_REPEAT.md) · [Trazas originales](data/block-c-mj06-topology-transition-repeat/original-traces.zip) · [CI de push](https://github.com/ijchavez/moujig/actions/runs/48367445319) · [CI de pull request](https://github.com/ijchavez/moujig/actions/runs/48367458915)

En la repetición del 9 de diciembre se verificó +2 px horizontal en la integrada, se movió únicamente `DISPLAY5` 320 px a la izquierda mientras MouJig estaba en Running, y se midió −1 px en la franja nueva del Innoview inferior. Otro evento inyectado llegó 30,013 s después y dejó el puntero en las mismas coordenadas. La traza no registró eventos inyectados adicionales. El observador interpretó el delta cero como motivo para abortar y el guardián restauró los monitores antes de Stop. Los saltos de coordenadas asociados con la aplicación y la restauración quedaron registrados por separado. Se observó un máximo de 375,169 ms entre muestras durante la aplicación y estabilización. [Trazas verificadas](data/block-c-mj06-topology-transition-repeat/verification.json)

El propietario hizo Stop y Exit manuales. Se registraron 660 muestras estacionarias en 31,010 s en Stopped. Exit devolvió código 0. El tiempo conservador activo fue de 156,865 s en una campaña de 202,550 s. Una lectura independiente confirmó los límites del cursor, los modos de los monitores, el DPI y la política del puntero originales. La recuperación anticipada quedó verificada. La secuencia nominal de restauración después de Exit quedó fuera de lo observado. El primer intento conserva su `INCONCLUSIVE` histórico por el filtro inicial de foco. [Cierre funcional](data/BLOCK_C_MJ06_TOPOLOGY_TRANSITION_REPEAT.md) · [Primer intento](data/BLOCK_C_MJ06_TOPOLOGY_TRANSITION_ATTEMPT.md)

Restore, build Release, formato y las 183 pruebas locales pasaron con .NET SDK 10.0.404 después de la repetición. Los nombres de las pruebas y el freeze R1.1 coincidieron con la referencia.

#### KA-10 Lock · Preparación y corrida en la consola física

El preflight registró WTS en la sesión 8 con una cuenta estándar, cotejó los 11 hashes del Release aislado e inició el watchdog independiente. En un ensayo con un proceso descartable, el watchdog verificó PID, sesión, hora de creación y ruta, y observó salida por código 0. El lector elevado ejecutó `powercfg /requests` con código 0 y registró cero solicitudes propias antes de abrir la aplicación. Se corrigió la lectura preliminar de temporizadores para distinguir los índices actuales de los valores posibles que imprime Windows. La lectura final registró alimentación AC, suspensión en 0/600 s y pantalla en 0/180 s para AC/DC. [Preflight registrado](data/block-e-ka10-lock-preflight/preflight.json) · [Procedimiento autorizado](data/BLOCK_E_KA10_LOCK_PLAN.md)

La preparación consumió cero activaciones. En esa revisión pasaron build Release sin advertencias ni errores, validador TRX, formato y las 183 pruebas locales con los mismos nombres de referencia. La restauración de paquetes usó la caché local. La comparación con el merge de referencia de R1.1 dio cero cambios en código de producción, pruebas y diseño.

**Corrida autorizada · `INCONCLUSIVE` antes de Start.** El propietario confirmó trabajo guardado y desbloqueo local, y aprobó `8809748edadfcc82e4ade9f17ada096d4b1b42fe`. Los observadores se verificaron antes de abrir el Release aislado. El observador de la ventana aceptó por error identificadores con valor cero y falló al consultar la interfaz a los 0,705 s del lanzamiento. Emitió el aviso de recuperación antes de habilitar Start. Se registró un solo lanzamiento, cero avisos de Start y cero transiciones WTS de Lock o Unlock. [Evidencia del intento](data/BLOCK_E_KA10_LOCK_ATTEMPT.md)

El watchdog confirmó la salida del mismo PID 22576 con código 0 a los 32,907 s, sin terminación forzada. Las 38 consultas iniciales registraron cero solicitudes propias. La última terminó 20,696 s antes de Exit. Una consulta completa posterior volvió a registrar cero solicitudes propias. Los lectores cerraron, el inventario de procesos quedó vacío y la configuración original coincidió. La corrección local del observador pasó con controles de prueba ocultos. [Trazas y verificación](data/block-e-ka10-lock-attempt/verification.json)

Después del intento, la verificación local con SDK 10.0.404 pasó restore desde caché, build Release sin advertencias ni errores, formato y las 183 pruebas con cero fallos y omisiones. El validador TRX y la comparación de nombres confirmaron la misma suite. La comparación del código de producción, las pruebas y el diseño con la referencia R1.1 dio cero cambios.

**Repetición autorizada · `PASS` · `KA10_LOCK_READY_FOR_OWNER_REVIEW`.** El propietario hizo un único Start de Keep Awake con retención de pantalla desactivada. La lectura anterior a Win + L verificó SYSTEM propio con el motivo esperado y DISPLAY ausente. WTS registró Lock y Unlock en la sesión física 8 con 28,662 s de intervalo. Las 39 consultas completas dentro del bloqueo encontraron SYSTEM propio y cero DISPLAY. Al volver, el PID 49112 seguía en Running a los 3,634 ms de la notificación y la primera consulta de energía terminó a los 0,330 s con SYSTEM propio y DISPLAY ausente. Ambos registros precedieron al aviso de Stop. [Evidencia de la repetición](data/BLOCK_E_KA10_LOCK_REPEAT.md)

Stop manual completó dentro de 39,154 s desde el límite conservador de Start. El mismo PID quedó en Stopped durante 30,705 s con 42 consultas completas sin solicitudes propias. Exit manual devolvió código 0. La consulta posterior a Exit confirmó cero solicitudes propias y se verificó el cierre del Release, el watchdog y el lector. El plan de energía, los temporizadores, las preferencias y el registro de inicio coincidieron con la lectura inicial. El lector cerró a los 108,808 s del registro de lanzamiento. El primer intento conserva su resultado histórico. [Datos y verificación](data/block-e-ka10-lock-repeat/verification.json)

La verificación local posterior a la repetición pasó con SDK 10.0.404. Restore usó la caché local. Build Release, formato, validador TRX y las 183 pruebas pasaron con los mismos nombres de referencia, cero fallos y cero omisiones. El código de producción, las pruebas y el diseño coinciden con el freeze R1.1.

**Aceptación del 9 de diciembre de 2026 · `KA10_LOCK_OWNER_REVIEW_PASS`.** El propietario aprobó técnicamente `290a29cb6f79e9db7b17616da6c7676eecb747b2` tras verificar de forma independiente las trazas originales, las 39 consultas completas durante Lock, las 42 consultas posteriores a Stop y las 183 pruebas aprobadas en cada una de las dos CI. La aceptación cierra la repetición observada. El primer intento conserva `INCONCLUSIVE` antes de Start. [Evidencia y aceptación](data/BLOCK_E_KA10_LOCK_REPEAT.md) · [Primer intento](data/BLOCK_E_KA10_LOCK_ATTEMPT.md)

#### KA-10 Explicit Sleep · Preparación autorizada

El procedimiento propone una activación, una orden Sleep desde el menú de Windows y un despertar manual. Antes de Start requiere verificar los observadores y todos los HWND. Antes de Sleep requiere una lectura en Running con SYSTEM propio y DISPLAY ausente y un registro guardado en disco local. Al volver exige correlacionar los eventos de Windows, registrar enseguida el mismo PID y sus solicitudes, hacer Stop manual si sigue en Running y observar al menos 30 s de liberación en Stopped con ese PID vivo antes de Exit normal. El presupuesto usa tiempo despierto para la observación y un cronómetro independiente para el despertar. El propietario puede recuperar la sesión desde la consola sin depender de Codex. [Procedimiento, presupuesto, criterios y recuperación](data/BLOCK_E_KA10_EXPLICIT_SLEEP_PLAN.md)

La preparación confirmó S3 con `powercfg /a` y verificó la lectura de eventos históricos de entrada y reanudación en el registro System desde la consola del host. Una ventana descartable oculta verificó el registro de notificaciones, el avance del reloj en vigilia y las comprobaciones básicas de HWND.

El propietario aceptó el procedimiento y el presupuesto, confirmó el trabajo guardado y la recuperación local, y autorizó una activación y una suspensión explícita con despertar manual. El preflight cotejó los 11 hashes del Release en un directorio local fuera de OneDrive. Windows devolvió «El usuario ha cancelado la operación» al solicitar la primera elevación del lector de solo lectura. Ese preflight quedó `BLOCKED` antes del lanzamiento, con cero activaciones y cero órdenes de suspensión. [Evidencia de preflight](data/BLOCK_E_KA10_EXPLICIT_SLEEP_PREFLIGHT.md)

**10 de diciembre de 2026 · Primer intento nativo `INCONCLUSIVE`.** El propietario aceptó el nuevo aviso de UAC. Se verificaron el lector y los HWND antes de Start. El propietario informó que MouJig quedó detrás de otra ventana y que no vio el panel separado. El primer Running se observó a los 40,657 s en vigilia de la señal de Start, una vez vencido el margen. Hubo una activación y cero avisos de Sleep. El mismo PID volvió a Stopped tras Stop manual, con 42 lecturas sin solicitudes propias durante 30,034 s y Exit normal con código 0. [Primer intento y recuperación](data/BLOCK_E_KA10_EXPLICIT_SLEEP_ATTEMPT.md)

**10 de diciembre de 2026 · Repetición autorizada `PASS` · `KA10_EXPLICIT_SLEEP_READY_FOR_OWNER_REVIEW`.** Se corrigió el lanzamiento del panel de diagnóstico y se agregó una confirmación local de que el propietario veía ambas ventanas antes de habilitar Start. Con Keep Awake en Running y la retención de pantalla desactivada, se guardó en disco la evidencia de SYSTEM propio y DISPLAY ausente. Windows aceptó la orden de suspensión explícita. Los eventos de S3 y las marcas del registro Power-Troubleshooter corroboraron 29,272 s entre suspensión y reanudación. El propietario confirmó el despertar manual a los 20–30 s y el desbloqueo. El registro de ajuste de hora explica el salto de +23,088 s al volver. [Evidencia de la repetición](data/BLOCK_E_KA10_EXPLICIT_SLEEP_REPEAT.md)

El PID 35084 seguía en Running al regresar. La primera lectura de estado terminó a los 1,272 s en vigilia y la de energía a los 1,699 s, con SYSTEM propio y DISPLAY ausente antes de Stop. El Stop manual llegó a Stopped dentro de 68,001 s en vigilia desde el aviso de Start. Con el mismo PID vivo hubo 43 lecturas sin solicitudes propias durante 30,461 s. Exit normal devolvió 0 y la lectura final confirmó cero solicitudes propias. La corrida cerró en 226,527 s de reloj y la configuración original coincidió. [Verificación de la repetición](data/block-e-ka10-explicit-sleep-repeat/verification.json) · [Eventos de Windows](data/block-e-ka10-explicit-sleep-repeat/windows-events.json)

La verificación local usó el SDK 10.0.404. Restore y build Release pasaron en un solo nodo con `NU1900`. La auditoría de vulnerabilidades quedó incompleta por indisponibilidad de la fuente y se conservó la advertencia de NuGet Audit. La sesión restringida bloqueó el IPC de ocho pruebas y el acceso al canal de formato. En la consola estándar de Windows pasaron las 183 pruebas, el validador TRX y el control de formato. Estos resultados son locales. La comparación con el baseline autorizado de H03.3 confirmó el freeze R1.1 en código, pruebas y diseño. Se incorporaron los requisitos de seguridad de distribución a H04 y H05 como trabajo documental de planificación. [Roadmap](../../architecture/ROADMAP.md)

Para la repetición del 10 de diciembre se volvieron a verificar localmente las 183 pruebas con cero fallos y cero omisiones, el validador TRX, los enlaces y el diff del freeze. El verificador de formato devolvió código 0 con una advertencia de carga del espacio de trabajo.

| Orden | Escenario | Intervención local, cambio temporal e impacto | Evidencia de cierre |
| --- | --- | --- | --- |
| 1 | KA-IDLE | En AC, temporizador de suspensión AC temporal de 120 s y hasta dos despertares locales. Reservar 15 min sin uso de la estación, con un máximo propuesto de 210 s activos. | Comparar A en Stopped, B en Running y C tras liberar SYSTEM. Confirmar suspensión S3 automática en A y C, vigilia en B y restauración del plan y los temporizadores verificada por lectura. [Procedimiento](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#ka-idle--automatic-s3-sleep) |
| 2 | KA-10 Lock | `KA10_LOCK_OWNER_REVIEW_PASS` para la repetición, con 28,662 s de bloqueo y 39,154 s activos como máximo observado. El primer intento conserva `INCONCLUSIVE` antes de Start. | WTS correlacionó Lock y Unlock en la misma sesión. El mismo PID pasó de Running a más de 30 s en Stopped con cero solicitudes propias y a Exit 0. [Evidencia y aceptación](data/BLOCK_E_KA10_LOCK_REPEAT.md) · [Procedimiento](data/BLOCK_E_KA10_LOCK_PLAN.md) |
| 3 | KA-10 Explicit Sleep | `KA10_EXPLICIT_SLEEP_READY_FOR_OWNER_REVIEW` en la repetición autorizada. Se conservan el preflight bloqueado y el primer intento `INCONCLUSIVE`. | Windows registró la suspensión S3 y la reanudación. Se verificaron el mismo PID al regreso, la lectura de energía antes de Stop, 30,461 s de liberación, Exit normal y cero solicitudes propias al cierre. [Repetición](data/BLOCK_E_KA10_EXPLICIT_SLEEP_REPEAT.md) · [Preflight](data/BLOCK_E_KA10_EXPLICIT_SLEEP_PREFLIGHT.md) · [Primer intento](data/BLOCK_E_KA10_EXPLICIT_SLEEP_ATTEMPT.md) |
| 4 | KA-10 Shutdown | Guardar el trabajo, apagar y volver a encender en forma local. La estación y el control remoto quedan indisponibles hasta el arranque y el retorno del propietario. | Guardar evidencia antes del apagado y correlacionar los eventos al volver. Verificar que el proceso anterior terminó y que el inventario posarranque está libre de solicitudes propias. [Procedimiento](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#ka-10--shutdown) |

La repetición de Explicit Sleep queda lista para revisión del propietario. KA-IDLE y Shutdown conservan sus autorizaciones específicas pendientes.

### Campaña D.2 vinculada con H04

Los cinco casos se trasladan a un laboratorio separado antes de aprobar la release 1.0.0. Hoy siguen `BLOCKED` a la espera de un entorno apto y de autorización de ejecución.

| Caso | Requisito pendiente |
| --- | --- |
| SEC-01b · Cross-account isolation | Dos identidades estándar de prueba ya disponibles, con perfiles independientes y Restore de control en cada cuenta. |
| SEC-01b · Cross-session isolation | Dos sesiones interactivas simultáneas bajo la misma identidad de prueba, observables por separado. |
| SEC-01b · Remote IPC restriction | Dos nodos de laboratorio, transporte existente verificable y un Restore local de control. La evidencia debe alcanzar el límite remoto que se evalúa. |
| SEC-04a · Offline Release | Entorno Windows aislado con el candidato de H04, el runtime si corresponde y observación atribuible al proceso. |
| STARTUP · Effective Windows sign-in startup | Identidad persistente de laboratorio con LocalAppData real. Requiere cambio temporal de preferencias y de la entrada propia de HKCU, cierre e inicio de sesión o reinicio, observación del arranque por Explorer y restauración verificada. |

SEC-01b, SEC-04a y STARTUP permanecen abiertos hasta contar con evidencia de ejecución suficiente o una disposición explícita del propietario. Las revisiones estáticas, las pruebas con dobles y el inventario de capacidades conservan su valor como evidencia parcial. El plan usa recursos de laboratorio existentes y preserva las cuentas, servicios y conectividad de la estación principal. La instalación de hipervisores, la creación de cuentas y la contratación de infraestructura quedan fuera del alcance autorizado. [Preparación de D.2](data/BLOCK_D2_PREPARATION.md) · [Roadmap](../../architecture/ROADMAP.md) · [Registro de riesgos](../../testing/H03_RISK_REGISTER.md)

### Campañas de H03.4

H03.4 conserva seis repeticiones válidas de perfilado pendientes, dos de PERF-03, dos de PERF-04 y dos de PERF-06. H03.2c sigue abierto hasta completar la campaña corta o contar con revisión explícita del propietario. Los soak tests de 8 y 24 horas se programan por separado. [Matriz de rendimiento](../../testing/PERFORMANCE_RESOURCE_MATRIX.md) · [Roadmap](../../architecture/ROADMAP.md)

### Verificación local de la replanificación del 8 de diciembre

Con el SDK 10.0.404 pasaron restore y build Release con MSBuild en un solo nodo. El build registró cero errores y cero advertencias. En la primera pasada, el entorno restringido registró ocho fallos de IPC y denegó la conexión del verificador de formato a su canalización local. La repetición en la consola estándar de Windows registró 183 pruebas aprobadas, cero fallos, cero omisiones, TRX válido y formato sin cambios. Pasaron la revisión de enlaces locales y `git diff --check`. Se conservaron las trazas históricas y el diff se limita a Markdown. Estas comprobaciones son locales y se registran aparte de ambas CI y de la validación de hardware.

## Bloque C · MJ-06, MJ-07 y REV-24

El propietario registró una revisión técnica favorable de `0c1cedfa9ae85ff427a2db4e63715d4ad7226c9d` y verificó las 183 pruebas de ambas CI. Ratificó MJ-07 como `PASS` para la configuración evaluada, REV-24 como `OWNER PASS`, MJ-06 como `INCONCLUSIVE` con cobertura física parcial, KA-09 como `PASS` y KA-IDLE como `DEFERRED`. La autorización siguiente se limita a los puntos pendientes de MJ-06 sobre la topología existente. [CI de push](https://github.com/ijchavez/moujig/actions/runs/48093233631) · [CI de pull request](https://github.com/ijchavez/moujig/actions/runs/48093244335)

El propietario adelantó la prueba física y difirió KA-IDLE. Se cotejaron los 11 hashes del Release aislado y se usó un perfil nuevo en la consola física como usuario estándar. En la primera preparación el observador aceptó un identificador de ventana vacío. El propietario cerró ese proceso en Stopped y se corrigió la lectura para la segunda preparación, conservando el reloj original. Se consumió **una activación**, a 30 s y 2 px nominales. La campaña duró **630,555 s** y la actividad conservadora fue de **373,323 s**. La topología, las resoluciones, los DPI efectivos y la configuración del puntero coincidieron antes y después. [Resumen y trazas](data/BLOCK_C_PHYSICAL_EVIDENCE.md)

| Escenario | Resultado | Alcance observado |
| --- | --- | --- |
| MJ-06 · Multimonitor | INCONCLUSIVE | Desplazamiento horizontal dentro de ambos monitores izquierdos con X negativa y hacia el interior desde la esquina superior derecha del principal. Quedaron pendientes el interior del principal, el borde exterior fuera de la esquina, ambos límites compartidos y el borde junto al hueco. |
| MJ-07 · DPI y puntero | PASS acotado | A 96 DPI se midieron deltas físicos horizontales de `+2`, `0`, `0` y `+1 px`. A 120 DPI se midió `−1 px` en la esquina. El delta vertical fue cero. Las posiciones y direcciones difirieron, por lo que la comparación no aísla el efecto del DPI. |
| REV-24 · Start desde la bandeja | OWNER PASS | El propietario confirmó el comando **Start session** del menú de la bandeja. La traza correlacionó el clic manual con un menú del mismo proceso, la ventana principal oculta y `+2 px` físicos en un interior. Tras Stop manual hubo 397 muestras quietas en Stopped durante **30,993 s**. Exit manual devolvió código 0. |

La cadencia de las indicaciones dejó poco tiempo para fijar el puntero en varios límites. Se conservaron las lecturas y los eventos de entrada por separado para distinguir desplazamiento físico, intentos inyectados sin desplazamiento y reposicionamiento manual. La campaña terminó con un solo Start. Confinamiento y cambios de topología, DPI o puntero quedan fuera del resultado. [Datos verificables](data/block-c-physical-run/verification.json) · [Registro de riesgos](../../testing/H03_RISK_REGISTER.md)

Con el SDK 10.0.404 pasaron restore, build Release con cero advertencias o errores, y las 183 pruebas con cero fallos u omisiones. Pasaron el validador TRX, la comparación exacta de los 183 nombres con H03.2, el control de formato y la revisión del diff. El código de producto, las pruebas, el workflow y los documentos del freeze R1.1 coinciden con el baseline verificado. La evidencia de hardware y las ejecuciones de CI tienen sus propios registros. [Draft PR #14](https://github.com/ijchavez/moujig/pull/14)

## Bloque C · Preparación de la recuperación de MJ-06

La lectura física confirmó las cinco referencias sobre la topología observada y los 11 hashes del mismo Release aislado. El observador preparado exige ventanas válidas, entrada en la región objetivo e inactividad antes de medir un pulso. Se verificaron cinco casos de clasificación sin mover el puntero. Cuando se publicó la preparación, la recuperación esperaba la participación del propietario y seguían disponibles el reloj de campaña y la activación. Las 183 pruebas locales, sus nombres de referencia, el build Release, el formato y el freeze R1.1 volvieron a verificarse. [Preparación de MJ-06](data/BLOCK_C_MJ06_RECOVERY_PREFLIGHT.md)

## Bloque C · Resultado de la recuperación de MJ-06

**PASS para la topología existente y los cinco puntos autorizados.** El propietario ejecutó un Start manual desde la ventana principal. El panel esperó la posición y la inactividad antes de observar cada pulso elegible. La única activación duró **366,288 s** conservadores en una campaña de **427,935 s**. Tras Stop manual se confirmaron 393 muestras quietas durante **31,014 s** en Stopped. Exit manual devolvió código 0. Topología, resolución, DPI y puntero coincidieron antes y después. [Evidencia de recuperación](data/BLOCK_C_MJ06_RECOVERY_EVIDENCE.md)

| Punto | Resultado físico |
| --- | --- |
| Interior del principal | `(1368, 760)` → `(1369, 760)`, `+1 px` horizontal. |
| Borde derecho del principal | `(2559, 725)` → `(2557, 725)`, `−2 px` hacia adentro. |
| Unión vertical | `(1, 404)` → `(2, 404)`, `+1 px`, del lado del principal. |
| Unión horizontal izquierda | `(−1035, 798)` → `(−1036, 798)`, `−1 px`, del lado del monitor inferior izquierdo. |
| Borde junto al hueco | `(−1, −141)` → `(−2, −141)`, `−1 px` hacia adentro. |

El borde derecho y el borde junto al hueco registraron primero un evento inyectado sin desplazamiento físico. Los cruces durante el ajuste manual en el hueco quedaron fuera de las mediciones válidas. El resultado original de MJ-06 se conserva como `INCONCLUSIVE` histórico. Confinamiento y transición de topología siguen pendientes de autorización. [Trazas y clasificación](data/block-c-mj06-recovery/verification.json)

## Bloque D.1 · Instancia única y Restore

El propietario registró revisión técnica favorable de `4d8a38d7288257b057bf97db63c6cc7c4d17ef14` con 183 pruebas verificadas en ambas CI. Aceptó MJ-06 para la topología y los puntos evaluados, MJ-07 para la configuración actual, REV-24 como `OWNER PASS`, KA-09 como `PASS` y B.2 como `PASS` funcional. KA-IDLE sigue diferido y el confinamiento y los cambios de topología requieren autorización específica. [CI de push](https://github.com/ijchavez/moujig/actions/runs/48103714912) · [CI de pull request](https://github.com/ijchavez/moujig/actions/runs/48103730449)

El Release aislado conservó los 11 hashes y ejecutó todos los procesos de D.1 con el token estándar de la misma cuenta en la consola física. La instancia `23532` comenzó en Stopped, se ocultó a bandeja y dos lanzamientos legítimos restauraron el mismo PID y HWND. Los secundarios devolvieron 0 y las opciones aisladas del primario se conservaron. Settings abrió y cerró correctamente. La salida normal también devolvió 0. Las lecturas válidas de estado mostraron Stopped durante la serie y no se envió ningún comando de activación. [Trazas de D.1](data/BLOCK_D1_EVIDENCE.md)

En seis rondas con 18 lanzamientos secundarios hubo **15 Restore confirmados** y **tres avisos esperados con código 1**. Las rondas 1–3 mostraron solapamiento entre clientes vivos y el cierre observado del primario. Los avisos aparecieron a los **374,3 ms**, **439,1 ms** y **363,9 ms** desde el lanzamiento. Las rondas 4–6 quedaron inconclusas para solapamiento porque sus nueve secundarios terminaron antes de que el cierre deshabilitara Start. Después de los avisos se abrió el nuevo primario `24356`, se confirmó otro Restore legítimo y todos los procesos salieron. La serie terminó sin defectos productivos confirmados. La medición cubre procesos y ventanas, con 15 lecturas de UI vacías, cuatro marcas de salida del sistema operativo ausentes y observaciones monotónicas de salida disponibles. La captura carece de marcas para los mensajes individuales de la canalización. El foco de teclado quedó sujeto a Windows. Los plazos de ADR-010 siguieron activos en el Release. [Verificación y límites de la medición](data/block-d1/verification.json)

El observador inicial requirió corregir la consulta del token, la identificación del botón del aviso y el manejo de lecturas vacías durante Restore. La lectura nativa de la casilla de minimización tampoco reflejó su estado marcado. La verificación de preferencias se apoyó en los hashes, las selecciones observadas y el comportamiento real de ocultar y restaurar. Los intentos parciales se preservaron. En la entrega original de D.1 pasaron restore, build Release, formato y las 183 pruebas locales, con nombres idénticos a la referencia y freeze R1.1 verificado. [Intentos del observador](data/block-d1/observer-attempts.json) · [Evidencia de D.1](data/BLOCK_D1_EVIDENCE.md)

## Bloque B.2 · Cierre funcional aprobado

El dueño aprobó técnicamente el `PASS` funcional publicado en `d353573ed38a08f4bd998f13953fca60fb299878` tras verificar por su cuenta los datos crudos y ambas CI. El Release aislado adquirió `SYSTEM` en Running y `DISPLAY` propio estuvo ausente durante toda la observación. Después del Stop manual, las 493 muestras mostraron Stopped y las 42 consultas posteriores registraron cero solicitudes propias mientras el mismo PID 25624 seguía vivo durante 31,548 s. El dueño ejecutó Exit manualmente, con código de salida 0 y sin terminaciones forzadas. La primera consulta tras la salida también registró cero solicitudes propias. [Informe de B.2](data/BLOCK_B2_EVIDENCE.md) · [Resumen verificable](data/block-b2/verification.json)

REL-02a queda mitigado por evidencia funcional y continúa bajo seguimiento de recurrencia en las próximas corridas autorizadas de Keep Awake. PERF-06-2 conserva su `FAIL` histórico con causa sin confirmar. PERF-06 sigue `INCONCLUSIVE` y conserva una corrida de perfilado válida de las tres previstas. [Registro de riesgos](../../testing/H03_RISK_REGISTER.md) · [Matriz de rendimiento](../../testing/PERFORMANCE_RESOURCE_MATRIX.md)

## Replanificación y Bloque C

La aprobación de B.2 sustituye el requisito anterior de dos corridas PERF-06 válidas de B.1. H03.4 recibe dos repeticiones válidas por escenario para PERF-03, PERF-04 y PERF-06 en una campaña corta propia, separada de los soak tests de 8 y 24 horas. H03.2c sigue abierto hasta completar o revisar explícitamente las seis repeticiones. La única activación de B.2 constituye la evidencia funcional aprobada. El trabajo del controlador de perfilado queda diferido a la campaña de H03.4. [Hoja de ruta](../../architecture/ROADMAP.md) · [Protocolo](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#b2-functional-closure-and-remaining-profiling)

1. **KA-09 primero.** El dueño autorizó una corrida de Keep Awake en AC y otra en batería, con la retención de pantalla apagada y el mismo plan y temporizadores de Windows. El presupuesto fue de 12 min totales, hasta 30 s activos por corrida y 60 s activos acumulados, con Stop manual a más tardar a los 20 s. También autorizó el lector elevado de solo lectura y realizó la desconexión y reconexión del cargador. Las dos activaciones se consumieron. [Procedimiento y presupuesto](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#ka-09--ac-and-battery) · [Resultado](data/BLOCK_C_KA09_EVIDENCE.md)
2. **KA-IDLE.** En AC, observar suspensión S3 en Stopped, permanencia en Running con `SYSTEM` y vuelta a suspensión después de Stop. Proponer un temporizador AC temporal de 120 s y hasta 180 s de observación por control. La activación, el cambio de temporizador, la suspensión automática y hasta dos reanudaciones manuales requieren autorización aparte. Registrar y verificar la restauración del valor original. [Procedimiento KA-IDLE](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#ka-idle--automatic-s3-sleep)
3. **MJ-06, MJ-07 y REV-24.** Agrupar una sesión desde la bandeja en la topología y configuración del puntero actuales. Usar el mismo registro pasivo de coordenadas físicas para la procedencia del comando, interiores, límites y comparación a 96 y 120 DPI. Requiere autorización propia para una activación de Mouse Jiggler. Confinamiento y cambios de topología, DPI o puntero llevan autorización y restauración específicas. [Procedimiento físico](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#mj-06-mj-07-and-rev-24--physical-mouse-jiggler)

El freeze R1.1 sigue vigente y la revisión continúa en la Draft PR #14. KA-IDLE, las pruebas físicas de Mouse Jiggler, los bloques D y E y los soak tests quedan pendientes. [Draft PR #14](https://github.com/ijchavez/moujig/pull/14)

## Bloque C · Resultado de KA-09

**AC PASS.** Como usuario estándar y con Keep display on apagado, MouJig adquirió `SYSTEM` en Running con `DISPLAY` ausente. El Stop manual quedó confirmado en 15,899 s activos conservadores. El mismo PID permaneció vivo en Stopped durante 31,525 s, con 487 muestras de estado y 41 consultas sin solicitudes propias. El dueño confirmó Exit manual con código 0. El observador agotó una espera auxiliar de Exit justo antes del cierre. Al reabrir el lector se confirmó cero solicitudes propias después de Exit y antes de desconectar AC. La revisión conservó el reloj y el cargo activo originales. [Evidencia AC](data/BLOCK_C_KA09_EVIDENCE.md#ac-close-review)

**Batería INCONCLUSIVE.** Windows confirmó batería y el lector confirmó ausencia de solicitudes propias antes del arranque. Start ocurrió antes del aviso del observador. Durante Running se observó `SYSTEM` con `DISPLAY` ausente. El dueño confirmó que cerró con X y eligió Stop and Exit. Se observó Stopping, código de salida 0 y cero solicitudes propias después de Exit. Quedaron sin verificar el Stop manual separado y la liberación en Stopped con el mismo PID vivo. La corrida consumió 13,588 s activos conservadores y agotó la activación autorizada para batería. [Evidencia de batería](data/BLOCK_C_KA09_EVIDENCE.md#battery-and-restoration)

**Cierre del host.** La campaña duró 262,359 s y acumuló 29,488 s activos conservadores. Quedaron confirmados AC, el plan Equilibrado, los cuatro temporizadores originales y cero solicitudes propias. Ambos procesos salieron normalmente y el lector terminó. REL-02a conserva el seguimiento de recurrencia. KA-IDLE queda pendiente como comprobación de suspensión automática. [Resumen verificable](data/block-c-ka09/verification.json)

## Bloque C · Preflight de recuperación en batería

**BLOCKED.** El dueño aprobó la evidencia de `ea950fb81ca5b6959ba0305a016efad6d452a776` y autorizó una activación adicional exclusivamente en batería. Se cotejaron los 11 hashes del Release y se preparó el perfil aislado con Keep Awake y retención de pantalla apagada. El lector elevado quedó pendiente del aviso de Windows hasta que ya faltaba tiempo para completar la observación. Windows informó que se canceló el arranque del lector. MouJig permaneció cerrado y el cargador siguió conectado. La activación autorizada quedó sin consumir.

El cierre a los 292,422 s confirmó AC, 78% de batería, el plan Equilibrado, los cuatro temporizadores originales y ningún proceso MouJig ni aviso UAC. El inventario de solicitudes de energía quedó sin lectura porque el lector no arrancó. KA-09 conserva el PASS de AC y el `INCONCLUSIVE` histórico de batería. [Preflight y resultados](data/BLOCK_C_KA09_BATTERY_RECOVERY.md)

## Bloque C · Resultado de la recuperación en batería

**PASS funcional.** El dueño retomó la única activación disponible. El lector elevado de solo lectura confirmó cero solicitudes propias antes de habilitar Start. Windows confirmó batería al 78% y el plan original. MouJig arrancó como usuario estándar con retención de pantalla apagada. Se registraron 23 consultas con `SYSTEM` en Running y ausencia de `DISPLAY` durante la corrida.

El Stop manual independiente quedó confirmado en **17,599 s activos conservadores**. Las **1.035 muestras** mostraron Stopped y las **94 consultas** registraron cero solicitudes propias mientras el mismo PID permanecía vivo durante **71,965 s**. Exit manual devolvió código 0 y la primera consulta posterior, a los 0,559 s, también quedó limpia. La campaña duró **249,900 s**. Se confirmó AC, los cuatro temporizadores y el plan originales, cero solicitudes propias y ausencia de procesos residuales. [Evidencia de recuperación](data/BLOCK_C_KA09_BATTERY_PASS.md)

KA-09 queda cerrado para el host S3 evaluado junto con el PASS original en AC. Se conserva el `INCONCLUSIVE` de la primera corrida en batería. REL-02a sigue mitigado con seguimiento de recurrencia. KA-IDLE sigue pendiente para comprobar la suspensión automática. [Registro de riesgos](../../testing/H03_RISK_REGISTER.md)

## Verificación local del cierre funcional

Con el SDK 10.0.404, el restore y el build Release pasaron con salidas aisladas. El build registró cero errores y cero advertencias. Las 183 pruebas pasaron en la consola estándar de Windows, con cero fallos y cero omisiones. El validador TRX y la comparación exacta de los 183 nombres con H03.2 pasaron, al igual que la verificación de formato. En el entorno restringido, ocho pruebas de IPC fallaron y el verificador de formato no pudo conectarse a su canalización local. La repetición en consola estándar resolvió ambos fallos. La validación local corresponde a este cambio documental. La aprobación de CI y la evidencia física corresponden al SHA de B.2 citado arriba.

## Baseline y CI posmerge

El árbol se verificó en `178ae4428d2c3b97acd8d1e16073bcda7491a80e`, merge de PR #13. `main` avanzó por fast-forward desde `4c361679dc088427f5007612b4b4c9d507241538`. El trabajo de preflight quedó en `codex/mj-h03-3-native-windows-hardware-validation`. En GitHub Actions, el job posmerge del SHA autorizado registró 183 aprobadas, cero fallidas y cero omitidas. Las pruebas de hardware tienen su propia evidencia. [CI posmerge](https://github.com/ijchavez/moujig/actions/runs/47181249447)

## Calidad local

| Control | Resultado observado |
| --- | --- |
| SDK y restore | SDK 10.0.404. Restore de la solución en un directorio de artefactos aislado, con 0 errores y 0 advertencias. El análisis de dependencias de prueba consultó NuGet. |
| Build Release x64 | 0 errores y 0 advertencias. La cabecera PE del apphost de producción indica AMD64. Se cotejaron los 11 archivos de la copia Release con la salida compilada. |
| Suite y TRX | 183 aprobadas, 0 fallidas y 0 omitidas. Pasó `scripts/Test-TrxResult.ps1`. Coincidieron los 183 nombres del TRX final de H03.2, incluidos los casos parametrizados. |
| Formato | `dotnet format MouJig.slnx --verify-no-changes --no-restore`, con la ruta de artefactos aislada. 0 de 68 archivos con cambios de formato. |
| Dependencias productivas | 0 paquetes NuGet externos en los assets evaluados de los cuatro proyectos productivos. |
| Interop | 19 declaraciones nativas en Infrastructure.Windows. Pasaron las pruebas de allowlist del ensamblado y los límites de las capas. |
| ICO y Brand Kit | 11 ICO byte a byte contra el SHA autorizado. Coincidió el SHA-256 aprobado del ZIP, pasó su CRC y coincidieron las 125 entradas del manifiesto. |
| Documentación y diff | Enlaces locales y anclas revisados en los documentos de la entrega. `git diff --check` sin hallazgos. |

Se conservaron el TRX original en `TestResults/mj-h03-3/preflight/moujig.trx` y los binarios en `artifacts/mj-h03-3/release-copy`, ambos locales al checkout. La evidencia publicable conserva los datos técnicos sin el nombre ni la ruta de la cuenta. [Observaciones y hashes](data/preflight.json)

## Configuración observada en Windows

| Área | Observación del 3 de diciembre |
| --- | --- |
| Windows y runtime | Windows 11 Home 26H2, build 26300.10075, x64. SDK 10.0.404 y runtimes .NET y Windows Desktop 10.0.15 para el Release. |
| Sesión y privilegios | Sesión 3 interactiva, igual a la consola activa de Windows. Token de integridad media, sin elevación, y sesión local. |
| Hardware | Intel Core i9-14900HX, 24 núcleos, 32 procesadores lógicos y 68.413.153.280 bytes de RAM. |
| Energía | AC, una batería, 78% por CIM y 79% por WinForms. Plan Equilibrado. Pantalla 0 s en AC y 180 s en batería. Suspensión 0 s en AC y 600 s en batería. |
| Estados de suspensión | S3, hibernación e inicio rápido disponibles. Modern Standby no está disponible en este host. |
| Solicitudes activas | `powercfg /requests` devolvió acceso denegado con el token estándar. Falta una consola diagnóstica autorizada con acceso de lectura para observar solicitudes ajenas y las propias del Release. |
| Puntero | Velocidad 10, aceleración activa con `MouseSpeed=1` y umbrales 6 y 10. |
| Preferencias propias | No se encontró `settings.json` en el LocalAppData real ni la entrada propia `MouJig` en HKCU Run antes o después del preflight. El perfil aislado comenzó con startup y atajo global apagados por defecto. |
| Entornos alternativos | Una sesión local de Explorer observada. No se encontraron los ejecutables de Windows Sandbox ni del servicio host completo de Hyper-V. Quedaron sin confirmar una VM existente, una segunda identidad autorizada y un entorno remoto u offline de prueba. |

| Monitor | Origen físico X, Y | Resolución | DPI efectivo |
| --- | --- | --- | --- |
| Principal | 0, 0 | 2560 × 1600 | 120, 125% |
| Secundario | −1920, 795 | 1920 × 1080 | 96, 100% |
| Secundario | −1920, −285 | 1920 × 1080 | 96, 100% |

## Arranque aislado en Stopped y estado posterior

Se ejecutó una sola copia Release con `LOCALAPPDATA` vacío y limitado al proceso. UI Automation confirmó Stopped y Start session habilitado en el PID 23348, en la sesión 3 a 96 DPI. El cierre ordinario devolvió código 0. La lectura posterior confirmó cero procesos MouJig y verificó el mismo plan, temporizadores, alimentación y configuración del puntero. El perfil aislado quedó sin `settings.json`. [Evidencia del smoke](data/preflight.json)

## Autorización y ejecución de Bloque B

En el Bloque B original se consumieron los 12 arranques autorizados. PERF-05 pasó. PERF-03, PERF-04, PERF-06 y REV-24 quedaron inconclusos. Los 12 procesos salieron con código 0 y la verificación final confirmó cero procesos y cero solicitudes propias. [Datos y registros de Bloque B](data/BLOCK_B_EVIDENCE.md)

El dueño aprobó el Bloque A sobre `c8e3f02e27e9114866fc8c3b482f2fec739bdf92` y autorizó 12 arranques en Bloque B, la observación física pasiva y un lector separado de `powercfg /requests` con elevación. Habilitó la terminación de emergencia sólo para el PID aislado tras verificar identidad, ruta y sesión, con interrupción de campaña si llegara a usarse. Se reutilizó la copia Release de Bloque A, con un LocalAppData por proceso. Mouse Jiggler usó 30 s y 2 px nominales. Keep Awake usó retención de pantalla apagada. Todos los procesos MouJig se ejecutaron con token estándar, en la sesión física 3 y a 120 DPI.

El ensayo del cutoff terminó un proceso desechable verificado a los 3,045 s en la modalidad acelerada, independientemente del recolector. El ensayo del Release en Stopped verificó visibilidad y salida ordinaria. En la campaña real se confirmó Running antes del calentamiento de 10 s y el muestreo previsto de 65 s. El respaldo local inició su último Stop a los 79,042 s. El mayor tiempo activo conservador fue 86,466 s, incluyendo el tiempo hasta la salida cuando no se observó Stopped. El acumulado conservador fue 811,391 s y la campaña duró 1.050,026 s, incluida la pausa para retomar las diez corridas restantes tras el primer intento. No hubo terminación forzada de MouJig. [Perfilado, cancelación y evidencia](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#b-production-profiling-and-rev-24) · [Relojes y autorización medida](data/block-b/campaign.json)

## Resultados nativos

| Escenario | Resultado | Evidencia |
| --- | --- | --- |
| PERF-03 Mouse Jiggler visible | INCONCLUSIVE | 1/3 corridas completas. Las dos primeras llegaron a Stopped a los 11,154 s y 1,739 s y cerraron con código 0. El dueño reportó haber seguido el aviso de Stop. No quedó un evento de aviso en esas dos corridas y la causa de la discrepancia quedó sin determinar. |
| PERF-04 Mouse Jiggler oculto | INCONCLUSIVE | 1/3 corridas completas. Las otras dos registraron la ventana visible en las 67 filas, incluida la inicial. Sus métricas quedaron en los datos crudos y fuera del resumen oculto. |
| PERF-05 Keep Awake visible | PASS | 3/3 corridas completas. Las tres confirmaron Stopped, controles recuperados y salida con código 0. `SYSTEM` apareció en Running y se liberó al detener. `DISPLAY` propio estuvo ausente. |
| PERF-06 Keep Awake oculto | INCONCLUSIVE | 1/3 corridas completas. La segunda registró visibilidad incompatible. La tercera completó el muestreo oculto y salió tras el flujo coordinado, con código 0 y sin confirmación de Stopped anterior a Exit. |
| PERF-06-2 · solicitud posterior a Stop | FAIL | El lector registró `SYSTEM` propio en tres lecturas completas entre Stopped y el pedido de Exit, con `DISPLAY` propio ausente. Una cuarta lectura aún lo mostró mientras se procesaba Exit. La primera muestra posterior a la salida ya no lo mostró. |
| REV-24 · movimiento iniciado desde bandeja | INCONCLUSIVE | La observación principal midió `+1 px` y `−1 px` horizontales a los 30,088 s y 60,101 s, sin delta vertical ni botones presionados. La ventana principal estaba en primer plano al iniciar. La observación complementaria entró 27,463 s después del inicio y tampoco estableció la procedencia del comando. |

En REV-24, tras usar el panel de prueba al inicio, el primer movimiento pasó de `(223, 113)` a `(224, 113)` y el segundo volvió a `(223, 113)`. El observador continuó 36,056 s luego de Stopped, con actividad manual posterior registrada. En la segunda captura se observó `+1 px` horizontal a los 30,042 s y se conservaron 31 s posteriores a Stop. La única repetición de Mouse Jiggler que conservó la visibilidad esperada no tenía observación de coordenadas. [Trazas del puntero](data/BLOCK_B_EVIDENCE.md)

En PERF-06-2, el PID 8684 mostró Stopped y controles editables. La ventana de 3 s entre Stop y la solicitud de Exit incluyó tres muestras `SYSTEM` del ejecutable aislado, con el motivo esperado. El estado de la sesión entre la primera confirmación de Stopped y Exit no se midió continuamente. La coincidencia temporal con el comando de respaldo local y la posibilidad de que hubiese otro comando de usuario quedaron como hipótesis para contrastar. El código espera `Clear` y cierre del handle antes del estado Stopped. La observación quedó abierta para reproducción controlada con un único operador de Stop, registro continuo del estado y consultas de energía mientras el PID sigue vivo. [Capturas de energía](data/block-b/power-requests.csv) · [Riesgo REL-02a](../../testing/H03_RISK_REGISTER.md)

La comprobación posterior registró el mismo plan, estado AC, temporizadores, coordenadas de WinForms y opciones del puntero que al inicio. El perfil personal y la entrada propia de startup siguieron ausentes. La consulta elevada final devolvió código 0 sin una solicitud MouJig. El lector de energía y los observadores finalizaron. [Estado antes y después](data/block-b/host-snapshots.json) · [Última consulta](data/block-b/campaign.json)

## Recursos del Release en Running

El resumen usa las seis corridas con visibilidad y limpieza verificadas. Hubo siete ventanas de muestreo completas y compatibles con su visibilidad, incluyendo PERF-06-3, cuya limpieza normal previa a Exit quedó sin confirmar. Las seis ventanas resumidas midieron de 64,982 a 65,000 s. La CPU promedio usa las duraciones reales y la normalización de 32 procesadores lógicos. [Resumen por corrida](data/block-b/trial-summary.json) · [Resumen por escenario](data/block-b/scenario-summary.json)

| Escenario | Corridas resumidas | CPU media de un núcleo / del host | Working set MB mín.–máx. | Memoria privada MB mín.–máx. |
| --- | ---: | ---: | ---: | ---: |
| PERF-03 | 1 | 1,635% / 0,0511% | 90,17–96,82 | 32,45–38,47 |
| PERF-04 | 1 | 0,962% / 0,0301% | 90,38–96,12 | 32,10–37,38 |
| PERF-05 | 3 | 1,611% / 0,0503% | 88,44–93,32 | 30,22–34,56 |
| PERF-06 | 1 | 0,817% / 0,0255% | 89,35–92,86 | 30,65–33,76 |

Los percentiles 95 de carga del host estuvieron entre 10,86% y 14,57% en los cuatro grupos. El P95 de costo por muestra estuvo entre 10,81 ms y 11,47 ms. El recolector acumuló entre 1,14 y 1,34 s de CPU por ventana, medidos por separado. H03.2 usó estrategias administradas, 96 DPI y ventanas de 30 s. La carga, la DPI, el número de corridas por grupo y la duración difieren. La comparación describe mediciones observadas. La causa de las diferencias queda sin establecer. RNF-02 sigue como objetivo aspiracional. [Matriz de rendimiento](../../testing/PERFORMANCE_RESOURCE_MATRIX.md)

## Calidad local de Bloque B

Restore y build Release completados, con 0 errores y 0 advertencias de compilación. Pasaron 183 pruebas, con 0 fallidas y 0 omitidas, el validador TRX y la comparación exacta de nombres. También pasaron formato, cero paquetes NuGet productivos, las 19 importaciones, los 11 ICO, el SHA-256 del Brand Kit, enlaces y diff. El build de verificación usó otro directorio de artefactos. El Release perfilado siguió siendo la copia verificada al inicio.

## Autorizaciones y riesgos al cierre del Bloque B original

Para cerrar H03.2c faltaban seis corridas válidas al terminar el Bloque B. El dueño autorizó el Bloque B.1 con hasta dos intentos PERF-06, dos PERF-03 y dos PERF-04, uno de ellos con REV-24. La autorización de entonces condicionaba la ejecución de Mouse Jiggler a dos resultados PERF-06 válidos. STARTUP requiere un entorno Windows autorizado con LocalAppData propio del inicio de sesión real.

REV-23 sigue `NOT_REPRODUCED`, con causa original desconocida. H03.2c sigue abierto y las mediciones administradas de H03.2 conservan su alcance. También siguen abiertos el seguimiento de GDI, la aspiración de memoria RNF-02 y las limitaciones de cancelación cooperativa, muestreo no atómico y políticas de Windows. El diff del preflight se limita a documentación y evidencia. El freeze R1.1 y el alcance de 1.0 siguen vigentes. [Registro de riesgos](../../testing/H03_RISK_REGISTER.md)

## Bloque B.1 · Investigación de PERF-06-2

Se cotejaron los scripts originales con los hashes de campaña. El controlador avisó al operador para que pulsara Stop mientras el watchdog tenía permiso para encolar `BM_CLICK`. Un ensayo WinForms sin motores reprodujo una admisión adicional. Primero el operador detuvo la sesión simulada y luego la pulsación encolada actuó con el botón ya en Start. El ensayo confirma un defecto del instrumento. La corrida histórica conserva el `FAIL` por las capturas de SYSTEM posteriores a la observación de Stopped. La evidencia continua de aquella corrida quedó interrumpida al confirmar Stopped, por lo que su causa sigue abierta. [Investigación y trazas](data/BLOCK_B1_EVIDENCE.md)

En el procedimiento corregido, el operador acciona Start y Stop. El watchdog observa transiciones, visibilidad y controles, y solicita el cierre coordinado ante el límite. El ensayo del Release en Stopped verificó que la consulta de UI Automation dejó la ventana oculta y que el cierre devolvió código 0. El watchdog también pasó un ensayo de terminación con una ventana descartable que rechazó el cierre normal. [Protocolo corregido](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#b1-native-evidence-recovery)

La verificación local del Bloque B.1 usó SDK 10.0.404. Pasaron restore, build Release sin advertencias ni errores, las 183 pruebas sin fallos ni omisiones, el validador TRX y la comparación de los 183 nombres con Bloque B. El control de formato terminó sin cambios. Las mediciones físicas y CI se registran por separado.

Al cierre de la preparación, la sesión estándar devolvió acceso denegado a `powercfg /requests` y el lector separado seguía pendiente del aviso de Windows UAC. Quedaron cero activaciones nativas adicionales registradas y las dos verificaciones reforzadas de PERF-06 pendientes. En ese momento el estado general era `BLOCK_B_EXECUTED_NATIVE_EVIDENCE_INCOMPLETE`.

## Reanudación del Bloque B.1 · 4 de diciembre de 2026

Se corrigió el presupuesto para contabilizar cada activación, incluso si falla el muestreo o el cierre. Pasaron nueve casos de un fixture sin motores. Se comprobaron los 11 hashes del Release, un LocalAppData por intento y la ausencia de procesos o avisos UAC de la preparación previa. Las dos consolas diagnósticas obtuvieron un baseline limpio después de la autorización manual. Cada controlador y cada instancia de MouJig se iniciaron con un token estándar.

| Intento | Resultado | Observación |
| --- | --- | --- |
| PERF-06-B1-1 | `FAIL` | SYSTEM presente en Running y DISPLAY ausente. La ventana pasó a visible a los 20,93 s. La salida de emergencia forzada interrumpió la observación. Se contabilizaron 87,592 s activos y se conservaron las 67 muestras. |
| PERF-06-B1-2 | `FAIL` | La ventana ya era visible al confirmar Running. El controlador pidió Close antes de avisar al operador que pulsara Stop. Hubo corte forzado y la primera lectura posterior a la salida confirmó ausencia de solicitudes propias. Se contabilizaron 8,347 s activos. |

El dueño pidió repetir el primer ensayo y el segundo conservó el presupuesto y el reloj iniciales. El acumulado fue de 95,939 s activos en 232,200 s de campaña. La inspección posterior confirmó cero procesos de prueba y cero avisos UAC. Las dos verificaciones reforzadas no alcanzaron 30 segundos en Stopped con el mismo PID vivo. PERF-03, PERF-04 y REV-24 quedaron sin ejecutar. La causa histórica de PERF-06-2 sigue abierta. [Trazas y resultados](data/BLOCK_B1_EVIDENCE.md#december-4-resumption)

Después del segundo ensayo, se corrigió el cierre temprano reportado por el operador. Una visibilidad incompatible invalida la medición y genera un aviso de Stop. Tras Stopped, se completa la observación antes de pedir Exit. El nuevo flujo quedó revisado estáticamente y pendiente de confirmación nativa. La verificación local pasó con SDK 10.0.404, build Release sin errores ni advertencias, 183 pruebas y los mismos 183 nombres del TRX de Bloque B, formato y diff.
