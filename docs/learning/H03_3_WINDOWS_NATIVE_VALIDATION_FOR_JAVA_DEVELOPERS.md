# Validación nativa de Windows para desarrolladores Java

## Del test administrado al proceso de producción

Una prueba xUnit con un doble verifica decisiones como rechazar un segundo Start mientras hay una sesión activa o mantener ocupado el slot si falla la limpieza. Es el equivalente a inyectar una implementación falsa detrás de una interfaz Java. Una prueba estructural también puede inspeccionar qué funciones importa un ensamblado. Para observar el efecto real hay que ejecutar el Release de producción, entrar en Running con los comandos usuales y medir con observadores externos. El proceso, el token, la sesión, el escritorio y las políticas de Windows forman parte de las condiciones de esa prueba. [Protocolo de H03.3](../testing/H03_NATIVE_EXECUTION_PROTOCOL.md)

## Energía y controles experimentales

Windows aplica políticas distintas según el plan, la fuente AC o batería y el estado de suspensión admitido. S3 suspende la ejecución y mantiene la memoria; S0 de bajo consumo, conocido como Modern Standby, tiene su propia política. Una solicitud SYSTEM expresa que una operación necesita que el equipo permanezca activo. DISPLAY es una solicitud separada para la pantalla. `powercfg /requests` permite observar el registro y la liberación en el host cuando el observador tiene privilegios suficientes. El Release conserva su token estándar. [Decisión de integración nativa](../adr/ADR-004-native-windows-integration.md)

La prueba de suspensión automática necesita un control sin solicitud que efectivamente suspenda la máquina, un período comparable con Keep Awake en Running y un control después de Stop. Un temporizador AC en cero impide usar esa configuración como control. Las solicitudes de otros programas pueden explicar que el equipo permanezca activo. Bloquear sesión, suspender explícitamente y apagar son transiciones distintas, cada una con autorización y recuperación propias. Después de una transición se vuelven a medir el estado del proceso y las solicitudes efectivas.

## Movimiento, coordenadas y DPI

La coordenada del escritorio virtual puede ser negativa a la izquierda o por encima del origen del monitor principal. Una caja que envuelve todo el escritorio también puede contener huecos. Windows combina movimiento relativo con la velocidad del puntero, la aceleración y el confinamiento. El mismo desplazamiento nominal de entrada puede producir deltas físicos distintos. El DPI efectivo indica la escala que el sistema expone a la ventana o monitor. Una medición registra la DPI, X/Y inicial y final, actividad humana y condiciones de elegibilidad, con un intervalo completo después de Stop. El contador de inactividad aporta evidencia temporal. Las coordenadas pasivas aportan evidencia de desplazamiento. Entre el muestreo y la inserción, Windows puede cambiar el puntero, el confinamiento o la disposición de pantallas. La heurística geométrica reduce ese riesgo. [Matriz nativa histórica](../testing/NATIVE_VALIDATION_MATRIX.md)

## Token, cuenta, sesión e inicio de Windows

El token lleva la identidad, sus grupos, privilegios y nivel de integridad. Dos procesos de la misma cuenta pueden vivir en sesiones diferentes. La instancia única de MouJig usa un mutex asociado a la cuenta y sesión. El named pipe añade una ACL, una restricción de red y una comprobación de sesión antes de procesar Restore. La prueba en Windows observa si instancias reales se restauran donde corresponde y si vuelven a operar después de que una solicitud expira. Los resultados simulados reducen la superficie que hay que investigar y la prueba dinámica aporta evidencia sobre la aplicación de la política de Windows. [Modelo de amenazas](../architecture/THREAT_MODEL.md)

Explorer procesa la entrada por usuario de inicio y lanza el programa en el entorno del nuevo inicio de sesión. Sobrescribir `LOCALAPPDATA` en el entorno de un proceso hijo sirve para un arranque directo de laboratorio. Explorer utiliza su propio entorno. Una cuenta Windows dedicada permite aislar la prueba de inicio con su LocalAppData real, verificar el arranque Stopped y restaurar la entrada original. [Decisión de inicio](../adr/ADR-012-windows-startup.md)

## Perfilado y evidencia

La CPU acumulada del proceso dividida por el tiempo transcurrido aproxima la ocupación de un núcleo lógico. Dividir otra vez por la cantidad de procesadores lógicos la normaliza respecto del host. Working set mide memoria residente, private bytes mide memoria privada comprometida, y USER y GDI cuentan recursos gráficos con ciclos de vida propios. El recolector también usa CPU. Registrar su costo, la carga del host y los intervalos reales permite interpretar el resultado sin comparar como equivalentes dos cargas distintas. La comparación a corto plazo muestra tendencias observadas dentro de la ventana. La retención GDI y el comportamiento de larga duración mantienen sus propias verificaciones. [Método de medición](../testing/PERFORMANCE_MEASUREMENT_PROTOCOL.md)
