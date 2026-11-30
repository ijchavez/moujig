# Informe de entrega — MJ-H00.1

- **Estado de revisión técnica** `READY_FOR_OWNER_BASELINE_REVIEW`
- **Estado de cierre** `BLOCKED_REMOTE`
- **Fecha** 30 de noviembre de 2026
- **Versión de desarrollo** `0.1.0`

## Alcance y correcciones

Git reconoce `moujig` como raíz del repositorio local. `HEAD` apunta a `refs/heads/main`, todavía sin commit inicial. El shell, la solución y las cinco pruebas de arquitectura existentes se preservaron. Este encargo incorporó el informe y dos ajustes de documentación junto con la corrección del control TRX.

- `scripts/Test-TrxResult.ps1` ahora exige una única sección de resultados, contadores enteros no negativos y coherentes, al menos una prueba ejecutada y un resumen exitoso sin fallos. Admite más de cinco pruebas y admite omitidas cuando las ejecutadas aprueban.
- Se retiró el nombre transitorio de la carpeta anterior del [informe H00](../mj-h00/DELIVERY_REPORT.md), preservando su evidencia técnica. La [estrategia de QA](../../testing/TEST_STRATEGY.md) describe el control actualizado.

## Auditoría e inventario versionable

| Grupo | Archivos |
| --- | ---: |
| Configuración y documentación de raíz, incluida la solución y la licencia | 13 |
| Workflow y plantillas de GitHub | 4 |
| Documentación de arquitectura, ADR, QA, aprendizaje y entrega | 16 |
| Proyectos productivos y código del shell | 7 |
| Proyecto y pruebas xUnit | 2 |
| Script de validación TRX | 1 |
| **Total candidato para el primer commit** | **43** |

`git ls-files --cached --others --exclude-standard` enumera el inventario candidato. Se revisaron los archivos como texto UTF-8 y se escanearon patrones de tokens, credenciales, llaves privadas, correos y rutas de perfil. No se encontraron coincidencias de esos patrones, binarios ni resultados de compilación en el inventario. Se verificaron exclusiones para `bin`, `obj`, `.vs`, `artifacts`, `TestResults`, archivos personales y secretos locales. Los TRX y los binarios de esta entrega son locales y quedan ignorados.

Los cuatro proyectos productivos tienen 0 paquetes NuGet resueltos. Las 15 dependencias resueltas de pruebas declaran MIT o Apache-2.0 en sus metadatos. Se conservaron las versiones explícitas existentes. `dotnet package list --project tests/MouJig.UnitTests/MouJig.UnitTests.csproj --no-restore --vulnerable --include-transitive` terminó con código 0 y NuGet no reportó vulnerabilidades para ese grafo en los orígenes consultados.

Los nombres y namespaces de MouJig, la versión `0.1.0`, los límites de los cinco proyectos, C# 14, nullable, el SDK estable `10.0.404` y el aislamiento de WinForms coinciden con lo documentado. Se constató Visual Studio Community 2026 `18.12.12412.261`. Su compatibilidad con el objetivo .NET 10 se revisó contra la matriz de Microsoft. La apertura del diseñador dentro del IDE quedó `NOT_EXECUTED`. [Matriz de compatibilidad](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs).

## Quality gates locales

| Verificación | Estado | Evidencia |
| --- | --- | --- |
| SDK y solución | PASS | `dotnet --version` seleccionó `10.0.404`. La solución contiene cuatro proyectos de producción y uno de pruebas. |
| Restore | PASS | Los cinco proyectos se restauraron tanto en las rutas usuales como con `--artifacts-path artifacts/mj-h00-1/build`. |
| Build Release | PASS | El build aislado completó con 0 errores y 0 advertencias. |
| Pruebas Release | PASS | 5 ejecutadas y aprobadas, 0 fallidas y 0 omitidas. Evidencia en `TestResults/mj-h00-1/moujig.trx`. |
| Control TRX | PASS | Aceptó el TRX real y un caso con 8 aprobadas sobre 10 totales. Rechazó nueve casos inválidos que cubren XML, namespace, contadores, cero ejecuciones, fallos y cancelación. |
| `dotnet format MouJig.slnx --verify-no-changes --no-restore` | PASS | Código 0, sin diagnósticos. |
| Enlaces relativos y exclusiones | PASS | Se resolvieron los enlaces documentales internos. Git ignoró las rutas representativas de binarios, cachés, TRX y secretos locales. |
| Whitespace e inventario | PASS | `git diff --check` y `git diff --cached --check` con índice y objetos temporales. Se revisó el conjunto candidato sin preparar archivos en el índice real. |
| Smoke de escritorio | PASS | El WinForms del build aislado abrió `MouJig 0.1.0`. Un cierre estándar devolvió código 0 y dejó 0 procesos de ese ejecutable. La captura no mostró el contenido de la ventana con fiabilidad. |

El primer restore dentro del sandbox no pudo escribir bajo la carpeta nueva. Se completó fuera del sandbox. El primer build en `bin/Release` devolvió `MSB3027` y `MSB3021` (2 errores y 10 advertencias de reintento) por un `MouJig.exe` en uso. Se conservó ese archivo y el build de control usó una ruta aislada. La configuración de VSTest usó `VSTEST_ARTIFACTS_BASE_DIRECTORY` dentro de `artifacts/` para el entorno local.

Los comandos del build aislado se ejecutaron desde la raíz con el CLI x64 del equipo y, en MSBuild, con `--disable-build-servers -m:1`.

```powershell
dotnet restore MouJig.slnx --artifacts-path artifacts/mj-h00-1/build
dotnet build MouJig.slnx -c Release --no-restore --artifacts-path artifacts/mj-h00-1/build
dotnet test MouJig.slnx -c Release --no-build --artifacts-path artifacts/mj-h00-1/build --logger 'trx;LogFileName=moujig.trx' --results-directory TestResults/mj-h00-1
& .\scripts\Test-TrxResult.ps1 -Path .\TestResults\mj-h00-1\moujig.trx
dotnet format MouJig.slnx --verify-no-changes --no-restore
```

## Baseline Git, publicación y CI

- **Git local — PASS.** Preflight confirmó 0 commits, 0 ramas con historial, 0 remotos y un índice vacío. Los refs internos de captura son árboles y se preservaron. Se seleccionó `main` con `git symbolic-ref HEAD refs/heads/main`. El primer commit propuesto sigue siendo `chore: bootstrap MouJig .NET desktop solution`. La estrategia usa ramas `codex/mj-...`, PRs a `main` y Semantic Versioning.
- **Autoría pública — PASS.** El propietario confirmó el nombre de autoría y el correo `noreply` de GitHub. Los valores se configuraron exclusivamente en este repositorio. La configuración global se conservó. [Configuración por repositorio en GitHub](https://docs.github.com/en/account-and-profile/how-tos/email-preferences/setting-your-commit-email-address).
- **Copyright — PASS.** El propietario autorizó el año 2026 y el titular Gerardo Chavez. Se completó `LICENSE` antes de preparar el commit inicial.
- **Remoto — BLOCKED_REMOTE para publicar.** `origin` quedó configurado con la URL confirmada por el propietario. La API pública de GitHub devuelve `404 Not Found`, por lo que no se pudo verificar que el remoto sea público y esté vacío. [Repositorio indicado](https://github.com/ijchavez/moujig) · [Diagnóstico de HTTP 404](https://docs.github.com/en/rest/using-the-rest-api/troubleshooting-the-rest-api#404-not-found-for-an-existing-resource).
- **CI — NOT_EXECUTED en GitHub.** El workflow conserva runner Windows, SDK y acciones fijadas, permisos de lectura y carga de TRX. El commit evaluado, el run de GitHub Actions y su artefacto siguen pendientes del primer push autorizado. [Decisión de CI](../../adr/ADR-008-testing-and-ci.md).

## Aprendizaje y continuidad

Una rama inicial como `main` puede estar seleccionada mediante `HEAD` antes de que exista su primer commit. En .NET, `--artifacts-path` separa salidas e intermedios por proyecto y permite repetir una compilación sin tocar resultados usados por otro proceso. Se parece a dirigir el build de Maven o Gradle a un directorio de salida alternativo.

Antes de MJ-H01, conviene cerrar la licencia y autoría, ejecutar el commit inicial autorizado y verificar CI después del push. Para un eventual MJ-H01.1, registrar la evidencia de la capa de sesiones con tests de Start, Stop, cancelación y liberación de recursos antes de ampliar los escenarios en Windows.

## Verificación adicional para el cierre

La revisión técnica preliminar fue favorable. El propietario confirmó **2026** como año del copyright, a Gerardo Chavez como titular, la identidad Git local y la URL de `origin`. También autorizó explícitamente el commit inicial y la primera publicación. La comprobación del remoto es el paso pendiente para el push. El bloqueo local del ejecutable sigue abierto como incidencia y no impide publicar el código fuente si las demás verificaciones pasan.

| Verificación | Estado | Evidencia |
| --- | --- | --- |
| Build Release en la ruta habitual | FAIL | Se reintentó `dotnet build MouJig.slnx -c Release --no-restore --disable-build-servers -m:1` después de que una apertura exclusiva en modo lectura funcionó. La copia de `MouJig.exe` falló de nuevo con `MSB3027` y `MSB3021`, 2 errores y 10 advertencias de reintento. La apertura posterior en modo lectura/escritura devolvió el error Win32 32. Sigue pendiente repetir el build habitual cuando el archivo admita escritura. |
| Identificación del proceso | BLOCKED | No se encontró una instancia de MouJig ni un módulo accesible que coincidiera con el ejecutable de esa ruta. Restart Manager devolvió `ERROR_ACCESS_DENIED` al consultar `RmGetList`, y parte de los procesos no permitieron la inspección de módulos. No se pudo identificar al titular del bloqueo. Se preservaron los procesos y archivos existentes. [Documentación de Restart Manager](https://learn.microsoft.com/en-us/windows/win32/api/restartmanager/nf-restartmanager-rmgetlist) |
| Evidencia del build aislado | PASS | El ejecutable aislado y el TRX de H00.1 conservaron los mismos hashes SHA-256 antes y después del reintento. |
| Cinco pruebas de arquitectura | PASS | Reejecución desde el build Release aislado, con 5 aprobadas, 0 fallidas y 0 omitidas. El control TRX corroboró `total 5, executed 5, passed 5, failed 0`. El resultado nuevo quedó en `TestResults/mj-h00-1-final/moujig.trx`. |
| Smoke de apertura y cierre | PASS | Evidencia local de H00.1. El shell aislado abrió `MouJig 0.1.0`, recibió la solicitud estándar de cierre y terminó con código 0, sin procesos de ese ejecutable. |
| Validación visual | Inconclusa | La captura de H00.1 no confirmó el contenido de la ventana. El resultado del smoke verifica el ciclo de vida del shell. |
| Inventario y staging de ensayo | PASS | Se revisaron los 43 archivos versionables y el diff de un índice temporal. Sin binarios, diagnósticos de whitespace ni coincidencias en el escaneo de secretos, correos y rutas privadas. Durante el ensayo se mantuvo vacío el índice real. Antes del commit inicial también se comprobó el índice real con `git diff --cached --check` y un escaneo focalizado del contenido staged. |

Se documentó en la [estrategia de QA](../../testing/TEST_STRATEGY.md) y el [roadmap](../../architecture/ROADMAP.md) que los desarrolladores son responsables de los tests de unidad, arquitectura e integración de componentes. El propietario diseña e implementa el futuro framework E2E open source en C#. Sus pruebas tendrán un proyecto independiente y priorizarán la caja negra sobre el ejecutable. FlaUI y xUnit quedan como candidatos para un POC. La ejecución gráfica será local y bajo demanda. La CI automática de desarrollo, la infraestructura dedicada, los runners self-hosted y la distribución del producto quedan fuera del alcance E2E. La implementación por Codex requiere autorización específica. El cambio de H00.1 fue documental.

| Entrega Git y CI | Estado | Evidencia |
| --- | --- | --- |
| Commit inicial | PASS | `d6a305166b1409061be887379946721d8d4b4d57` en `main`, con el mensaje autorizado y los 43 archivos del árbol revisado. |
| Estado de `main` en preflight | PASS | `HEAD` apuntaba a `refs/heads/main`. El índice estaba vacío y Git confirmó 0 commits antes de preparar el baseline. |
| `origin` y primer push | BLOCKED_REMOTE | `origin` configurado. GitHub devolvió HTTP 404. El push requiere verificar visibilidad pública y ausencia de referencias remotas. |
| GitHub Actions y URL del workflow run | NOT_EXECUTED | Sin run, URL ni TRX remoto. Los resultados de pruebas citados son locales. |

La licencia y la autoría ya están verificadas localmente. La publicación y CI quedan pendientes de la comprobación del remoto.

Tras el aviso de creación del repositorio, se repitió la comprobación sin caché. La página y la API devolvieron HTTP 404. El endpoint Git de MouJig devolvió HTTP 401, mientras que un repositorio público de control respondió HTTP 200. `git ls-remote --symref origin` no pudo listar referencias sin credenciales. La visibilidad pública y la ausencia de referencias siguen sin confirmarse. [Repositorio indicado](https://github.com/ijchavez/moujig).

El SHA del bootstrap se preserva como padre del commit documental. Se comprobaron los hashes del build aislado y del TRX original.
