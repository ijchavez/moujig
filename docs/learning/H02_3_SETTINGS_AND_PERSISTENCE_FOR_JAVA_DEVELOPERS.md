# H02.3 — Settings y persistencia para desarrolladores Java

## Records, validación e identidad

`Preferences` agrupa las preferencias generales y un `SessionSettings`. Un `record` de C# compara sus componentes por valor, como un `record` de Java. La expresión `with` crea otra instancia con cambios puntuales. Los componentes también deben ser inmutables para que una copia superficial sea suficiente. `SessionSettings` valida las opciones admitidas y, al iniciar, crea las opciones inmutables que usa el motor. Una duración `TimeSpan?` puede valer `null` para indicar que el usuario detendrá la sesión. En Java se suele expresar con `Duration` y un contrato explícito para la ausencia.

## JSON y LocalApplicationData

`PreferencesStore` usa `System.Text.Json`, incluido en .NET. Cumple el papel de un mapeador como Jackson en una aplicación Java. El sobre contiene la versión del esquema y el modelo define los campos. Primero se inspecciona la versión. Después se deserializan y validan los valores completos. La configuración rechaza propiedades ajenas, campos obligatorios ausentes y propiedades duplicadas. El archivo se ubica en `%LOCALAPPDATA%\MouJig\settings.json`, con el directorio conocido de Windows como respaldo si la variable no ofrece una ruta absoluta.

## Escritura segura y concurrencia

Una escritura toma un `FileStream` exclusivo sobre el archivo de bloqueo y vuelve a comparar la revisión del JSON. Luego escribe en un temporal vecino, vacía los búferes con `Flush(true)` y lo publica con `File.Replace` o `File.Move`. En Java, los equivalentes conceptuales son `FileChannel`, `force` y un movimiento en el mismo sistema de archivos con semántica compatible con el proveedor. La versión del archivo evita perder cambios cuando dos sesiones Windows del mismo usuario comparten LocalAppData.

`using` delimita la propiedad del archivo de bloqueo y el temporal con `IDisposable`. Su equivalente habitual es `try-with-resources` y `AutoCloseable`. Si se interrumpe el trabajo antes del reemplazo, el JSON previo sigue disponible. El código intenta eliminar el temporal y libera el bloqueo al salir del ámbito.

## Registro, Win32 y propiedad de recursos

`StartupRegistration` revisa y cambia el valor propio de `HKCU Run` con `Microsoft.Win32.Registry`. Cada `RegistryKey` se libera con `using`. `NativeHotkeys` usa `LibraryImport` para generar las llamadas a User32, un papel similar al de JNI o la API Foreign Function & Memory para invocar bibliotecas nativas desde Java. Windows envía `WM_HOTKEY` a `HotkeyWindow`; la ventana compara el identificador y la combinación antes de llamar al mismo comando Start/Stop que el resto de la UI.

`GlobalHotkey` conserva los identificadores adquiridos y los libera al deshabilitar, sustituir o disponer el objeto. El coordinador aplica los cambios de Windows antes de confirmar el JSON y compensa si falla el guardado. El resultado de la compensación puede quedar visible como un error independiente. [Persistencia](../adr/ADR-011-local-preferences.md) · [Inicio con Windows](../adr/ADR-012-windows-startup.md) · [Atajos globales](../adr/ADR-013-global-shortcut.md)
