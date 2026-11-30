# Interoperabilidad de Mouse Jiggler para desarrolladores Java

## Structs y layout de memoria

Windows recibe un bloque `INPUT` cuyo primer campo es un `DWORD` de 32 bits. La estructura contiene una unión de C que ocupa el espacio y respeta la alineación de su miembro más grande. En este binding solo se usa el miembro de mouse. El tipo anidado `MouseInput` tiene cinco campos de 32 bits y un `ULONG_PTR`, representado por `nuint`. En x64 este último campo empieza en el byte 24 debido al relleno de alineación.

```csharp
[StructLayout(LayoutKind.Sequential)]
internal struct Input
{
    public uint Type;
    public InputData Data;
}

[StructLayout(LayoutKind.Explicit)]
internal struct InputData
{
    [FieldOffset(0)] public MouseInput Mouse;
}
```

`Sequential` conserva el orden de campos y deja al runtime calcular alineación y relleno. `Explicit` permite asignar offsets individuales. En x64 `Data` empieza en el byte 8 y el total ocupa 40 bytes. En Java, los campos de un objeto o un `record` no conforman por sí solos una estructura C. Con la API Foreign Function & Memory se puede describir la ABI con `MemoryLayout.structLayout`, `unionLayout`, un `MemorySegment` y el relleno correspondiente. [Binding de MouJig](../../src/MouJig.Infrastructure.Windows/NativeMouseInput.cs) · [Pruebas de layout](../../tests/MouJig.UnitTests/WindowsInteropTests.cs) · [Java Foreign Function & Memory API](https://docs.oracle.com/en/java/javase/22/core/foreign-function-and-memory-api.html)

## Marshalling y errores Win32

`LibraryImport` genera el puente P/Invoke durante la compilación. El argumento `in Input` entrega la estructura por referencia y `Marshal.SizeOf<Input>()` obtiene el tamaño que espera Windows. Los `BOOL` de las funciones de consulta se declaran con `UnmanagedType.Bool` para representar el entero de 32 bits de Win32. El nombre de escritorio se lee en un búfer UTF-16 de pila que queda fijo durante la llamada. `GetThreadDesktop` devuelve un handle prestado cuyo cierre corresponde a Windows. En Java se puede usar un `Linker` con un `FunctionDescriptor` para enlazar la función nativa y un `Arena` para acotar la vida de un búfer.

```csharp
[LibraryImport("user32.dll", SetLastError = true)]
private static partial uint SendInput(uint count, in Input input, int size);
```

`SendInput` devuelve cuántos eventos insertó. El binding recupera `Marshal.GetLastPInvokeError()` en la misma invocación si el conteo difiere de uno. `SetLastError = true` hace que el puente preserve el error incluso cuando la transición entre código administrado y nativo implica otras llamadas. El valor cero puede venir sin diagnóstico y el código no identifica un bloqueo por UIPI. La estrategia convierte la inserción fallida en `Win32Exception`. Un conteo mayor que el solicitado se trata como una respuesta inválida. `SessionEngine` deja el fallo en el snapshot. En Java, un downcall también requiere comprobar el retorno y capturar el estado nativo con el mecanismo de la plataforma. [Guía .NET de interop](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices) · [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput)

## Temporización y dobles

`RunAsync` espera con `Task.Delay(_options.Interval, _timeProvider, cancellationToken)` y aguarda el intento antes de armar otra espera. `SessionEngine` posee el plazo máximo y la señal de cancelación. Una invocación nativa ya iniciada debe devolver el control. La tarea de Run representa también ese trabajo en curso, por lo que el motor puede esperar su finalización antes de Stop. En Java, una alternativa es encadenar tareas de un `ScheduledExecutorService` y coordinar la cancelación y terminación a través de un `Future` o una señal explícita. Interrumpir el hilo no garantiza interrumpir una llamada Win32.

`MouseDouble` implementa `IMouseInput` y devuelve estados de actividad, coordenadas y conteos preparados por la prueba. `SchedulingClock` envuelve un `FakeTimeProvider` y avisa cuando se registra cada espera. Así las pruebas avanzan el tiempo virtual o bloquean una llamada del doble hasta que el test comprueba Stop. El equivalente en Java es inyectar una interfaz de operaciones y un scheduler controlado. Inyectar solo `java.time.Clock` permite controlar lecturas de tiempo, pero no controla un scheduler real. [Estrategia](../../src/MouJig.Infrastructure.Windows/MouseJigglerStrategy.cs) · [Pruebas con dobles](../../tests/MouJig.UnitTests/MouseJigglerStrategyTests.cs)

## Límites observables

El conteo de inserción no mide píxeles. Windows puede transformar un delta relativo según la configuración del puntero y los límites del escritorio. `GetLastInputInfo` ofrece un indicio de actividad de la sesión, que también puede incluir eventos sintéticos. La actividad o el escritorio pueden cambiar entre la última lectura y `SendInput`. Los dobles verifican la decisión de omitir o enviar, y la inspección del assembly verifica las declaraciones. Windows 11 x64 con usuario estándar sigue siendo necesario para comprobar comportamiento real, incluidos monitores con DPI mixto, bloqueo y entrega de eventos ya aceptados. [ADR-004](../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision) · [Procedimiento controlado](../testing/TEST_STRATEGY.md#owner-approved-windows-check)
