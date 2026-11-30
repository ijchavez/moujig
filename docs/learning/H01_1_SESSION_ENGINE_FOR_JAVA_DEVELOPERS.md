# Motor de sesiones en C# para desarrolladores Java

## Modelo y contrato

`SessionMode` y `SessionState` son enums, como en Java. Un enum de C# puede recibir por conversión un valor numérico sin nombre. Por eso `SessionOptions` usa `Enum.IsDefined` antes de aceptar un modo.

`SessionOptions` es un record sellado con propiedades de solo lectura y validación en el constructor. Se parece a un record de Java y concentra invariantes como la duración máxima válida. `SessionSnapshot` también es un record. `with` crea una copia con valores actualizados, como cuando construís un nuevo record de Java a partir del estado anterior. El motor comparte la configuración validada durante toda la sesión.

`ISessionStrategy` es una interfaz y separa tres operaciones concretas. Se parece a una interfaz Java con métodos que devuelven `CompletionStage<Void>`. La aplicación recibe las estrategias de cada modo y las pruebas inyectan dobles.

## Asincronía y tiempo

```csharp
Task work = session.Strategy.RunAsync(token);
await SettlePhaseAsync(session, work, deadline).ConfigureAwait(false);
```

`Task` representa una operación que puede terminar más adelante. `Task<bool>` lleva un resultado, parecido a `CompletableFuture<Boolean>`. El compilador transforma `async/await` en una máquina de estados. Esperar la tarea libera el hilo mientras el trabajo está pendiente. `ConfigureAwait(false)` permite continuar sin depender del contexto de llamada. Una continuación tampoco garantiza un hilo nativo específico.

`CancellationToken` comunica una solicitud y la estrategia coopera observando el token. En Java se parece a una señal de cancelación combinada con `Future.cancel`, con la diferencia de que el motor de C# no interrumpe el hilo. `StopAsync` espera la tarea de trabajo incluso después de pedir cancelación y recién entonces espera el cleanup.

`TimeProvider.GetTimestamp()` y `GetElapsedTime()` sirven para intervalos, como `System.nanoTime()`. La hora de calendario, como la de `java.time.Clock`, describe otra cosa. `Task.Delay` con el mismo proveedor activa el plazo sin polling. El setup y la limpieza quedan fuera del tiempo de ejecución acumulado.

## Propiedad de recursos y concurrencia

El lock del motor protege el estado y la reserva de una única sesión, como una región corta con `synchronized` o `ReentrantLock` en Java. Las tareas de estrategia y los callbacks de cancelación se ejecutan fuera de esa región. `TaskCompletionSource` permite completar una tarea desde otra parte del motor, como llamar a `complete` sobre un `CompletableFuture`. Las continuaciones se programan de forma asíncrona.

El motor posee y libera su `CancellationTokenSource`. La estrategia posee los recursos de su modo y los libera con `StopAsync`, incluso tras un inicio parcial. Es parecido a separar coordinación y `AutoCloseable`, con la diferencia de que la liberación puede ser asíncrona. Si la estrategia no confirma la liberación, el motor mantiene el fallo y rechaza otro Start.

## Dobles deterministas

`SessionEngineTests` controla el orden con señales `TaskCompletionSource`. Por ejemplo, una prueba mantiene la estrategia en ejecución aun después de observar la cancelación y confirma que dos Stop esperan la misma limpieza. `FakeTimeProvider.Advance` permite probar un vencimiento en segundos virtuales. El timeout real del test detecta deadlocks.

Ver el [contrato de sesión](../architecture/SESSION_LIFECYCLE.md) y la [estrategia de pruebas](../testing/TEST_STRATEGY.md).
