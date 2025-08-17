# Hosted Services & Lifecycle Demo (.NET / ASP.NET Core)

This project demonstrates **two kinds of hosted services** and the **full host lifecycle** in .NET:

1. `HostedLifecycleServiceExample` — implements **`IHostedLifecycleService`** to show *starting/started* and *stopping/stopped* hooks in addition to the standard `StartAsync`/`StopAsync`.
2. `HostedServiceExample` — implements the classic **`IHostedService`** with only `StartAsync` and `StopAsync`.

It also shows how **graceful shutdown** works and when you’ll see the stop-related logs in real-world hosting environments (Windows Service, Docker, Kubernetes, Azure App Service, IIS).

---

## ✅ What you’ll learn

- The **order** in which lifecycle methods are called.
- How to **register** both services in the DI container.
- How to **trigger graceful shutdown** (so that `StoppingAsync`/`StopAsync`/`StoppedAsync` are invoked).
- How `HostOptions` like `ServicesStartConcurrently` and `ServicesStopConcurrently` affect startup/shutdown.
- Real-world **signals** that trigger graceful shutdown (CTRL+C, `docker stop`, Windows Service stop, K8s pod termination, Azure App Service recycle, IIS recycle).

---

## Project structure

```
/YourProject
  ├─ Program.cs
  ├─ HostedServiceExample.cs
  └─ HostedLifecycleServiceExample.cs
```

---

## The services

### 1) `HostedLifecycleServiceExample : IHostedLifecycleService`

```csharp
public class HostedLifecycleServiceExample : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("StartingAsync");
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("StartAsync");
        return Task.CompletedTask;
    }

    public Task StartedAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("StartedAsync");
        return Task.CompletedTask;
    }

    public Task StoppingAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("StoppingAsync");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("StopAsync");
        return Task.CompletedTask;
    }

    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("StoppedAsync");
        return Task.CompletedTask;
    }
}
```

**Lifecycle order for this service**

- **Startup:** `StartingAsync` → `StartAsync` → `StartedAsync`
- **Shutdown:** `StoppingAsync` → `StopAsync` → `StoppedAsync`

> These methods run **only when the host is performing a graceful shutdown** (see below).


### 2) `HostedServiceExample : IHostedService`

```csharp
public class HostedServiceExample : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
        Console.WriteLine("HostedServiceExample started.");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken);
        Console.WriteLine("HostedServiceExample stopped.");
    }
}
```

**Lifecycle order for this service**

- **Startup:** `StartAsync`
- **Shutdown:** `StopAsync`

> Classic hosted service with only two hooks.


---

## Program.cs (registration & host options)

Register **both** services and configure host behavior. Note the `ShutdownTimeout` and concurrent start/stop options.

```csharp
var builder = WebApplication.CreateBuilder(args);

// Host lifecycle behavior
builder.Services.Configure<HostOptions>(options =>
{
    // Time allowed for graceful shutdown (default is 5s; change if needed)
    options.ShutdownTimeout = TimeSpan.FromSeconds(30);

    // Start multiple services concurrently (faster startup)
    options.ServicesStartConcurrently = true;

    // Stop services sequentially (lets you guarantee stop order if needed)
    // Set to true to stop concurrently instead.
    options.ServicesStopConcurrently = false;
});

// Register hosted services
builder.Services.AddHostedService<HostedLifecycleServiceExample>(); // IHostedLifecycleService
builder.Services.AddHostedService<HostedServiceExample>();     // IHostedService

var app = builder.Build();

app.MapGet("/", () => "Hosted Services & Lifecycle Demo");
app.Run();
```


---

## How graceful shutdown is triggered

Your stop-related methods (`StoppingAsync`, `StopAsync`, `StoppedAsync`) will be called only during **graceful shutdown**. The following **do** trigger graceful shutdown:

- **Console app:** Press **CTRL+C** in the terminal where the app is running.
- **Windows Service:** Stop via `net stop <ServiceName>` or Services.msc.
- **Docker:** `docker stop <container>` (sends SIGTERM, then SIGKILL if timeout exceeded).
- **Kubernetes:** Pod termination during rollout/scale-down (sends SIGTERM; pod has a grace period).
- **Azure App Service:** App recycle/shutdown sends a termination signal.
- **IIS (ASP.NET Core Module):** App pool recycle or site stop triggers graceful shutdown.

The following **do not** trigger graceful shutdown (your stop methods won’t run):

- Clicking **“Stop” in Visual Studio** (kills the process).
- Force killing the process (Task Manager “End Task”, `kill -9`, closing the console window).

> If you *must* run “last chance” code when the process exits (even for hard kills), you can also subscribe to `AppDomain.CurrentDomain.ProcessExit`. This is **not** a replacement for the host lifecycle and is not guaranteed under all circumstances.


---

## Expected console output

### Startup

```
StartingAsync
StartAsync
StartedAsync
HostedServiceExample started.
```

> With `ServicesStartConcurrently = true`, **order between services is not guaranteed**. You will see each service’s internal order respected, but the interleaving across services may vary.


### Graceful shutdown (e.g., press CTRL+C)

```
StoppingAsync
StopAsync
StoppedAsync
HostedServiceExample stopped.
```

> With `ServicesStopConcurrently = false`, services are stopped **one-by-one**. If you set it to `true`, their stop methods may run at the same time.


---

## Best practices

- **Prefer `ILogger<T>` over `Console.WriteLine`** so logs go to the configured providers (Console, Debug, Seq, App Insights, etc.).  
  ```csharp
  private readonly ILogger<HostedLifecycleServiceExample> _logger;
  public HostedLifecycleServiceExample(ILogger<HostedLifecycleServiceExample> logger) => _logger = logger;
  _logger.LogInformation("StartingAsync");
  ```

- **Respect the `CancellationToken`** in your `StartAsync`/`StopAsync` logic and any loops.  
  Avoid un-cancellable `Task.Delay` or blocking calls. Use:  
  ```csharp
  await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
  ```

- **Keep `StopAsync` fast**. Flush buffers, complete in-flight work, and exit. If you need longer, increase `ShutdownTimeout`.

- **Avoid background fire-and-forget tasks**. If you start them, keep references and cancel/await them during shutdown so the process can exit cleanly.

- **Consider `BackgroundService` base class** for long-running loops; it handles the pattern of starting a task and cooperative cancellation via `ExecuteAsync`.


---

## Troubleshooting

- **“I don’t see stop logs”**
  - You’re probably stopping via Visual Studio’s **Stop** button or closing the console window. Use **CTRL+C** in the console, or run in a real host (Windows Service, Docker, etc.).

- **Shutdown takes too long / is cut off**
  - Your `StopAsync` might be slow or ignoring cancellation. Check `ShutdownTimeout` and respect the token.

- **Order across services is unexpected**
  - With `ServicesStartConcurrently = true` the host starts services in parallel. Set to `false` to start in registration order. Similarly for stop with `ServicesStopConcurrently`.

---

## Running locally

```bash
dotnet run
# ... observe startup logs
# Press CTRL+C to trigger graceful shutdown
```

If you prefer Visual Studio, start without debugging (**Ctrl+F5**) and then send **CTRL+C** in the app’s terminal window.

---

## Real-world deployment notes

- **Windows Service**: Use `UseWindowsService()` in Program.cs (Windows-only). Service stop will trigger graceful shutdown.
- **Docker**: Ensure PID 1 is your .NET process (default in official images). `docker stop` sends SIGTERM → lifecycle runs.
- **Kubernetes**: Respect `terminationGracePeriodSeconds`. Your app should shut down within that window.
- **Azure App Service**: Recycles/slot swaps trigger shutdown; make sure to flush telemetry and close connections.

---

## Appendix: Minimal example with `BackgroundService` base class (optional)

If you ever need a long-running loop with cooperative cancellation:

```csharp
public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    public Worker(ILogger<Worker> logger) => _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Working...");
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
```

Register with:
```csharp
builder.Services.AddHostedService<Worker>();
```

---

## Summary

- `IHostedLifecycleService` gives you **extra hooks**: `Starting/Started` and `Stopping/Stopped`.
- `IHostedService` gives you the **classic** `StartAsync`/`StopAsync`.
- You’ll see stop-related logs only during **graceful shutdown**.
- Use `HostOptions` to control **concurrent start/stop** and **shutdown timeout**.
- Always **respect cancellation tokens** and **keep StopAsync fast**.
