# Entrega MJ-H02.0 y MJ-H02.1

**Estado** `READY_FOR_OWNER_DESKTOP_SHELL_REVIEW`

**Diseño** `APPROVED_BY_OWNER_DESIGN_R1`

**Validación visual** Smoke de ambos modos en apariencia oscura. Apariencia clara, alto contraste y matriz de DPI pendientes de revisión.

**Activación real desde la UI** Dos corridas controladas autorizadas y aprobadas el 1 de diciembre de 2026. [Evidencia funcional](#validación-funcional-controlada-desde-la-ui)

## Baseline y commits

Se verificó `origin/main` en `54fd7e49703bf475125f478f09ef502b0630d265`, con las PR #1 a #4 integradas. El workflow del baseline terminó en `success` para ese SHA. Se sincronizó `main` por fast-forward y se trabajó en `codex/mj-h02-1-functional-desktop-shell`. La evidencia de H01.4 se conservó. Sus seis corridas cubrieron 16 escenarios esenciales aprobados. KA-09, KA-10, MJ-06 y MJ-07 siguen en H03. [CI del baseline](https://github.com/ijchavez/moujig/actions/runs/46690925513) · [Matriz H01.4](../../testing/NATIVE_VALIDATION_MATRIX.md)

| Commit | Contenido |
| --- | --- |
| `08e82f2` | `docs: consolidate approved MouJig R1 desktop design` |
| `c390bb8` | `feat: implement the R1 functional desktop shell` |
| `d40b267` | `test: verify desktop session flow and document delivery`. SHA del código validado en las dos corridas. |
| Actualización de este informe | `docs: record controlled desktop validation` |

La [historia de la rama](https://github.com/ijchavez/moujig/commits/codex/mj-h02-1-functional-desktop-shell/) y su [CI de Windows](https://github.com/ijchavez/moujig/actions/workflows/ci.yml?query=branch%3Acodex%2Fmj-h02-1-functional-desktop-shell) identifican los resultados remotos por commit.

## Inventario y arquitectura

| Área | Archivos |
| --- | --- |
| Diseño | [MOUJIG_DESIGN_R1.md](../../design/MOUJIG_DESIGN_R1.md), [DESIGN_TOKENS.md](../../design/DESIGN_TOKENS.md), [DESKTOP_UX_CONTRACT.md](../../design/DESKTOP_UX_CONTRACT.md), [WIREFRAMES.md](../../design/WIREFRAMES.md) y [moujig-logo-r1.svg](../../design/moujig-logo-r1.svg). |
| Admisión y estado | [SessionEngine.cs](../../../src/MouJig.Application/SessionEngine.cs) amplía el contrato con la estrategia preparada y la lectura atómica de estado y disponibilidad. |
| Composición | [Program.cs](../../../src/MouJig.Desktop/Program.cs), [DesktopSession.cs](../../../src/MouJig.Desktop/DesktopSession.cs), [SessionSettings.cs](../../../src/MouJig.Desktop/SessionSettings.cs) y [MouJig.Desktop.csproj](../../../src/MouJig.Desktop/MouJig.Desktop.csproj). |
| Presentación | [MainForm.cs](../../../src/MouJig.Desktop/MainForm.cs), [MainForm.Designer.cs](../../../src/MouJig.Desktop/MainForm.Designer.cs), [DesktopTheme.cs](../../../src/MouJig.Desktop/DesktopTheme.cs) y [DesktopGlyphs.cs](../../../src/MouJig.Desktop/DesktopGlyphs.cs). |
| Pruebas | [DesktopSessionTests.cs](../../../tests/MouJig.UnitTests/DesktopSessionTests.cs), [SessionEngineTests.cs](../../../tests/MouJig.UnitTests/SessionEngineTests.cs), [ArchitectureTests.cs](../../../tests/MouJig.UnitTests/ArchitectureTests.cs) y [MouJig.UnitTests.csproj](../../../tests/MouJig.UnitTests/MouJig.UnitTests.csproj). |
| Guías | [README](../../../README.md), [arquitectura](../../architecture/ARCHITECTURE.md), [ciclo de sesión](../../architecture/SESSION_LIFECYCLE.md), [requisitos](../../architecture/REQUIREMENTS.md), [roadmap](../../architecture/ROADMAP.md), [estrategia de pruebas](../../testing/TEST_STRATEGY.md), [ADR-009](../../adr/ADR-009-desktop-session-composition.md) y [guía WinForms para Java](../../learning/H02_1_WINFORMS_FOR_JAVA_DEVELOPERS.md). |
| Evidencias | Este informe y las dos capturas Release vinculadas más abajo. |

**REV-08.** Desktop conserva un `SessionEngine` durante toda la vida de la ventana. Al solicitar Start, traduce las selecciones a opciones inmutables y prepara la estrategia del modo elegido. El motor reserva el único slot con el mismo lock que usa el Start tradicional y llama al adaptador solo después de aceptarlo. Los adaptadores y las llamadas nativas siguen en Infrastructure.Windows. Se mantuvo la entrada que usa el registro por modo. [ADR-009](../../adr/ADR-009-desktop-session-composition.md)

| Estado real | Configuración | Acción |
| --- | --- | --- |
| Stopped | Editable | Start session |
| Starting | Bloqueada | Cancel startup |
| Running | Bloqueada | Stop session |
| Stopping | Bloqueada | Stopping… |
| Faulted con liberación confirmada | Editable | Start session |
| Faulted con liberación no confirmada | Bloqueada | Session unavailable |

La ventana presenta estados y tiempo a partir del motor. El intento de Stop conserva su intención aunque la sesión haya vencido antes del clic. En Faulted se conservan los detalles técnicos. El motor retiene el slot cuando falla la limpieza, incluso si se intenta iniciar otro modo. El cierre durante una sesión confirma la intención, espera asíncronamente la limpieza y bloquea la reentrancia. Ante una liberación sin confirmar, ofrece una decisión explícita con advertencia.

## Evidencia visual

Capturas de 382 × 531 px de la ventana Release local en Windows 11 x64, versión 26H2, build 26300.10075, con .NET Desktop Runtime 10.0.15. El smoke se ejecutó como usuario estándar en apariencia oscura. Mantuvo la configuración de Windows y usó teclado para cambiar modo, intervalo, desplazamiento, duración y retención de pantalla. Ambos modos permanecieron en `Stopped`. Se cerró la ventana con Alt+F4, con código de salida 0 y cero procesos de MouJig restantes.

| Mouse Jiggler | Keep Awake |
| --- | --- |
| ![Captura real de Mouse Jiggler en Stopped](release-dark-mouse-jiggler.jpg) | ![Captura real de Keep Awake en Stopped](release-dark-keep-awake.jpg) |

Se revisaron legibilidad, alineación, espaciado y foco visible. El selector, la duración, la acción y el footer conservan la posición al alternar modos. Frente a los wireframes, el título real usa la barra nativa y los selectores y la casilla conservan el estilo de Windows. El área de Keep Awake tiene espacio libre para mantener la altura compartida. El logotipo de la cabecera usa GDI+ y la geometría de la referencia vectorial. Los iconos ICO definitivos tienen su hito propio. [Wireframes R1](../../design/WIREFRAMES.md)

Los nombres de controles R1 aparecieron como identificadores en la inspección puntual del escritorio. La exposición de controles futuros, los lectores de pantalla y la compatibilidad con distintas configuraciones de UI Automation quedan para su validación correspondiente.

## Validación funcional controlada desde la UI

El 1 de diciembre de 2026 se compiló Release desde `d40b2675c2f71ce2a3e02a84a2c13c04374fa336`, con SDK 10.0.404 y una ruta de artefactos aislada. Se usó la consola física de Windows 11 x64, build 26300.10075. MouJig corrió como usuario estándar. Ambas sesiones terminaron por una acción explícita en menos de 44 segundos cada una, dentro del límite autorizado de 120 segundos. Las horas de las tablas corresponden a Buenos Aires.

### Corrida 1 · Mouse Jiggler

| Observación | Evidencia |
| --- | --- |
| Start, 15:38:06.583 | Intervalo de 30 s y movimiento nominal de 2 px. La ventana mostró `Running` y `00:00:00`. Modo, intervalo, desplazamiento y duración quedaron bloqueados. |
| Primer intervalo, 15:38:36.710 | Tras casi 30 s sin entrada, el muestreo pasivo registró un desplazamiento horizontal de **+2 px físicos**, de `(-582, 254)` a `(-580, 254)`. La captura posterior mostró `00:00:33` con la configuración aún bloqueada. |
| Stop, 15:38:46.804 | La ventana volvió a `Stopped` a las 15:38:47.134, congeló el tiempo en `00:00:40` y habilitó la configuración. |
| Después de Stop | **679 muestras válidas durante 32,447 s**, sin cambio de posición. |

[Captura en Running](controlled-mouse-running.jpg) · [Captura después de Stop](controlled-mouse-stopped.jpg) · [API de lectura de posición física](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getphysicalcursorpos)

### Corrida 2 · Keep Awake

Se mantuvo desactivada la opción **Keep display on**. El propietario abrió un recolector separado para ejecutar `powercfg /requests`, ya que Windows denegó el diagnóstico al token estándar. El recolector guardó únicamente los conteos de las solicitudes con el motivo `MouJig Keep Awake session`. Las lecturas que figuran abajo devolvieron código 0. [Diagnóstico de solicitudes de energía de Windows](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options#requests)

| Fase | Hora | SYSTEM | DISPLAY |
| --- | --- | ---: | ---: |
| Antes de Start | 15:39:44.369 | 0 | 0 |
| Running tras Start a las 15:40:07.233 | 15:40:07.798 | 1 | 0 |
| Diálogo de confirmación tras pulsar X a las 15:40:14.990 | 15:40:21.858 | 1 | 0 |
| Primera lectura tras confirmar Sí a las 15:40:49.459 | 15:40:50.078 | 0 | 0 |
| Segunda lectura tras confirmar Sí | 15:40:50.864 | 0 | 0 |

El diálogo pidió detener la sesión antes de salir. Se confirmó **Sí** con el teclado. La ventana quedó cerrada y la segunda lectura confirmó la ausencia de solicitudes propias a los 44 s de Start. El proceso devolvió código 0 y el inventario posterior contó cero procesos de MouJig. Esta prueba acredita registro y liberación en el flujo de cierre. El comportamiento ante el vencimiento de un temporizador de suspensión queda fuera de esta verificación. [Captura en Running](controlled-keep-running.jpg) · [Captura del diálogo de salida](controlled-keep-close-confirmation.jpg)

La verificación local de este build también obtuvo 101 pruebas aprobadas y un TRX válido. Los registros crudos de UI, puntero y energía quedaron en `artifacts/mj-h02-1/controlled-validation`. Las capturas publicadas se limitan a MouJig y su diálogo.

### Hallazgo visual

En la apariencia oscura, varias etiquetas y valores de controles deshabilitados pierden contraste durante `Running`. Se observa en los selectores de Mouse Jiggler y en la casilla **Keep display on**. El panel de estado, el tiempo y el botón Stop se mantienen legibles. Registrado para revisión visual de H02.4. [Captura Mouse Jiggler](controlled-mouse-running.jpg) · [Captura Keep Awake](controlled-keep-running.jpg)

## Quality gates locales

| Verificación | Resultado observado |
| --- | --- |
| SDK, WinForms y runtime | SDK efectivo 10.0.404. Windows Desktop 10.0.15 disponible. |
| `dotnet restore MouJig.slnx` | Correcto. |
| `dotnet build MouJig.slnx -c Release --no-restore` | Correcto. 0 advertencias y 0 errores. |
| `dotnet test MouJig.slnx -c Release --no-build` con TRX | 101 ejecutadas, 101 aprobadas y 0 fallidas. |
| `scripts/Test-TrxResult.ps1` y comparación por nombre | TRX válido. Las 91 pruebas del baseline están presentes. Se agregaron 10. |
| Pruebas de concurrencia | Cinco repeticiones de los dos casos de admisión aprobadas. |
| `dotnet format MouJig.slnx --verify-no-changes --no-restore` | Correcto. |
| Auditoría NuGet | Sin paquetes directos ni transitivos en los cuatro proyectos productivos. Se preservaron las referencias NuGet de pruebas. |
| Contraste de tokens | Mínimo 5,05:1 en Light y 7,70:1 en Dark entre los pares de texto, iconos de estado, fondos y acción principal evaluados. La inspección visual comprobó el modo oscuro disponible. |
| Enlaces y `git diff --check` | 140 enlaces relativos comprobados en 38 archivos Markdown, incluidas sus anclas. Diff sin errores de whitespace. |

Durante la verificación apareció un fallo intermitente en una prueba de concurrencia del baseline. El Start rechazado podía volver justo antes de que el ganador invocara la estrategia. La prueba espera ahora una señal explícita de esa invocación antes de revisar el contador. Se conserva la aserción de exclusión y se usa la misma barrera en el caso nuevo.

Reapareció el bloqueo del apphost durante un rebuild intermedio (MSB3027/MSB3021). Los gates pasaron en una ruta de artefactos aislada. Se retiró únicamente el proceso sin ventana del intento de lanzamiento que agotó el tiempo. La compilación definitiva también pasó en la ruta estándar. La causa histórica del bloqueo intermitente sigue sin confirmación.

## Trazabilidad y pendientes

| Requisitos | Evidencia y alcance de revisión |
| --- | --- |
| RF-01, RF-02, RF-03, RF-06, RF-07 | Inicio detenido y configuración visible en el smoke. Las corridas controladas comprobaron activación por modo, bloqueo de opciones y Stop explícito. Los dobles cubren opciones sucesivas, cancelación inicial y expiración. |
| RF-11, RF-12, RNF-09 | Running, Stopped y avance del tiempo observados en Release. El tiempo mayor de 24 horas y la presentación de fallos se comprobaron con dobles. |
| RF-14, RF-16, RNF-04, RNF-05, RNF-06 | La corrida de Keep Awake verificó confirmación de cierre, liberación de SYSTEM y salida del proceso. La de Mouse Jiggler verificó Stop y un intervalo posterior sin desplazamiento. |
| RNF-08, RNF-12, RNF-15 | Opciones validadas, teclado y nombres accesibles, auditoría de dependencias e imports. |

Quedan pendientes una captura Light cuando exista un entorno adecuado y la validación amplia de alto contraste, DPI, lector de pantalla y Designer de Visual Studio. La prueba de cierre corresponde al flujo normal de la ventana. Los cuatro escenarios adicionales de H01.4 y las intervenciones disruptivas del sistema operativo se mantienen en H03.

## Ejecutar y revisar

Desde la raíz del repositorio, usá el [SDK indicado en el README](../../../README.md#build-and-test).

```powershell
dotnet restore MouJig.slnx
dotnet build MouJig.slnx -c Release --no-restore
dotnet run --project src/MouJig.Desktop/MouJig.Desktop.csproj -c Release --no-build
```

El ejecutable estándar queda en `src/MouJig.Desktop/bin/Release/net10.0-windows/MouJig.exe`. Si vuelve el bloqueo, repetí restore y build con el mismo `--artifacts-path artifacts/mj-h02-1/release` y ejecutá `artifacts/mj-h02-1/release/bin/MouJig.Desktop/release/MouJig.exe`.

Para la revisión visual, comprobá defaults, foco por teclado, selección de ambos modos y cierre en Stopped. La sección de validación funcional documenta las dos corridas autorizadas y las mediciones obtenidas. Cualquier nueva activación para pruebas requiere autorización específica. [Estrategia de prueba Desktop](../../testing/TEST_STRATEGY.md#mj-h021-desktop-verification)

Para H02.2, reutilizar el motor de vida estable y el cierre coordinado para el menú de bandeja y Exit. Preservar la advertencia de limpieza fallida y verificar restauración, instancia única y cierre explícito durante una sesión cuando el propietario autorice ese hito. [Roadmap](../../architecture/ROADMAP.md)
