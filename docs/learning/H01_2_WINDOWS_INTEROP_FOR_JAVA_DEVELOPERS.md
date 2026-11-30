# Interop con Windows para desarrolladores Java

`KeepAwakeStrategy` ejecuta código administrado por .NET. El runtime controla objetos, tareas, excepciones y memoria administrada. `Kernel32.dll` ejecuta código nativo de Windows con su propia ABI, la convención binaria que define cómo pasar argumentos y devolver resultados. La separación se parece a la de código Java y una biblioteca llamada mediante JNI o la API Foreign Function & Memory (FFM). El GC entiende la referencia administrada al handle, mientras que Windows controla el objeto al que ese handle apunta.

## P/Invoke y marshalling

En `NativePowerRequests`, `LibraryImport` genera al compilar el código que llama a la DLL. `DllImport` permite declarar las mismas llamadas con marshalling preparado por el runtime. La declaración del binding de MouJig expresa la ABI y la política de errores en el código fuente.

```csharp
[LibraryImport("kernel32.dll", SetLastError = true)]
[return: MarshalAs(UnmanagedType.Bool)]
private static partial bool PowerSetRequest(SafePowerRequestHandle request, PowerRequestType type);
```

Marshalling es la adaptación entre representaciones. El `BOOL` de Win32 ocupa 32 bits y `MarshalAs` hace explícita su conversión a `bool`. `PowerRequestType` usa valores enteros que coinciden con el enum de Windows. El stub pasa el valor del handle y mantiene una referencia de uso durante la llamada. Con Java FFM se describe el layout de los parámetros con un descriptor de función y el handle se representa con tipos de memoria nativa. JNI suele delegar estas conversiones a un puente compilado.

`PowerCreateRequest` recibe un `REASON_CONTEXT`. `ReasonContext` usa layout secuencial y `ReasonData` superpone dos miembros en el offset cero, como una unión de C. Aunque la aplicación usa el motivo simple, el miembro detallado determina el tamaño de la unión. `fixed (char* reason = Reason)` mantiene el texto UTF-16 en una dirección estable durante la llamada. La prueba de layout verifica tamaños y offsets administrados. Una ejecución controlada en Windows verifica el cruce de la ABI y el diagnóstico que ve el sistema.

## Handles y propiedad de recursos

Un `HANDLE` es un identificador opaco. MouJig lo usa para nombrar la solicitud de energía ante Windows y lo cierra una vez terminada la sesión. Un handle inválido al crear se detecta con `SafeHandleMinusOneIsInvalid`. `SafePowerRequestHandle` adapta `SafeHandle` para que `ReleaseHandle` invoque el cierre una sola vez y guarde el código de error si falla.

Hay dos obligaciones distintas. Cada `PowerSetRequest` que tuvo éxito crea un incremento que requiere su `PowerClearRequest`. Cada `PowerCreateRequest` exitoso crea un handle que requiere `CloseHandle`. `KeepAwakeStrategy` marca `_systemSet` y `_displaySet` después de sus respectivas llamadas. Si falla la segunda, `Release` intenta limpiar solamente el incremento del sistema y cerrar el handle. Si falla un clear, los demás intentos siguen su curso. El `SessionEngine` espera esos resultados antes de informar el fin de Stop.

`IDisposable` se parece a `AutoCloseable` y `using` a `try` con recursos. `SafeHandle` implementa el contrato síncrono y proporciona una finalización de respaldo. En esta estrategia, `StopAsync` coordina la limpieza de una sesión después del trabajo. El handle por sí mismo no necesita `IAsyncDisposable`, que corresponde cuando la liberación exige `await` y se consume con `await using`. Java puede representar cleanup asíncrono explícito con un `CompletionStage`, mientras que `AutoCloseable.close()` es síncrono.

## Errores y cancelación

Win32 comunica errores con un retorno que depende de la función. La creación usa `INVALID_HANDLE_VALUE` y `PowerSetRequest`, `PowerClearRequest` y `CloseHandle` devuelven `BOOL`. `SetLastError = true` conserva el código extendido, que `Marshal.GetLastPInvokeError()` lee tras el fallo. La traducción a `Win32Exception` mantiene el código disponible para el llamador.

`Dispose()` devuelve `void`. Por eso `CloseChecked()` llama a `Dispose()` y consulta el error que registró `ReleaseHandle`. El cierre controlado se ejecuta después de que el motor espera el trabajo y las llamadas que usaban el handle. Una falla de limpieza conserva el diagnóstico y evita iniciar otra sesión sobre ese motor. Con JNI o FFM, el adaptador Java también tendría que respetar el valor de retorno y capturar el error antes de que otra llamada al sistema lo sobrescriba.

`CancellationToken` es una señal cooperativa. `Acquire` observa el token entre llamadas a Windows. `RunAsync` usa `Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)` para esperar la señal sin ocupar un hilo. Una llamada nativa que ya empezó completa antes del cleanup. La duración máxima la aplica `SessionEngine` y el Stop exitoso confirma que la limpieza terminó.

[Decisión de integración](../adr/ADR-004-native-windows-integration.md) · [Contrato de sesión](../architecture/SESSION_LIFECYCLE.md) · [Recomendaciones de interop de .NET](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices)
