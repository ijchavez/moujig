# Concurrencia y confiabilidad en MouJig para desarrolladores Java

En MouJig, Start reserva una única sesión. Stop pide la cancelación, espera el trabajo en curso y aguarda el resultado de la limpieza. El estado Faulted conserva el error y la disponibilidad depende de si el motor confirmó la liberación. [Contrato del ciclo de vida](../architecture/SESSION_LIFECYCLE.md)

## Lock y admisión

En `SessionEngine.StartAsync`, la comprobación de `_active`, la reserva y la publicación de Starting comparten la misma sección crítica.

```csharp
lock (_gate)
{
    if (_active is not null)
    {
        return Task.FromResult(false);
    }

    session = new Session(options, strategy);
    _active = session;
    _snapshot = new SessionSnapshot(SessionState.Starting, options, TimeSpan.Zero, null);
}
```

`_gate` es un `System.Threading.Lock` dedicado. Su uso se parece a un bloque `synchronized` o a un `ReentrantLock` con un `unlock()` en `finally`. C# libera el lock al salir del bloque y prohíbe usar `await` dentro de `lock`. `GetStatus()` obtiene snapshot y permiso de Start con una sola adquisición. Dos lecturas independientes podrían observar sesiones distintas entre una llamada y la otra. [SessionEngine.cs](../../src/MouJig.Application/SessionEngine.cs)

## Task, TaskCompletionSource y ConfigureAwait

`Task<T>` representa el resultado futuro de una operación. En Java, `CompletableFuture<T>` permite una composición similar. `TaskCompletionSource<T>` da al productor la autoridad de publicar un resultado, una excepción o una cancelación. MouJig entrega a Start la tarea de `StartResult`, mientras el motor conserva la capacidad de completarla. `StopRequested` actúa como señal y `StopResult` comunica la limpieza a todos los Stop concurrentes.

```csharp
public TaskCompletionSource<bool> StartResult { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
public TaskCompletionSource StopRequested { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
public TaskCompletionSource<Exception?> StopResult { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
```

`RunContinuationsAsynchronously` evita que el hilo que completa la señal ejecute continuaciones ajenas en línea mientras mantiene el lock. Un consumidor que espera una tarea ya completada puede seguir sin suspenderse.

En el motor, `await ...ConfigureAwait(false)` permite que la continuación prescinda del contexto de sincronización que llamó a la biblioteca. Una tarea ya lista puede completarse en el hilo actual. En MainForm y SettingsForm, los `await` normales permiten retomar eventos en el contexto de WinForms para actualizar controles y registrar la hotkey en su hilo propietario. En Swing o JavaFX la afinidad también importa, y se pide explícitamente el despacho mediante `invokeLater` o `Platform.runLater`. [SessionEngine.cs](../../src/MouJig.Application/SessionEngine.cs) · [MainForm.cs](../../src/MouJig.Desktop/MainForm.cs) · [SettingsForm.cs](../../src/MouJig.Desktop/SettingsForm.cs)

## CancellationTokenSource y el orden de Stop

La sesión posee un `CancellationTokenSource` y pasa su token a las estrategias. La señal expresa una solicitud cooperativa. Una estrategia puede esperar con ese token o consultarlo entre llamadas nativas. A diferencia de `Thread.interrupt()` en Java, el token identifica una operación y puede ser compartido por varias tareas e hilos.

Cuando vence el plazo o llega Stop antes de que termine una fase, el motor espera la operación y los callbacks de cancelación.

```csharp
Task settled = Task.WhenAll(operation, session.Cancellation.CancelAsync());
```

Después llama a `Strategy.StopAsync()`, dispone el origen del token y publica el resultado. Un callback puede fallar sin impedir el intento de liberar recursos. Una llamada nativa en curso puede tardar en retornar. Durante esa espera el motor mantiene Stopping y la sesión conserva el turno. Las pruebas usan señales de entrada y salida para observar el orden sin demoras artificiales. [SessionEngine.cs](../../src/MouJig.Application/SessionEngine.cs) · [SessionEngineTests.cs](../../tests/MouJig.UnitTests/SessionEngineTests.cs)

## TimeProvider y carreras

`GetTimestamp()` y `GetElapsedTime()` miden tiempo monotónico, como la resta de valores de `System.nanoTime()` en Java. El reloj de pared y la zona horaria quedan fuera del cálculo. El motor mide desde Running y programa una demora de un solo uso con el token de la sesión.

```csharp
TimeSpan remaining = maximumDuration - _timeProvider.GetElapsedTime(startedAt);
return remaining > TimeSpan.Zero
    ? Task.Delay(remaining, _timeProvider, session.Cancellation.Token)
    : Task.CompletedTask;
```

`ExpirationAndExplicitStopShareCleanup` retiene la tarea de trabajo con una señal, adelanta el `FakeTimeProvider` y comprueba ambos órdenes de llegada. Stop sigue pendiente hasta que la prueba suelta el trabajo y el contador de limpieza termina en uno. Un reloj inyectado que falla al congelar el tiempo ahora queda registrado en Faulted después de intentar el cierre. [SessionEngine.cs](../../src/MouJig.Application/SessionEngine.cs) · [SessionEngineTests.cs](../../tests/MouJig.UnitTests/SessionEngineTests.cs)

## Reentrancia de WinForms

Un diálogo modal abre un bucle de mensajes anidado. Mientras el formulario principal espera, pueden llegar callbacks del tray, del hotkey o de Restore. Es una forma de reentrancia en el mismo hilo. Se parece a lo que puede ocurrir con un diálogo modal de Swing en el Event Dispatch Thread.

MainForm registra el diálogo activo, consulta el comando vigente y aplica la misma barrera para que Settings no admita Start. El cierre marca `e.Cancel`, mantiene `_closing`, deja terminar el primer evento con `Task.Yield()` y vuelve a llamar a `Close()` cuando termina el guardado pendiente. DI-02 ejercitó Settings, About, tray, atajos y guardado en curso con dobles. [MainForm.cs](../../src/MouJig.Desktop/MainForm.cs) · [Evidencia de integración](../testing/DESKTOP_INTEGRATION_MATRIX.md#cross-surface-scenarios)

## IDisposable, SafeHandle y propiedad

`using` llama a `Dispose()` al salir del ámbito, incluso ante excepciones, de forma similar a `try` con recursos y `AutoCloseable` en Java. Program acota el mutex, el icono de aplicación, el formulario, el tray y Restore dentro de su lifetime. El tray retira la suscripción a `SystemEvents.UserPreferenceChanged` porque ese evento estático puede retenerlo. [Program.cs](../../src/MouJig.Desktop/Program.cs) · [SessionTray.cs](../../src/MouJig.Desktop/SessionTray.cs)

Keep Awake es propietario del `SafePowerRequestHandle`. Las llamadas nativas de adquisición y limpieza toman prestado ese mismo handle. Se intenta limpiar DISPLAY antes de SYSTEM, luego se llama a `CloseChecked()` aunque un clear haya fallado. El método dispone el handle y traduce un error de `CloseHandle` a una excepción observable por el motor. `SafeHandle` protege la vida del handle durante el marshalling y aporta finalización de respaldo. El flujo normal sigue requiriendo disposición explícita, igual que los recursos nativos en Java requieren scope y cierre en lugar de depender del recolector. [KeepAwakeStrategy.cs](../../src/MouJig.Infrastructure.Windows/KeepAwakeStrategy.cs) · [SafePowerRequestHandle.cs](../../src/MouJig.Infrastructure.Windows/SafePowerRequestHandle.cs)
