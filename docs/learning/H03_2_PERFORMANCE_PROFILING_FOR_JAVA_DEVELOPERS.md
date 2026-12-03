# Perfilado de rendimiento en MouJig para desarrolladores Java

## Tiempo de CPU y tiempo transcurrido

`Process.TotalProcessorTime` acumula el tiempo que el sistema operativo asignó a los hilos del proceso. `Stopwatch` mide el intervalo monotónico entre dos lecturas. Una aplicación que espera mensajes o timers acumula poco tiempo de CPU durante muchos segundos reales. Si usa dos núcleos de forma simultánea, puede acumular dos segundos de CPU en un segundo real.

Para cada par de muestras, el porcentaje equivalente a un núcleo es 100 por el incremento de CPU dividido por el intervalo de `Stopwatch`. Dividir ese resultado por los procesadores lógicos da el porcentaje normalizado del equipo. Por ejemplo, 0,2 segundos de CPU durante un segundo son 20% de un núcleo y 0,625% en un equipo de 32 procesadores lógicos. En Java, `System.nanoTime()` cumple el papel del reloj monotónico. Las métricas de CPU del proceso pueden obtenerse del sistema operativo o de un MXBean compatible. [Protocolo](../testing/PERFORMANCE_MEASUREMENT_PROTOCOL.md)

## Working set, private bytes, GC y JIT

El **working set** cuenta páginas del proceso residentes en RAM e incluye páginas compartidas. **Private bytes** mide memoria virtual comprometida para uso privado del proceso, incluidas páginas que pueden estar fuera de RAM. El límite aspiracional de MouJig usa 50.000.000 bytes. El tamaño del heap administrado es una tercera magnitud y se debe medir con datos del runtime.

El GC responde a las asignaciones y a la presión de memoria. Puede conservar segmentos para reutilizarlos en asignaciones futuras. Al abrir una ventana o ejecutar un flujo por primera vez también se pueden cargar ensamblados, compilar métodos mediante JIT, crear cachés y reservar recursos nativos. El calentamiento ayuda a separar parte de ese efecto de la ventana estable. Las repeticiones muestran cuánto depende el resultado de iniciar un proceso nuevo. Medir después de un `GC.Collect()` daría condiciones distintas de las que encuentra el usuario.

En Java ocurre algo similar. La JVM mantiene heap, metaspace y caché de código, y su JIT puede recompilar métodos durante el calentamiento. JFR o Native Memory Tracking pueden ayudar a explicar cambios en la JVM. Para comparar huella total de ambos runtimes conviene empezar por las mismas métricas del sistema operativo y medir las fases por separado.

## Handles, GDI y USER

Los handles identifican recursos que Windows administra, como archivos, pipes, mutex y objetos de proceso. Los contadores gráficos son independientes. GDI cubre recursos de dibujo como fuentes, bitmaps, brushes y pens. USER cubre recursos de interfaz como ventanas, menús e iconos. El colector usa `GetGuiResources` sobre el PID de prueba para leer los dos contadores gráficos. El método mide objetos del proceso completo. Para atribuir un aumento a un componente se necesita una secuencia que aísle la operación, como abrir Settings y volver a medir después de Cancel.

En MouJig los diálogos disponen sus fuentes, MainForm libera el bitmap de la acción y SessionTray mantiene una caché de iconos que dispone al salir. Un salto inicial que se estabiliza puede reflejar reutilización. Un contador que aumenta con cada ciclo equivalente requiere investigación. En Java también conviene cerrar archivos y recursos nativos explícitamente con `try` con recursos. Swing y AWT pueden mantener peers nativos cuya vida excede la de una referencia Java. [MainForm.cs](../../src/MouJig.Desktop/MainForm.cs) · [SessionTray.cs](../../src/MouJig.Desktop/SessionTray.cs) · [GetGuiResources](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getguiresources)

## Temporizador y capacidad de respuesta

El timer WinForms de 250 ms programa eventos en el hilo UI. Su frecuencia real depende del bucle de mensajes y de la carga del equipo. El temporizador de presentación es independiente del intervalo de Mouse Jiggler. Cada `RenderSession` obtiene la presentación vigente. `SessionTray` descarta un valor igual y evita reemplazar el icono si su estado visual sigue siendo el mismo.

Para medir el hilo UI, la sonda toma un timestamp en otro hilo y registra el tiempo hasta que se ejecuta una acción despachada con `InvokeAsync`. En Java se puede observar de forma parecida con `SwingUtilities.invokeLater` y `System.nanoTime()`. Una limpieza asíncrona puede durar más que un despacho, mientras la ventana sigue procesando mensajes. Es útil medir por separado la entrada al trabajo, la espera cooperativa y la actualización después de que se libera la señal. [MainForm.cs](../../src/MouJig.Desktop/MainForm.cs) · [ManagedProfile.cs](../../tools/performance/ManagedProfile.cs)

## Percentiles y repetibilidad

La mediana resume una muestra típica. El P95 de rango más cercano es el valor ordenado en la posición que resulta de redondear hacia arriba 0,95 por la cantidad de observaciones. El máximo conserva los picos. Con pocas observaciones el P95 puede coincidir con el máximo. El promedio de CPU de una ventana usa tiempo CPU total dividido por todo el tiempo transcurrido medido, lo que da a cada intervalo un peso acorde a su duración. Conservar los datos, los PID, la versión, la apariencia, la visibilidad y la carga del equipo permite comparar sobre las mismas condiciones. [Matriz de rendimiento](../testing/PERFORMANCE_RESOURCE_MATRIX.md)
