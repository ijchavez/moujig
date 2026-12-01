# MJ-H02.1 — WinForms para desarrolladores Java

## El bucle de mensajes y los controles

`Program.Main` configura la aplicación y ejecuta `System.Windows.Forms.Application.Run(new MainForm(session))`. Esa llamada mantiene activo el bucle que recibe mensajes de Windows, despacha eventos de teclado y pintura, y ejecuta continuaciones de la UI. El atributo `[STAThread]` fija el modelo de apartamento del hilo de entrada. En Swing la comparación útil es el Event Dispatch Thread. En JavaFX es el Application Thread. El modelo STA también cubre la interacción con componentes COM de Windows.

`MainForm` es una ventana principal, comparable a un `JFrame` o un `Stage`. Contiene controles WinForms como `Label`, `ComboBox`, `CheckBox` y `Button`. Los controles exponen propiedades y eventos. El formulario toma las selecciones de los `ComboBox` y del checkbox para construir un `SessionSettings` inmutable. Esas selecciones son estado de presentación hasta que el usuario solicita iniciar una sesión.

## Clases parciales, Designer y layout

`MainForm.cs` y `MainForm.Designer.cs` declaran `partial class MainForm`. El compilador los reúne en un único tipo. `InitializeComponent()` crea controles, configura propiedades y conecta eventos. El constructor público permite abrir la superficie en el diseñador. La sobrecarga interna recibe `DesktopSession` cuando inicia el ejecutable. Es una separación parecida a la de un formulario generado por un editor visual de Swing y sus listeners, o a la de una vista FXML con su controlador. En WinForms ambos archivos pertenecen al mismo tipo.

`TableLayoutPanel` organiza los controles en filas y columnas, como un `GridBagLayout` o un `GridPane`. `Dock` ajusta un control al borde o al área disponible de su contenedor. `Anchor` define a qué bordes conserva su distancia al redimensionar. La tabla principal ocupa el ancho del panel de desplazamiento. La configuración de los modos reserva una altura común. El botón y el footer conservan su posición al alternar entre modos. La ventana deja que los controles escalen con DPI y que el panel permita desplazarse en tamaños reducidos.

## Eventos y asincronía

La asignación `SessionActionButton.Click += SessionActionButton_Click` registra un delegado, similar a agregar un `ActionListener`. El controlador es `async void` porque WinForms exige esa firma para el evento. Los métodos que coordinan una operación devuelven `Task` o `Task<bool>` para que quien los llama pueda esperar y observar el resultado. En el controlador, el patrón entregado es:

```csharp
Task action = session.ExecuteActionAsync(command, ReadSettings());
RenderSession();
await action;
```

El comando conserva la intención que mostraba el botón. Por ejemplo, si la sesión venció entre el último refresco y un clic en Stop, el comando se omite y jamás se convierte en Start. `await` devuelve el control al bucle mientras la tarea está pendiente y reanuda el controlador en el contexto WinForms. Se parece a continuar un `CompletableFuture` en el EDT con `SwingUtilities.invokeLater` o con `Platform.runLater` en JavaFX. `async` por sí solo no crea un hilo. Los adaptadores programan en el thread pool las llamadas síncronas a Windows.

## Estado, composición y recursos

`Program.Main` crea un único `SessionEngine` y entrega los constructores de estrategias a `DesktopSession`. Al iniciar, la configuración se traduce al modo, la duración y las opciones inmutables de la estrategia. El motor reserva la sesión antes de llamar a la estrategia. `GetStatus()` toma una muestra coherente del estado y la disponibilidad. La interfaz usa esa muestra para el texto, el icono, el tiempo, el error y la habilitación de los controles. Un `System.Windows.Forms.Timer` solicita el refresco en el hilo gráfico. La duración de sesión y los intervalos los controlan el motor y la estrategia.

`FormClosing` permite cancelar temporalmente el cierre con `e.Cancel = true`. El formulario espera el resultado de `DesktopSession.CloseAsync`. Cuando el cierre se confirma, `Task.Yield()` permite terminar el evento original antes de llamar a `Close()` otra vez. Si hubo un fallo de limpieza, el motor conserva el bloqueo y la persona decide si salir después de ver la advertencia. El contenedor de componentes dispone el timer con el formulario. `Dispose` cumple un papel similar al de `AutoCloseable`. La liberación de energía y la finalización del trabajo nativo se esperan mediante el contrato asíncrono de la sesión.

Para recorrer el código, empezá por [Program.cs](../../src/MouJig.Desktop/Program.cs), seguí con [MainForm.cs](../../src/MouJig.Desktop/MainForm.cs) y [DesktopSession.cs](../../src/MouJig.Desktop/DesktopSession.cs), y compará el cierre con las [pruebas de coordinación](../../tests/MouJig.UnitTests/DesktopSessionTests.cs).
