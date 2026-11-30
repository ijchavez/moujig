# Informe de entrega — MJ-H00

- **Estado global** `READY_FOR_OWNER_BOOTSTRAP_REVIEW`
- **Fecha** 30 de noviembre de 2026
- **Versión de desarrollo** `0.1.0`

## Resumen y alcance

MouJig cuenta con una solución .NET 10 de cinco proyectos, un shell WinForms mínimo, cinco casos de prueba de arquitectura, documentación técnica y pública, y un workflow de Windows preparado. El build Release, las pruebas, el formato y el smoke visual se verificaron localmente. La ejecución remota de CI quedó pendiente. La publicación MIT requiere el aviso de copyright autorizado.

El addendum A01 fija el nombre del producto `MouJig`, el repositorio `moujig`, el namespace raíz `MouJig`, la solución `MouJig.slnx` y el ejecutable `MouJig.exe`. Mantiene Mouse Jiggler como nombre del modo, propone “Move less. Stay awake.” y establece `1.0.0` como objetivo de primera release estable. El baseline es .NET 10 LTS con C# 14.

## Baseline Git y archivos

El directorio provisto contenía solo `.git` y se usó como carpeta dedicada. El repositorio local quedó en `moujig`. `git status --short --branch` mostró `No commits yet on master`. `git branch -a`, `git remote -v` y `git ls-files --stage` no mostraron entradas. `git rev-parse --verify HEAD` confirmó que no había una revisión inicial. La rama observada fue `master` sin commits. Al faltar `main`, se dejó la entrega en archivos locales sin staging. No se crearon `codex/mj-h00-project-bootstrap`, commits, remotos, tags, PRs ni releases.

| Entregable | Archivos creados |
| --- | --- |
| D01 y D03 | `MouJig.slnx`, `global.json`, `Directory.Build.props`, `.editorconfig`, `.gitattributes`, `.gitignore`, y los `.csproj` de Core, Application, Infrastructure.Windows y Desktop. |
| D02 | `src/MouJig.Desktop/Program.cs`, `src/MouJig.Desktop/MainForm.cs` y `src/MouJig.Desktop/MainForm.Designer.cs`. |
| D04 | `README.md`, `LICENSE`, `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `SECURITY.md`, `CHANGELOG.md`, `AGENTS.md`, `.github/pull_request_template.md` y dos plantillas en `.github/ISSUE_TEMPLATE/`. |
| D05 | `docs/architecture/PRODUCT_VISION.md`, `REQUIREMENTS.md`, `ARCHITECTURE.md` y `ROADMAP.md`. Ocho ADR en `docs/adr/` y `docs/testing/TEST_STRATEGY.md`. |
| D06 | `tests/MouJig.UnitTests/MouJig.UnitTests.csproj`, `tests/MouJig.UnitTests/ArchitectureTests.cs` y `scripts/Test-TrxResult.ps1`. |
| D07 | `.github/workflows/ci.yml`. |
| D08 e informe | `docs/learning/H00_CSHARP_FOR_JAVA_DEVELOPERS.md` y este informe. |

Los 42 archivos de la entrega son nuevos. Los binarios de build, assets de restore y TRX quedan en rutas ignoradas por Git.

## Arquitectura y decisiones técnicas

- **Core** y **Application** usan `net10.0`. **Infrastructure.Windows** y **Desktop** usan `net10.0-windows`. Desktop es el único proyecto con WinForms y su ejecutable de desarrollo apunta a x64.
- Los cuatro módulos compilan de forma independiente en H00. Las referencias permitidas se documentan y se prueban. Desktop podrá agregar referencias para composición manual cuando existan casos de uso y adaptadores concretos. La independencia de Mouse Jiggler y Keep Awake queda reflejada en el diseño.
- `global.json` fija `10.0.404`, admite bandas y parches compatibles con `latestFeature` dentro de .NET 10 y excluye prereleases. `Directory.Build.props` fija C# 14, nullable, implicit usings, analizadores del SDK y build determinístico.
- La secuencia de inicio es `[STAThread]`, `ApplicationConfiguration.Initialize()` y `Application.Run(new MainForm())`. El layout tiene su archivo parcial para el diseñador y el título obtiene la versión de los metadatos del ensamblado.
- Los ADR registran las decisiones aprobadas sobre stack, módulos, privacidad, distribución, MIT y QA. Los candidatos de entrada y energía tienen alternativas y limitaciones documentadas para H01. Ningún motor, adaptador nativo, timer funcional, bandeja, preferencia, atajo ni instalador forma parte de este build.

Ver [arquitectura y dependencias](../../architecture/ARCHITECTURE.md), [ADR de integración Windows](../../adr/ADR-004-native-windows-integration.md) y [estrategia de QA](../../testing/TEST_STRATEGY.md).

## Dependencias incorporadas

Se inspeccionaron los `project.assets.json` de los cuatro proyectos productivos. Cada uno tuvo 0 entradas en `libraries`. El shell usa el framework Windows Desktop de Microsoft.

| Paquete directo de pruebas | Versión | Uso |
| --- | --- | --- |
| `Microsoft.NET.Test.Sdk` | `18.12.0` | Infraestructura del test host de VSTest. [NuGet](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.12.0) |
| `xunit.v3.mtp-off` | `3.2.2` | API y ejecución de xUnit v3 con MTP deshabilitado. [NuGet](https://www.nuget.org/packages/xunit.v3.mtp-off/3.2.2) |
| `xunit.runner.visualstudio` | `3.1.5` | Adaptador VSTest para `dotnet test` y Test Explorer. [NuGet](https://www.nuget.org/packages/xunit.runner.visualstudio/3.1.5) |

CI declara `windows-2025`, permisos `contents: read` y commits de Checkout `v7.0.1`, Setup .NET `v6.1.0` y Upload Artifact `v7.0.2`. Incluye restore, build Release, tests, control de recuento y carga del TRX. [Fuentes oficiales](../../adr/ADR-008-testing-and-ci.md).

## Herramientas y comandos ejecutados

Se observó Windows x64, versión del kernel `10.0.26300`, con versión reportada `26H2` y revisión `26300.10075`. Git fue `2.51.1.windows.1`. El shell de automatización fue PowerShell `7.6.9`. Windows PowerShell `5.1.26100.10068` también estaba disponible. El CLI x64 tenía los SDK `10.0.404` y `11.0.100` y los Desktop Runtime `10.0.15` y `11.0.0`. La versión efectiva tras crear `global.json` fue `10.0.404`, con MSBuild `18.9.15.53019`. Microsoft publica esa versión con C# 14. [Distribución oficial .NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

Se ejecutaron `Get-Location`, `Get-ChildItem -Force`, `git --version`, `git status --short --branch`, `git remote -v`, `git branch -a`, `git worktree list --porcelain`, `git rev-parse --show-toplevel --is-inside-work-tree`, `git rev-parse --verify HEAD` y `git ls-files --stage`. Se buscaron instrucciones locales y no aparecieron archivos de proyecto previos. Se usó la ruta completa del CLI porque el `PATH` del shell de automatización no incluía `dotnet`. El preflight ejecutó el equivalente a `dotnet --version`, `--info`, `--list-sdks` y `new list winforms`. Con SDK 10 se confirmaron las plantillas `winforms`, `winformslib` y `winformscontrollib`.

| Verificación y comando | Estado | Evidencia |
| --- | --- | --- |
| `dotnet sln MouJig.slnx list` | PASS | Cinco proyectos listados por el SDK 10. |
| `dotnet restore MouJig.slnx --disable-build-servers -m:1` | PASS | Código 0 en el restore final. Cuatro proyectos productivos actualizados y el proyecto de tests restaurado. |
| `dotnet build MouJig.slnx --configuration Release --no-restore --disable-build-servers -m:1` | PASS | Cinco proyectos compilados. 0 errores, 0 advertencias. |
| `dotnet test MouJig.slnx --configuration Release --no-build --logger 'trx;LogFileName=moujig.trx' --results-directory TestResults/mj-h00-final --disable-build-servers -m:1` | PASS | 5 aprobadas, 0 fallidas, 0 omitidas. Ejecución final sin advertencias con `VSTEST_ARTIFACTS_BASE_DIRECTORY` dirigido al directorio local `artifacts/vstest`. |
| `./scripts/Test-TrxResult.ps1 -Path TestResults/mj-h00-final/moujig.trx` | PASS | `total 5, executed 5, passed 5, failed 0`. |
| `dotnet format MouJig.slnx --verify-no-changes --no-restore` | PASS | Código 0, sin diagnósticos. |
| `git diff --check` y `git diff --no-index --check -- /dev/null <archivo>` para cada archivo nuevo | PASS | 42 archivos sin diagnósticos, incluidos los archivos sin staging. |
| Enlaces relativos en Markdown | PASS | 26 destinos resueltos dentro del workspace. |
| `git check-ignore` para build, assets de paquetes y TRX | PASS | `bin`, `obj`, `artifacts` y `TestResults` quedan excluidos. |
| Smoke interactivo de `src/MouJig.Desktop/bin/Release/net10.0-windows/MouJig.exe` | PASS | Se observó la ventana con `MouJig 0.1.0`, `MJ-H00` y el mensaje de ambos motores pendientes. Sin diálogo de error de inicio. La solicitud estándar de cierre mediante `Process.CloseMainWindow()` dejó código de salida 0 y 0 procesos MouJig de ese build. |
| Configuración de GitHub Actions | PASS | Revisión del workflow y de las referencias oficiales a runner y acciones. |
| Ejecución remota del workflow | NOT_EXECUTED | Repositorio sin remotos y sin publicación autorizada en H00. |

El sandbox bloqueó la lectura de `NuGet.Config` del perfil en el primer restore y el canal local de Roslyn en la primera comprobación de formato. Las ejecuciones finales de ambos comandos obtuvieron código 0 fuera del sandbox, con autorización. `dotnet --info` bajo el SDK 10 informó la versión y los runtimes, pero falló al consultar el administrador de servicios del host. Las versiones se verificaron también con `--version`, `--list-sdks` y `dotnet msbuild -version -nologo`. La primera ejecución de tests informó un directorio privado de artefactos de VSTest no disponible. El resultado final usó la variable de directorio base documentada por Microsoft. [Comportamiento de VSTest en SDK 10.0.404](https://learn.microsoft.com/en-us/dotnet/core/compatibility/containers/11/vstest-artifacts-base-directory).

## Evidencia de aceptación

| Criterio | Estado | Evidencia |
| --- | --- | --- |
| Solución .NET 10 válida | PASS | `MouJig.slnx` cargada por el SDK 10.0.404 y compilada en Release. |
| Límites entre proyectos | PASS | Cuatro casos parametrizados de arquitectura y verificación de miembros de la solución. |
| Shell WinForms mínimo | PASS | Compilación y smoke local con título, versión, fase, mensaje y cierre. |
| Pruebas significativas y ejecutadas | PASS | Cinco casos de arquitectura registrados en el TRX. |
| Documentación fiel a la implementación | PASS | README, requisitos y roadmap describen la fase de desarrollo y las funciones futuras. |
| ADR registrados | PASS | ADR-001 a ADR-008, con estado y consecuencias. |
| CI configurada | PASS | Workflow con SDK explícito, build Release y resultados de tests. |
| Archivos del propietario preservados | PASS | No había archivos previos de proyecto. Se preservó el Git sin historial, sin cambios en refs ni remotos. |
| Dependencias de producción justificadas | PASS | 0 librerías NuGet externas en los proyectos productivos. |
| Alcance funcional H00 | PASS | Código de producción acotado a la ventana y su inicialización. |
| Ausencia de movimientos sintéticos | PASS | El shell no contiene integración de entrada. El smoke usó observación visual y una solicitud de cierre de ventana. |
| Ausencia de cambios de energía | PASS | El shell y el smoke no realizan llamadas a la gestión de energía. |
| Evidencia verificable | PASS | Comandos, resultados, archivo TRX local y pasos de reproducción documentados. |

## Pendientes y desviaciones

- **NOT_EXECUTED** para CI remota, apertura del diseñador en Visual Studio, validación Windows 10, métricas de CPU y RAM, prueba de 8 y 24 horas, y empaquetado. La apertura de la ventana local se comprobó mediante el build WinForms.
- **PASS** para el cambio de ubicación del repositorio local a `moujig`. Windows bloqueó el renombrado directo. Se trasladaron el contenido y `.git` al nuevo directorio, se compararon 1067 archivos por SHA-256 y se comprobó que el estado de Git coincidía. La carpeta original quedó vacía.
- **BLOCKED** para crear la rama solicitada desde `main`, debido a la ausencia de un baseline con commits. Se aplicó la entrega local autorizada por la política Git de H00.
- **BLOCKED** para completar el aviso MIT de publicación hasta identificar el año y titular autorizados. `LICENSE` contiene el texto estándar y los campos pendientes.

## Reproducción local para el propietario

Desde PowerShell, abrí la raíz que contiene `MouJig.slnx` y ejecutá estos comandos. Usá la ruta explícita del CLI x64 si la sesión todavía conserva el `PATH` anterior a la instalación.

```powershell
$mouJigDotnet = 'C:\Program Files\dotnet\dotnet.exe'
& $mouJigDotnet --version
& $mouJigDotnet restore MouJig.slnx
& $mouJigDotnet build MouJig.slnx --configuration Release --no-restore
& $mouJigDotnet test MouJig.slnx --configuration Release --no-build --logger 'trx;LogFileName=moujig.trx' --results-directory TestResults
& .\scripts\Test-TrxResult.ps1 -Path .\TestResults\moujig.trx
& $mouJigDotnet format MouJig.slnx --verify-no-changes --no-restore
git diff --check
& $mouJigDotnet run --project src/MouJig.Desktop/MouJig.Desktop.csproj --configuration Release --no-build
```

Comprobá cinco pruebas aprobadas y el título `MouJig 0.1.0`. Cerrá con el control estándar de la ventana y verificá que no quede un proceso `MouJig`. Si Windows PowerShell bloquea la ejecución del script auxiliar, podés leer el recuento con `([xml](Get-Content -LiteralPath .\TestResults\moujig.trx -Raw)).TestRun.ResultSummary.Counters` y comprobar que `executed` y `passed` sean `5`. Si VSTest informa que no encuentra un directorio privado para artefactos, definí `$env:VSTEST_ARTIFACTS_BASE_DIRECTORY = Join-Path (Get-Location).Path 'artifacts/vstest'` en la sesión y repetí el comando de pruebas.

## Aprendizaje y siguiente encargo

La solución y los `.csproj` se parecen a un proyecto Maven o Gradle multimódulo. Cada proyecto produce un assembly con metadatos que lee el shell para mostrar su versión. Las clases parciales combinan el código de formulario y del diseñador al compilar, y xUnit usa `[Fact]` y `[Theory]` para casos simples y parametrizados. Ver la [guía C# y .NET para desarrolladores Java](../../learning/H00_CSHARP_FOR_JAVA_DEVELOPERS.md).

Para MJ-H01, conviene validar las alternativas de APIs en el ADR de integración, definir la semántica de ciclo de vida que comparten ambas sesiones y probarla con sustitutos de tiempo y Windows antes de integrar llamadas nativas. H01 queda sujeto a autorización posterior.
