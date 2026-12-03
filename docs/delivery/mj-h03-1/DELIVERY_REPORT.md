# MJ-H03.1 — Auditoría de confiabilidad, concurrencia y seguridad

El 3 de diciembre de 2026 se verificó la base autorizada `3e5b5105566863d5ab3eeb54fcf0cd6d97622c42`. Corresponde al merge de la PR #11 y su ejecución de Windows CI concluyó con éxito. La rama `codex/mj-h03-1-reliability-concurrency-security` parte de ese commit. El propietario aprobó el freeze R1.1 y el issue #8 conserva el backlog posterior a 1.0. [PR #11](https://github.com/ijchavez/moujig/pull/11) · [CI del merge](https://github.com/ijchavez/moujig/actions/runs/47110592052) · [Issue #8](https://github.com/ijchavez/moujig/issues/8)

## Hallazgos y correcciones

| ID | Severidad | Evidencia y tratamiento |
| --- | --- | --- |
| REL-01a | Medium | Un reloj de prueba que fallaba al congelar el tiempo impedía señalar el Stop explícito o llegar a la limpieza al finalizar naturalmente. Ahora se registra el fallo y se completa el drenaje y la limpieza cooperativa. El estado Faulted informa el error y la readmisión sigue dependiendo de la limpieza. |
| SEC-01a | Medium | Una solicitud Restore válida con un fallo simulado del despacho a la ventana terminaba el listener y la excepción reaparecía al disponerlo. Ahora el fallo queda limitado a esa conexión. La regresión verifica que el mismo listener puede atender el siguiente Restore. |
| SEC-02a | Low | El lector aceptaba un desplazamiento escrito como texto debido a la configuración web de JSON. Ahora exige un número JSON y aplica el flujo de recuperación existente si el archivo es inválido. El escritor siempre emitió el número, por lo que los archivos producidos por MouJig conservan su compatibilidad. |

La ejecución dirigida obtuvo **7 aprobados y 4 fallidos** antes de los cambios de producción. Los cuatro fallos fueron los dos caminos de cierre con fallo del reloj, el despacho Restore y el desplazamiento entrecomillado. La misma selección obtuvo **11 de 11** después. La suite completa agregó 11 casos, incluidos expiración frente a Stop, recuperación tras un reemplazo de archivo fallido, límite de tamaño y fallos de compensación o liberación de integraciones. La auditoría no identificó hallazgos confirmados Critical ni High. [Matriz](../../testing/RELIABILITY_SECURITY_MATRIX.md) · [Registro de riesgos](../../testing/H03_RISK_REGISTER.md)

## Gates locales

| Gate | Resultado observado |
| --- | --- |
| Entorno y restore | Windows x64 build 26300 y SDK .NET 10.0.404. Restore exitoso con el SDK instalado. |
| Build y suite Release | Build sin advertencias ni errores. Suite final: **182 aprobados, 0 fallidos, 0 omitidos**. Los **171 nombres** del baseline coinciden por comparación de ambos TRX y se agregaron 11. El validador del repositorio aprobó ambos TRX completos. |
| Formato y diferencias | `dotnet format --verify-no-changes --no-restore` pasó. `git diff --check` pasó. |
| Dependencias y acciones | Cero paquetes directos o transitivos en los cuatro proyectos productivos. La consulta de advisories de NuGet no informó hallazgos en el grafo evaluado, incluidas las dependencias de pruebas. Los tres pins de Actions se verificaron contra sus repositorios de origen. |
| Interop y diseño | Las pruebas estructurales y la inspección de código confirmaron 19 importaciones. Los once ICO y el Brand Kit coinciden con la base aprobada. El SHA-256 del ZIP es `6d27416c68899db0e40fcd99de21e6d9d5cf1ad06ea4a5e6c54dfabf45ac278f`. |
| Enlaces | Se comprobaron 392 referencias locales, incluidos 47 anchors Markdown. Las 109 páginas externas respondieron HTTP 200 con HEAD o GET. |

Los resultados locales quedan en `TestResults/mj-h03-1` como `baseline.trx`, `before-fixes.trx`, `after-fixes.trx` y `moujig.trx`. La señal de CI de la rama y la Draft PR corresponde al commit publicado y se verifica en GitHub antes de declarar la rama lista para revisión.

## Límites y etapas siguientes

Se reutilizaron DI-01 a DI-04 y las conclusiones de REV-26 y REV-27. Se usaron dobles para movimiento, energía, startup y registro de atajos. Las pruebas de IPC usaron mutex y pipes temporales propios. La revisión de privacidad y del límite de cuenta y sesión es estática o de componente.

- **H03.2** conserva REV-21, REV-23, CPU, capacidad de respuesta, working set, private bytes, handles, GDI, USER y tendencias. El build local pasó y la causa de REV-23 sigue sin confirmarse.
- **H03.3** conserva REV-24, KA-09, KA-10, MJ-06 y MJ-07, suspensión automática, inicio efectivo con Windows, Release offline y validaciones nativas y de hardware.
- **H03.4** conserva los soak tests de 8 y 24 horas.
- **H03.5** consolida la evidencia y cierra los riesgos.

El código conserva el comportamiento motion-only, el contrato del freeze y la operación Restore como único mensaje IPC. Las comprobaciones de actividad y escritorio de Windows dejan una ventana entre el último muestreo y la inserción. El modelo de amenazas documenta ese límite y el comportamiento esperado frente a cambios externos de archivos o registro. [Freeze](../../design/DESKTOP_UI_FREEZE_R1_1.md) · [Modelo de amenazas](../../architecture/THREAT_MODEL.md) · [Roadmap](../../architecture/ROADMAP.md) · [Guía para desarrolladores Java](../../learning/H03_1_CONCURRENCY_AND_RELIABILITY_FOR_JAVA_DEVELOPERS.md)
