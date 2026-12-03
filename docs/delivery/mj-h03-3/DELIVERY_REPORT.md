# MJ-H03.3 | Validación nativa de Windows y hardware

**Estado al 3 de diciembre de 2026** `BLOCK_A_COMPLETE_AWAITING_BLOCK_B_AUTHORIZATION`. El preflight y los controles locales del baseline terminaron. Los motores reales esperan autorización. La lectura de solicitudes de energía quedó bloqueada con el token estándar. [Matriz de escenarios](../../testing/H03_NATIVE_HARDWARE_MATRIX.md) · [Protocolo](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md)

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

## Autorización pendiente para el Bloque B

La solicitud abarca PERF-03 a PERF-06 y una observación pasiva REV-24 en una corrida Mouse Jiggler oculta que se inicia desde el menú real de bandeja. Son cuatro configuraciones, con tres procesos independientes en cada una. Mouse Jiggler usa 30 s y 2 px nominales. Keep Awake mantiene apagada la opción de retener la pantalla. Para observar la liberación se precisa una consola diagnóstica separada con permiso de leer `powercfg /requests`. El Release conserva su token estándar.

Cada corrida verifica Running antes de 10 s de calentamiento y 65 s de muestreo. El procedimiento prevé iniciar Stop a más tardar a los 80 s, con un techo de 90 s activos por corrida, 18 min activos acumulados y 25 min de campaña. Si el proceso propio queda sin responder, se usará la salida coordinada y se abortará la campaña. El cierre de emergencia del PID de prueba al alcanzar el techo requiere autorización explícita. REV-24 requiere coordinar con el dueño un intervalo sin actividad humana y otros 30 s de observación después de Stop. [Perfilado, cancelación y evidencia](../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#b-production-profiling-and-rev-24)

## Autorizaciones y riesgos restantes

El encargo autorizó ejecutar el preflight y publicar el estado intermedio en la rama dedicada. Los bloques B a E quedan regidos por las aprobaciones propias de cada escenario. El protocolo propone 120 s de suspensión automática AC para KA-IDLE y una ventana de observación de 180 s. Son valores propuestos para una futura aprobación. STARTUP requiere un entorno Windows autorizado con LocalAppData propio del inicio de sesión real.

REV-23 sigue `NOT_REPRODUCED`, con causa original desconocida. H03.2c sigue abierto y las mediciones administradas de H03.2 conservan su alcance. También siguen abiertos el seguimiento de GDI, la aspiración de memoria RNF-02 y las limitaciones de cancelación cooperativa, muestreo no atómico y políticas de Windows. El diff del preflight se limita a documentación y evidencia. El freeze R1.1 y el alcance de 1.0 siguen vigentes. [Registro de riesgos](../../testing/H03_RISK_REGISTER.md)
