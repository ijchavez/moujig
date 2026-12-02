# Entrega MJ-H02.2 — Bandeja e instancia única

**Estado** `READY_FOR_OWNER_TRAY_LIFECYCLE_MERGE`

**Verificación automatizada** 120 pruebas aprobadas. Las 101 del baseline se preservaron.

**Smoke de Release** Apertura en `Stopped`, icono del ejecutable, minimización, restauración por segunda instancia y cierre con X verificados. La corrida 1 también verificó el doble clic, `Open MouJig` y `Exit` desde la bandeja.

**Validación nativa** Corridas 1 y 3 aprobadas. La corrida 2 aprobó el control de sesión desde la bandeja. El desplazamiento físico durante `Running` quedó como `INCONCLUSIVE` y se difirió a H03 como REV-24.

## Baseline

El trabajo parte de `b8800104a024142649d1b6c249e1ff5625b343ce`. Se verificaron el resultado exitoso del CI combinado y los merges de las PR #5 y #6. `main` local avanzó por fast-forward. Los cambios de este hito se hicieron en `codex/mj-h02-2-system-tray-lifecycle`. El commit `e4d2d27` contiene la implementación y los ICO. El commit de este informe registra las pruebas y evidencias. Se preservaron las 16 validaciones nativas esenciales de H01.4 y las dos corridas funcionales de H02.1. [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/46731053150) · [Entrega H02.1](../mj-h02-1/DELIVERY_REPORT.md) · [Brand Kit aprobado](../../design/brand/r1/README.md)

## Decisiones e implementación

- **Una sesión compartida.** La ventana conserva los valores editables y entrega el mismo estado y acción a `SessionTray`. La acción de bandeja usa la configuración vigente y recorre `DesktopSession`. El motor conserva la admisión, el tiempo real y el bloqueo después de una liberación fallida. [Contrato UX](../../design/DESKTOP_UX_CONTRACT.md)
- **Minimización y restauración.** Se oculta el formulario existente y desaparece su entrada en la barra de tareas. La bandeja queda registrada. Doble clic, Open MouJig y el canal de instancia única restauran la misma ventana y conservan su tamaño normal o maximizado.
- **Admisión.** Un mutex con ámbito de usuario y sesión se toma antes de construir el motor, el formulario o el icono de notificación. Al terminar el proceso, Windows recupera los recursos nombrados y permite tomar un mutex abandonado. El canal de restauración acepta un byte y confirma al volver visible la ventana. El cliente tiene un límite de tres segundos. La ACL deniega el acceso remoto y el adaptador Windows comprueba la sesión antes de leer. La confirmación de IPC acredita restauración. El foco está sujeto a las reglas de Windows. [ADR-010](../../adr/ADR-010-single-instance-and-desktop-lifetime.md)
- **Cierre coordinado.** X y Exit entran al mismo `FormClosing`. Si corresponde confirmar mientras la ventana está oculta, primero se restaura. Se espera Stop asíncronamente. Si la limpieza quedó sin confirmar, se mantiene el bloqueo y se muestra una advertencia. Una salida explícita tras esa advertencia devuelve código 2. Al terminar el bucle se cancelan IPC y las esperas, se quita el icono, se disponen menú e iconos y se libera el mutex.

El inventario de código incluye [Program](../../../src/MouJig.Desktop/Program.cs), [MainForm](../../../src/MouJig.Desktop/MainForm.cs), [SessionTray](../../../src/MouJig.Desktop/SessionTray.cs), [TrayDisplay](../../../src/MouJig.Desktop/TrayDisplay.cs), [WindowPlacement](../../../src/MouJig.Desktop/WindowPlacement.cs), [DesktopIcons](../../../src/MouJig.Desktop/DesktopIcons.cs), [SingleInstance](../../../src/MouJig.Desktop/SingleInstance.cs), [RestoreChannel](../../../src/MouJig.Desktop/RestoreChannel.cs) y [NamedPipeSession](../../../src/MouJig.Infrastructure.Windows/NamedPipeSession.cs).

## Brand Kit R1

Se verificó el SHA-256 `6d27416c68899db0e40fcd99de21e6d9d5cf1ad06ea4a5e6c54dfabf45ac278f`. Se extrajeron temporalmente los 126 archivos y se compararon los 125 destinos del manifiesto, incluidos sus nombres relativos. El ZIP quedó intacto. Los ICO están embebidos y los maestros vectoriales correspondientes siguen en `moujig-brand-r1/svg/` del ZIP. Cada variante de bandeja usa el SVG del mismo nombre. Obsidian conserva `app-obsidian.svg` y `app-obsidian-small.svg`. El proyecto compila únicamente los ICO elegidos. [Inventario y fuentes del Brand Kit](../../design/brand/r1/README.md)

| Archivo | Bytes | SHA-256 | Uso |
| --- | ---: | --- | --- |
| `app-obsidian.ico` | 48514 | `69b5846f8a7971dae92b7edb449545993a621df02353d90937e27dd309ad0a38` | Ejecutable y ventana |
| `tray-dark-stopped.ico` | 8435 | `9ade5c4ad4637756f65a41d31a143be4a6d99a92abd52e4f81e9b49a2197d956` | Stopped, fondo oscuro |
| `tray-dark-transition.ico` | 10116 | `3b644addf3d2295b019ee94b28a1b3434b5fd87c3692c2dab827ac476e197f97` | Starting y Stopping, fondo oscuro |
| `tray-dark-mouse.ico` | 10133 | `ad7ae0c33b9045c88404c9470d6f90d66ac0975c1fb482cea4a547c1491b9987` | Mouse Jiggler en Running, fondo oscuro |
| `tray-dark-awake.ico` | 9284 | `7a260b2f499bc2b30bde46a3f52dc5730b80dd1455fa8bd5f6623519f5b65d36` | Keep Awake en Running, fondo oscuro |
| `tray-dark-faulted.ico` | 8215 | `8ac601c8fc271826246ba21815517e56d3feb70c3aec612b6610c5aefb25d841` | Faulted, fondo oscuro |
| `tray-light-stopped.ico` | 8698 | `86c0215043e309063856f7315f802293c288660a1c543b91addef20e2b29043d` | Stopped, fondo claro |
| `tray-light-transition.ico` | 10378 | `29632146a5431b220159e8130ef71ae75edd74e2f9ab9358b39686f75ad865d5` | Starting y Stopping, fondo claro |
| `tray-light-mouse.ico` | 10368 | `3406e24e78a1acdb14c6e9b0acc9cb099a1b28fa2bbef00ede4ba84f7af010d8` | Mouse Jiggler en Running, fondo claro |
| `tray-light-awake.ico` | 9498 | `be08fb79313db55e08d277066baa0503ede109ba008f34e36698741345d3e567` | Keep Awake en Running, fondo claro |
| `tray-light-faulted.ico` | 8543 | `b0c015df086bd3d2d64ec1e0b9c438d8db57d9cbba5379a1d390ef897c630fbe` | Faulted, fondo claro |

La variante de bandeja se elige con la apariencia de la barra de tareas al iniciar. Cada ICO de bandeja tiene fotogramas de 16, 20, 24, 32, 40 y 48 px. Obsidian añade 64, 128 y 256 px. Se reutiliza el icono de cada estado y solo se modifica la presentación cuando cambia. Los colores opacos de los maestros de bandeja tienen un contraste nominal mínimo de 7,70:1 sobre el fondo oscuro de referencia y de 5,05:1 sobre el claro. La comprobación de legibilidad al tamaño efectivo requiere revisar el render del shell.

## Smoke visual en Stopped

En Windows 11 x64 26H2, build 26300.10075, y .NET Desktop Runtime 10.0.15, se usó la apariencia oscura existente. El Release abrió visible con Mouse Jiggler en `Stopped`. Se seleccionó Keep Awake sin iniciar una sesión, se minimizó y se comprobó que el formulario dejó de estar visible. Una segunda ejecución salió con código 0 y restauró el mismo formulario con Keep Awake todavía seleccionado y `Stopped`. El PID de la instancia original se conservó. La X cerró la ventana original con código 0 y el inventario posterior encontró cero procesos de MouJig.

| Apertura de Release | Restauración por instancia única |
| --- | --- |
| ![MouJig Release en Stopped](release-stopped.jpg) | ![Misma ventana restaurada con Keep Awake seleccionado](release-restored-by-second-launch.jpg) |

[Icono extraído del ejecutable Release de 32 × 32 px](release-executable-icon.png). En el primer smoke, la restauración dejó el formulario minimizado y la segunda instancia mostró el aviso de restauración sin confirmar. Se corrigió el orden de Show y WindowState y el build final superó ese recorrido.

La lectura del registro de notificaciones del shell encontró la entrada del ejecutable Release con el tooltip inicial `MouJig · Stopped · Mouse Jiggler` y sin promoción al área principal. El controlador disponible no expuso el área de notificación de Explorer. El propietario verificó esa superficie en la corrida 1.

## Quality gates locales

| Comprobación | Resultado |
| --- | --- |
| .NET SDK | 10.0.404. |
| Restore y build Release | Correctos por ruta aislada. 0 errores y 0 advertencias. |
| Test Release y TRX | 120 ejecutadas y aprobadas. Se compararon por nombre las 101 pruebas del baseline. Se agregaron 19 resultados. |
| Formato y whitespace | `dotnet format MouJig.slnx --verify-no-changes --no-restore` y `git diff --check` correctos. |
| Dependencias | Los cuatro proyectos productivos resolvieron cero paquetes NuGet. El proyecto de pruebas conserva los 16 paquetes previos. |
| Assets | 125 entradas verificadas. Los 11 ICO incorporados coinciden con los originales. |
| Enlaces | 178 enlaces relativos y sus anclas comprobados en 42 archivos Markdown. |

Las pruebas nuevas cubren conservación de sesión y tiempo al minimizar, selección vigente y comandos compartidos, iconos por estado, admisión simultánea y abandono del mutex. También cubren la confirmación, el rechazo de IPC y de otra sesión, la ausencia de canal, la cancelación durante la liberación y la reapertura. Las pruebas H02.1 con dobles conservan cierre durante Starting y Running, cancelación, limpieza fallida y prevención de reentrancia. [Estrategia de pruebas](../../testing/TEST_STRATEGY.md#mj-h022-tray-and-lifetime-verification)

El primer CI terminó con cuatro fallos de IPC en el runner. Ninguna confirmación alcanzó el callback que sí se observó en la consola interactiva. Las pruebas de protocolo usan ahora un pipe local de usuario único y ejercitan la decisión sobre la sesión mediante un doble. Otra prueba inspecciona la ACL de producción. El ejecutable conserva la denegación del acceso de red y la comprobación nativa de sesión. La restauración entre dos procesos reales se verifica en el smoke de Windows. [Primer CI de rama](https://github.com/ijchavez/moujig/actions/runs/46735658150) · [Primer CI de PR](https://github.com/ijchavez/moujig/actions/runs/46735721481)

En el cierre documental se ejecutaron restore, build Release, test Release, la comprobación del TRX y la verificación de formato. Los mismos 120 casos por nombre volvieron a aprobar, con cero errores y advertencias de compilación.

## Validación interactiva del 2 de diciembre de 2026

Se usó MouJig Release `0.1.0+4c3dcb44aa2ff64d544029a62747ce5a7f8c7c96` en la consola física de Windows 11 x64, build 26300, sesión 2. El build local de verificación con SDK 10.0.404 terminó con cero advertencias y errores. El TRX registró 120 pruebas ejecutadas y aprobadas. La verificación de formato pasó. Estos resultados corresponden a la máquina local.

### Corrida 1 — Stopped

El propietario confirmó visualmente el icono del ejecutable, el icono de bandeja, el tooltip, el menú contextual y el cierre. La ventana abrió con Mouse Jiggler en `Stopped`, con 30 segundos, 2 px y un máximo de 30 minutos.

Se incorporaron las tres capturas originales del propietario, con sus archivos intactos. Documentan la ventana y la bandeja en `Stopped`, el tooltip y el menú de la bandeja.

| Ventana e icono de bandeja | Tooltip | Menú contextual |
| --- | --- | --- |
| ![Ventana en Stopped con valores predeterminados e icono de bandeja](owner-stopped.png) | ![Tooltip MouJig · Stopped · Mouse Jiggler](owner-tray-tooltip.png) | ![Menú de bandeja con Open MouJig, Start session y Exit](owner-tray-menu.png) |

En la repetición se eligió `1 hour` y se minimizó la ventana `134342` del PID `34748`. El formulario dejó de estar visible y el proceso siguió vivo. El propietario restauró con doble clic en la bandeja. Se volvió a observar el mismo identificador de ventana y PID, con `Stopped`, Mouse Jiggler, `30 seconds`, `2 px` y `1 hour`.

El propietario también comprobó `Open MouJig` y el cierre con `Exit` desde ese menú. A las 11:07:04 ART el inventario de Windows mostró cero procesos `MouJig` y confirmó que el PID `34748` había terminado. **Resultado: PASS.**

### Corrida 2 — Mouse Jiggler

La instancia nueva (PID `37292`) recuperó los valores predeterminados de apertura. El propietario inició y detuvo la sesión desde la bandeja y completó la observación frente al Bloc de notas. El formulario restaurado mostró `Stopped`, un tiempo de sesión de `00:01:25` y los controles editables con los valores originales.

Durante la fase activa, el colector de la consola física registró dos reinicios del contador de inactividad a las 11:14:06.493 y 11:14:36.546 ART, con el cursor en `(-1067, 1125)` antes y después de cada lectura. El propietario no pudo distinguir visualmente un desplazamiento. Los reinicios del contador por sí solos no permiten inferir un cambio de posición. Tras detener la sesión, el colector registró 49,47 segundos con coordenadas constantes, de 11:15:12.286 a 11:16:01.752 ART.

**Resultados** `PASS` para el control de sesión desde la bandeja e `INCONCLUSIVE` para el desplazamiento físico durante `Running` (REV-24).

### Corrida 3 — Keep Awake

En el mismo PID `37292` se seleccionó Keep Awake y se dejó desactivada la opción `Keep display on`. El propietario inició desde la bandeja y verificó el icono y el tooltip activo. La ventana mostró `Running` y `Stop session`. El propietario seleccionó `Exit`, comprobó la confirmación, canceló y verificó que la sesión seguía activa. Luego eligió `Exit` otra vez, confirmó y verificó que el icono desapareció.

El colector de solo lectura ejecutó `powercfg /requests` desde una consola separada con permisos de administrador. Las 137 lecturas devolvieron código `0`. La línea base de las 11:18:49 ART mostró cero solicitudes propias. Se observó una solicitud `SYSTEM` propia sin interrupciones entre las 11:19:34.184 y las 11:20:35.404 ART, incluida la cancelación del primer cierre. `DISPLAY` permaneció en cero. El PID salió con código `0` a las 11:20:36.111 ART y quedaron cero procesos de MouJig. Las lecturas de las 11:20:36.188 y 11:20:36.974 ART confirmaron que la solicitud propia había desaparecido. **Resultado: PASS.**

## Pendientes y ejecución

### REV-24 — Physical cursor displacement during tray-initiated session not confirmed

La comprobación específica queda diferida a MJ-H03. En un intervalo elegible de una sesión iniciada desde la bandeja, el criterio es observar un cambio medible en las coordenadas físicas del cursor con muestreo pasivo. H01.4 registró 1 px horizontal con el host nativo y H02.1 registró +2 px horizontales con inicio desde la ventana. Esos resultados permanecen aprobados en sus respectivos recorridos. [Matriz nativa H01.4](../../testing/NATIVE_VALIDATION_MATRIX.md#mouse-jiggler) · [Entrega H02.1](../mj-h02-1/DELIVERY_REPORT.md#corrida-1--mouse-jiggler) · [Estrategia de pruebas H03](../../testing/TEST_STRATEGY.md#future-coverage)

Quedan los refinamientos de REV-17 a REV-21, el contraste de controles deshabilitados en oscuro y el bloqueo intermitente REV-23. La legibilidad de los iconos pequeños merece una comprobación sobre fondos claro y oscuro en un entorno habilitado para ambos.

Los comandos de [build y pruebas](../../../README.md#build-and-test) se ejecutan desde la raíz. Para reproducir el build aislado, agregar `--artifacts-path artifacts/mj-h02-2/release` a restore, build y test. El ejecutable queda en `artifacts/mj-h02-2/release/bin/MouJig.Desktop/release/MouJig.exe`. Para el smoke visual, abrir el área de notificación, revisar el tooltip y el menú en Stopped, minimizar, restaurar con doble clic y elegir Exit. [Guía de aprendizaje](../../learning/H02_2_TRAY_AND_IPC_FOR_JAVA_DEVELOPERS.md)
