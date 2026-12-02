# MJ-H02.2 — Bandeja, instancia única e IPC para desarrolladores Java

`NotifyIcon` registra un icono con el shell de Windows. `ContextMenuStrip` modela sus comandos. Se parece a `TrayIcon` y `PopupMenu` de AWT. Windows puede colocar el icono en el panel de desbordamiento. Minimizar oculta el formulario y le quita su entrada de la barra. El formulario, sus selecciones y el motor siguen vivos. Restaurar muestra ese mismo formulario.

El bucle de mensajes de WinForms distribuye eventos de ventana y bandeja en el hilo STA. Los dos puntos de entrada usan el mismo `DesktopSession`. Start toma las selecciones vigentes de la ventana. Exit reutiliza `FormClosing`, que puede cancelar el cierre provisionalmente mientras espera la limpieza. El bucle sigue atendiendo mensajes durante la espera asíncrona.

`Mutex` tiene alcance entre procesos. En este caso, su nombre y sus permisos distinguen el usuario y la sesión de Windows. El hilo que adquiere el mutex lo libera al finalizar. Si termina de manera inesperada, Windows permite recuperar el mutex abandonado. Es un concepto más cercano a un bloqueo de archivo entre JVM que a `synchronized`, que coordina hilos de una sola JVM.

Una segunda instancia abre un canal local con nombre, envía un byte y espera una confirmación acotada. El servidor valida la sesión y despacha la restauración con `InvokeAsync`. Es parecido a usar `SwingUtilities.invokeLater` para volver al Event Dispatch Thread. La confirmación indica que la ventana se restauró. Windows decide si también le entrega el foco.

Al terminar el bucle de mensajes, los bloques `using` cancelan y liberan el canal, quitan el icono de la bandeja, disponen el menú y los iconos, y liberan el mutex. Se parece a `try-with-resources`. La finalización de estrategia se espera antes de cerrar la ventana. La liberación de recursos de presentación se hace después. [Código de entrada](../../src/MouJig.Desktop/Program.cs) · [Bandeja](../../src/MouJig.Desktop/SessionTray.cs) · [Decisión de instancia única](../adr/ADR-010-single-instance-and-desktop-lifetime.md)
