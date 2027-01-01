# NewLife.AntJob - Programación de tareas Ant

![GitHub License](https://img.shields.io/github/license/NewLifeX/AntJob?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.AntJob?logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.AntJob?logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.AntJob?label=dev%20nuget&logo=nuget)
[![test](https://github.com/NewLifeX/AntJob/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/AntJob/actions/workflows/test.yml)
[![locales](https://img.shields.io/badge/locales-11-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20arm64%20%7C%20riscv64%20%7C%20s390x-orange)
![NativeAOT](https://img.shields.io/badge/NativeAOT-ready-2ea44f?logo=dotnet)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/AntJob?logo=github)](https://github.com/NewLifeX/AntJob/graphs/contributors)
![GitHub top language](https://img.shields.io/github/languages/top/newlifex/antjob?logo=github)

<!-- lang:start -->
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->


**AntJob** es una plataforma de programación de tareas distribuidas y de datos en tiempo real construida íntegramente en .NET: cualquier trabajo grande se divide en fragmentos paralelos de tiempo/datos, se despacha a nodos de ejecución elásticos, se reintenta si falla y se puede volver a ejecutar para rellenar el histórico, todo con una consola web para supervisión en vivo.

Código abierto: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Demo en vivo (entorno alojado): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**Contenido**: [Inicio rápido](#inicio-rápido) · [Características principales](#características-principales) · [Mapa del ecosistema](#mapa-del-ecosistema) · [Documentación](#documentación) · [Contribución](#contribución) · [Equipo](#equipo) · [Licencia](#licencia)

## Inicio rápido

### Instalación

```bash
dotnet add package NewLife.AntJob
```

### Plantilla (recomendada)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Ejemplo mínimo

El siguiente código fuente se encuentra en [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Cree un proyecto .NET Core 3.1+ y referencie AntJob desde NuGet. Cree una instancia de Scheduler y configure un proveedor de red.

```csharp
using AntJob;
using HisAgent;
using NewLife.Log;
using NewLife.Model;
using Stardust;

// Enable console logging and intercept all exceptions
XTrace.UseConsole();

var services = ObjectContainer.Current;
services.AddStardust();

services.AddAntJob()
    .AddHandler<HelloJob>();

// Friendly shutdown
var host = services.BuildHost();
await host.RunAsync();
```

Añada el primer controlador de trabajo programado:

```csharp
using System;
using AntJob;

internal class HelloJob : Handler
{
    public HelloJob() => Job.Cron = "7/30 * * * * ?";

    public override Int32 Execute(JobContext ctx)
    {
        // Time of the current task
        var time = ctx.Task.DataTime;
        WriteLog("NewLife AntJob! Current task time: {0}", time);
        return 1; // Number of successfully processed items
    }
}
```

Los controladores de trabajos deben heredar de `Handler` y sobrescribir `Execute` para implementar la lógica de negocio. Los valores Time y Step establecidos en el constructor solo se usan en el primer registro; los cambios posteriores se realizan en la consola.

O utilice un controlador de trabajo programado asíncrono:

```csharp
using System;
using AntJob;

internal class HelloJob : Handler
{
    public HelloJob() => Job.Cron = "7/30 * * * * ?";

    public override async Task<Int32> ExecuteAsync(JobContext ctx)
    {
        using var span = Tracer?.NewSpan("HelloJob", ctx.Task.DataTime);

        // Time of the current task
        var time = ctx.Task.DataTime;
        WriteLog("NewLife AntJob! Current task time: {0}", time);
        if (!ctx.Task.Data.IsNullOrEmpty()) WriteLog("Data: {0}", ctx.Task.Data);

        var state = Rand.NextString(16);
        var http = new HttpClient { BaseAddress = new Uri("https://newlifex.com") };
        http.SetUserAgent();
        var rs = await http.GetAsync<IDictionary<String, Object>>("/cube/info", new { state });

        if (rs.TryGetValue("state", out var value) && value is String str)
        {
            Trace.Assert(state == str, "Returned state does not match");
        }

        // Number of successfully processed items
        return 1;
    }
}
```

### Ejecución

En la primera ejecución intenta conectarse automáticamente a `tcp://127.0.0.1:9999` y `tcp://ant.newlifex.com:9999` (activo/en espera), según la configuración de `AntSetting`. Si `Server` se configura con una dirección `http(s)://`, cambia automáticamente al canal HTTP y recibe las notificaciones descendentes por WebSocket.

Ejemplo de log:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Consola web y reinicio

Despliegue AntJob.Web (IIS / Kestrel / Docker) y después cambie el ajuste Server del cliente para apuntar a la dirección de su servicio. No se necesita un AntServer independiente:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Tras iniciar sesión, el cliente establece una conexión WebSocket persistente en `/AntJob/Notify` mediante latidos HTTP para recibir notificaciones de cambios de trabajo y de llegada de mensajes; cuando WebSocket no está disponible, sigue funcionando con el intervalo de sondeo. Al habilitar un trabajo en la consola, el centro de programación lo divide en tareas por punto temporal y las despacha: puede ver el detalle de las tareas, reintentar los errores y restablecer tareas en lote para recalcular el histórico. Ejecute varios Agentes para escalar horizontalmente: cada tarea la ejecuta exactamente un nodo y los fallos se reintentan según la política configurada.

### Solo programación desde archivo local

Cuando no se configura `NetworkJobProvider`, se usa el proveedor local predeterminado, adecuado para depurar sin conexión en una sola máquina.

### Docker (ilustrativo)

> Todavía no se ofrece una imagen oficial; puede empaquetar una dentro de su organización:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Topologías de despliegue

| Topología | Descripción |
| --- | --- |
| Instancia única | Web + Server + JobApp en la misma máquina para desarrollo y pruebas |
| Alta disponibilidad de doble centro | Dos direcciones de centro de programación separadas por comas (activo/en espera), con conmutación automática del cliente |
| Clúster de múltiples ejecutores | Varios nodos de ejecución, agrupados por negocio o carga, conectados a un centro de programación unificado |
| Híbrida | Doble centro + varios nodos de ejecución en producción; clústeres separados para pruebas/preproducción |

## Características principales

AntJob aplica la idea de «las hormigas que mudan de casa» para dividir cualquier trabajo grande en piezas pequeñas que pueden ejecutarse en paralelo. La idea nació en Lujiazui (Shanghái) durante la crisis financiera de 2008, ante la necesidad urgente de las entidades financieras de un análisis de datos barato y de alta eficiencia. Entre los sistemas comparables están XxlJob, Quartz, Hangfire, Airflow (en algunos escenarios) y clústeres propios de scripts programados; AntJob pone el acento en el «particionado de datos/tiempo + reintentos + múltiples modos unificados» y en una integración no intrusiva con el ecosistema .NET que ya tiene la empresa, avalada por una programación a escala de billones y decenas de miles de millones de registros de limpieza de datos.

<details>
<summary><b>Casos de uso típicos</b> (4)</summary>

| Escenario | Por qué encaja AntJob |
| --- | --- |
| Logs, pedidos, transacciones y datos de dispositivos masivos | Extracción continua y cálculo en tiempo real sobre conjuntos de datos que no dejan de crecer |
| Agregación continua por ventana de tiempo | Las ventanas de segundo / minuto / hora / día / Cron personalizado se calculan fragmento a fragmento |
| Relleno y recálculo de datos | Los rangos históricos se pueden restablecer y volver a ejecutar sin afectar a las ventanas en vivo |
| Procesamiento por lotes de alta concurrencia | Distribuido entre centros de datos con un número elástico de nodos |

</details>

<details>
<summary><b>Capacidades principales</b> (11)</summary>

| Capacidad | Qué aporta |
| --- | --- |
| Múltiples modos de programación | Tiempo, ventana de datos, mensaje, Cron, sentencias SQL y scripts dinámicos de C# |
| Particionado de tiempo/datos del trabajo | Hasta granularidad de segundos, con recuperación, relleno histórico y restablecimiento en lote |
| Entrega fiable de tareas | Reintento automático con retardo ante fallos, tolerando fallos transitorios de dependencias |
| Clúster elástico | Nodos de ejecución naturalmente sin estado que escalan hacia arriba o hacia abajo en cualquier momento |
| Protocolos de comunicación | HTTP REST + notificaciones descendentes por WebSocket (opción predeterminada recomendada), compatible con RPC TCP de NewLife.Remoting |
| Supervisión visual | Consola web con curvas de trabajos en tiempo real, estado de las tareas y nodos en línea |
| Panel de trabajos | Ajuste dinámico de parámetros y estadísticas de ejecución desde la consola |
| Proveedores conectables | Implementaciones de `IJobProvider` para fuentes de red, archivo y personalizadas locales |
| Dependencias ligeras | El núcleo se apoya en el propio ecosistema de NewLife (logs, configuración, seguimiento), lo que reduce la complejidad externa |
| Multiplataforma y multi-TFM | Desde .NET Framework 4.5 hasta .NET 8/9 |
| Nombre seguro y compatibilidad a largo plazo | Cómodo para el despliegue privado empresarial y el empaquetado secundario |

</details>

<details>
<summary><b>Modos de programación</b> (5)</summary>

| Modo | Caso de uso, granularidad y campos clave |
| --- | --- |
| Tiempo / Cron | Trabajos periódicos generales con granularidad de segundos a Cron, gobernados por `Job.Time` / `Cron`; las expresiones Cron sustituyen a los intervalos fijos Start+Step |
| Datos (ventana de tiempo) | Procesa los datos recién añadidos por fragmento de tiempo (de segundos a cualquier ventana), gobernado por Start / End; las ventanas faltantes se rellenan automáticamente, ideal para cálculo continuo sobre tablas de diario y de log |
| Mensaje | Modo pasivo y en tiempo real dirigido por mensajes: el `Body` de un mensaje externo enviado o de cola se convierte en una tarea |
| SQL / dirigido por datos | Recorre una tabla de datos y la divide por clave primaria/tiempo (por lotes); componente de extensión que suele usarse para relleno histórico o migración masiva |
| Script dinámico de C# | Experimentos rápidos y actualizaciones en caliente para lógica pequeña; el script se compila y ejecuta en tiempo de ejecución, sujeto a límites de permisos/sandbox |

</details>

<details>
<summary><b>Arquitectura y módulos principales</b> (9)</summary>

| Componente | Responsabilidad |
| --- | --- |
| AntJob.Server | Lógica del servidor del centro de programación: metadatos de trabajos y tareas, particionado, asignación y política de reintentos |
| AntJob.Web | Plataforma de gestión visual construida sobre NewLife.Cube: aislamiento de Apps multiinquilino, permisos y supervisión |
| AntJob (biblioteca) | SDK de cliente: abstracciones Scheduler y Handler, comunicación de red y envolturas de contexto |
| AntJob.Extensions | Tipos de programación extendidos: SqlMessage, DataHandler, MessageHandler, CSharpHandler, etc. |
| Samples | Proyectos de ejemplo (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Motor de programación central que gestiona el ciclo de vida de los controladores y el despacho de tareas |
| Handler | Clase base de los módulos de negocio; cada módulo implementa `Execute` / `ExecuteAsync` |
| IJobProvider | Proveedor de origen de tareas que admite fuentes de red, locales y personalizadas |
| JobContext | Entorno de ejecución y estado de una tarea, incluidas las estadísticas y las utilidades de log |

</details>

<details>
<summary><b>Fiabilidad y consistencia</b> (6)</summary>

| Garantía | Cómo funciona |
| --- | --- |
| Asignación atómica de tareas | Un ID de tarea dado lo adquiere exactamente un nodo |
| Máquina de estados | Listo -> En proceso -> Completado / Error / Cancelado |
| Reintento automático | Las tareas fallidas se reintentan tras un retardo (1 minuto por defecto), hasta N veces (configurable) |
| Mecanismo de reinicio | Restablecimiento en lote de un rango histórico para recalcular (relleno / corrección) |
| Idempotencia | La lógica de negocio debe implementar escrituras idempotentes basadas en claves primarias y ventanas de tiempo |
| Latido y tabla de nodos en línea | Detección en tiempo real de nodos en línea/fuera de línea, lo que permite el escalado elástico |

</details>

<details>
<summary><b>Configuración</b> (7)</summary>

| Ajuste | Significado |
| --- | --- |
| `Server` | Dirección(es) del centro de programación. `http(s)://` usa el canal HTTP + WebSocket; `tcp://` usa el canal compatible con RPC, p. ej. `https://a.example.com,https://b.example.com` o `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Credenciales de aislamiento de la aplicación, registradas automáticamente o distribuidas a mano |
| `Debug` | Interruptor de depuración que genera logs más detallados |
| `UseRegistry` | Indica si se resuelven las direcciones de servicio mediante el registro de Stardust (true por defecto); establézcalo en false si se conecta directamente a través de una pasarela |
| `MessageIdlePeriod` | Periodo de sondeo inactivo para trabajos de tipo mensaje, en segundos (15 por defecto); una notificación de mensaje por canal HTTP lo despierta de inmediato |
| Base de datos | Las conexiones del lado Web/Server crean las tablas automáticamente mediante ingeniería inversa de XCode |
| Integración con Stardust | Registro, APM y centro de configuración opcionales para el lado Web/Server |

</details>

<details>
<summary><b>Mecanismos de extensión</b> (6)</summary>

| Mecanismo | Cómo usarlo |
| --- | --- |
| Controlador personalizado | Herede de `Handler`, sobrescriba `Execute(JobContext ctx)` y devuelva el número de elementos procesados correctamente |
| Proveedor de origen de datos personalizado | Implemente `IJobProvider` (por ejemplo Kafka / Redis Stream / REST) |
| Programación por mensajes | `MessageHandler` convierte un cuerpo de mensaje arbitrario en tareas |
| SQL / dirigido por datos | `SqlMessage` + `DataHandler` recorren y dividen los datos |
| Scripts dinámicos | `CSharpHandler` permite probar y corregir rápidamente mediante scripts (restrinja los permisos en producción) |
| Empaquetado por complementos | El nombre seguro y la compatibilidad multi-TFM permiten que los controladores residan en ensamblados separados y se conecten en caliente |

</details>

<details>
<summary><b>Rendimiento y planificación de capacidad</b> (7)</summary>

| Aspecto | Recomendación |
| --- | --- |
| Volumen de fragmentos por trabajo | Hasta decenas de miles de millones de registros históricos de tareas, según la capacidad de la base de datos |
| Rendimiento por nodo | Depende de la lógica de negocio del controlador; la sobrecarga de programación del framework es mínima (control de programación en memoria) |
| Presión de GC | Internamente se usan grupos de objetos y cachés, aprovechando las optimizaciones de NewLife.Core |
| Granularidad de los fragmentos | Manténgala moderada; los fragmentos demasiado finos aumentan la sobrecarga de metadatos de programación |
| Presión sobre la base de datos | Use E/S por lotes o caché para reducir la carga de la base de datos |
| Ventanas de cálculo grandes | Prefiera el modo Datos con un bucle de subventanas |
| Escala demostrada | Envío masivo de SMS de fondos, 6 000 millones de filas particionadas de una sola tabla, 12 millones de pedidos exprés al día, decenas de miles de millones de registros de limpieza de datos y programación anual a escala de billones |

</details>

<details>
<summary><b>Conceptos básicos</b> (5)</summary>

| Concepto | Significado |
| --- | --- |
| Job | Configuración del trabajo: tiempo/step/Cron/modo/límite de concurrencia, etc. |
| Task | La unidad de ejecución más pequeña que se genera al instanciar un trabajo, con un punto o intervalo de tiempo y un cuerpo de mensaje |
| Handler | Portador de la lógica de negocio cuyo ciclo de vida gestiona el Scheduler |
| JobContext | Contexto de ejecución de una tarea, que incluye la tarea, las estadísticas y las utilidades de log |
| IJobProvider | Proveedor de origen de tareas (red/local/personalizado) |

</details>

<details>
<summary><b>Comparación con otros planificadores</b> (4)</summary>

| Sistema | En qué se diferencia AntJob |
| --- | --- |
| Quartz.NET | Una biblioteca pura de programación/Cron; AntJob añade particionado de datos/mensajes, recálculo y sharding de clúster sencillo |
| Hangfire | Trabajos en segundo plano persistentes; AntJob se centra en el particionado continuo de tiempo/datos en lugar de una cola de tareas puntual |
| XXL-JOB | Ecosistema Java; AntJob es nativo de .NET, con múltiples modos unificados y scripts dinámicos |
| Airflow | Orquestación de DAG; AntJob es más ligero y se centra en el procesamiento de ventanas de alta frecuencia, y puede complementar a Airflow |

</details>

<details>
<summary><b>Preguntas frecuentes</b> (5)</summary>

| Pregunta | Respuesta |
| --- | --- |
| ¿Por qué los trabajos quedan detenidos por defecto tras registrarse? | Para evitar un gran número de inicios antes de configurar los parámetros; habilítelos manualmente en la consola web |
| ¿Cómo recalculo los datos de un mes? | Cambie la hora de inicio en el panel del trabajo, restablezca el rango de tiempo indicado, o seleccione tareas en lote y restablézcalas |
| ¿Las tareas fallidas bloquean las siguientes? | No; las tareas fallidas se reintentan con retardo mientras las demás ventanas siguen programándose |
| ¿Puedo usar solo HTTP/WebSocket? | Sí. Configure `Server` con una dirección `http://` o `https://` y el cliente usará automáticamente HTTP REST + notificaciones WebSocket sin un AntServer independiente; las direcciones `tcp://` mantienen el canal compatible con RPC |
| ¿Cómo limito el riesgo de los scripts? | Desactive el CSharpHandler si no lo usa, o aíslelo en un proceso separado con una configuración de privilegios mínimos |

</details>

<details>
<summary><b>Avance de la actualización a v4</b> (5)</summary>

| Elemento | Estado |
| --- | --- |
| Acceso HTTP | Hecho: AntWeb presta los servicios de programación, sin necesidad de AntServer; las notificaciones descendentes por WebSocket se incluyen con el canal HTTP |
| Programación periódica mejorada | Hecho: se admiten expresiones Cron, que sustituyen gradualmente al avance fijo Start+Step |
| Tareas pregeneradas | Previsto: ejecución exacta a la hora (mejora de precisión, pendiente de evaluar) |
| Retardo activo de tareas | Hecho: solicitar un retardo durante la ejecución sin contarlo como fallo |
| Más modos de programación | Previsto: AntAgent regular, incorporando programación SQL / programación C#, con modos de extracción y de envío a continuación |

</details>

<details>
<summary><b>Hoja de ruta más allá de v4</b> (4)</summary>

| Elemento | Descripción |
| --- | --- |
| API de retardo activo de tareas | Evaluar un retardo durante la ejecución y ejecutar más tarde sin contarlo como error |
| Canales de alerta conectables | Correo electrónico / Webhook / WeCom y otros canales |
| Exportación de métricas de supervisión | Exportación multidimensional para Prometheus / OpenTelemetry |
| Capa DAG opcional | Orquestación de DAG / dependencias una vez estabilizado el núcleo |

</details>

### Diagramas de arquitectura

Topología de componentes

```
+----------------------+            +-------------------------+
|  Execution Node(Agent)|  RPC/TCP  |  Scheduling Center(Server)|
|  - Scheduler         |            | - JobService / Task     |
|  - Handlers(business)|            | - State & metadata      |
+----------+-----------+            +-----------+-------------+
           |  Sync logs/tracing (optional Stardust)  |
           v
    +-------------+      Web UI / API      +------------------+
    | DB / Storage|  <------------------>  | Web Console AntWeb|
    +-------------+                         +------------------+
```

Aplicación de trabajos (implementa IJob)

```mermaid
sequenceDiagram
    participant App as Job Application
    participant Server as Scheduling Center AntServer
    participant Web as Console AntWeb

    App->>Server: app login
    Note over Server: app/secret
    App-->>Server: register job

    Web->>Server: set parameters
    Web->>Server: start job

    App->>Server: request job task
    Server-->>App: return task
    Note over App: multi-threaded task processing

    App-->>Server: report partial status
    Note over Web: job status dashboard
    App->>Server: processing succeeded
    App-->>Server: processing failed
    App-->>Server: delayed processing
```

Arquitectura maestro/esclavo del centro de programación

```mermaid
sequenceDiagram
    participant App1 as Job Application
    participant Server1 as Scheduling Center
    participant DB as Database
    participant Server2 as Scheduling Center 2
    participant App2 as Job Application 2
    participant App3 as Job Application 3
    participant App4 as Job Application 4
    participant Web as Web Console

    App1->>Server1: login
    Server1->>DB: connect
    App1-->>Server2: failover
    Server2->>DB: connect

    App2->>Server1: login
    App3->>Server1: login
    App4->>Server1: login

    Web-->>Server1: monitor
```

## Documentación

| Documento | Descripción |
| --- | --- |
| [Requisitos](Doc/需求文档.md) | Visión, objetivos principales, requisitos funcionales de los 7 módulos principales y la lista de elementos aplazados |
| [Lista de funciones](Doc/功能清单.md) | Seguimiento tridimensional de implementación/pruebas/comentarios de 85 funciones (incluida la comprobación obligatoria de división) |
| [Arquitectura](Doc/架构设计.md) | Arquitectura por capas, responsabilidades de los componentes principales, diagramas de secuencia de los procesos clave y decisiones de diseño |
| [Despliegue de HTTP y WebSocket](Doc/HTTP与WebSocket部署.md) | Configuración de la pasarela, difusión por Redis, pasos de migración y lista de verificación para la resolución de problemas |
| [Benchmarks de componentes principales](Doc/Benchmark/核心组件性能测试.md) | Datos de benchmark y recomendaciones de ajuste para expresiones de tiempo, reemplazo de plantillas y análisis de fragmentos SQL |

- Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Demo en vivo: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Reglas de README multilingüe: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Contribución

### Compilación y pruebas

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` compila, ejecuta las pruebas y verifica la localización y el selector de idioma de los README
- Comprobaciones de los README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` y `pwsh -File check-readme-structure.ps1`
- Benchmarks: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Estructura del repositorio

```
AntJob/                 Client core library
AntJob.Extensions/      Extension handlers/messages/SQL, etc.
AntJob.Server/          Scheduling-center core service logic (JobService, etc.)
AntJob.Web/             Razor Pages + Cube admin console
AntJob.Data/            Base data models (entity layer)
Samples/                Sample projects (HisAgent, HisData, HisWeb, HelloWork)
AntTest/                Unit/integration tests
Doc/                    Documentation and assets
```

### Publicación

Publique una etiqueta con el prefijo `v` (por ejemplo `v5.0.2026.1024`) para activar `.github/workflows/publish.yml`. El flujo empaqueta `AntJob`, `AntJob.Extensions` y `AntJob.Web`, los publica en NuGet.org y GitHub Packages, y crea una GitHub Release cuyas notas se toman de la sección correspondiente de `ChangeLog.md` (los recursos incluyen nupkg y snupkg). Una ejecución manual solo publica los paquetes y no crea una Release. Los commits que tocan `AntJob/` o `AntJob.Extensions/` en master también generan paquetes beta mediante `publish-beta.yml`.

### Comentarios

- Antes de enviar cambios, asegúrese de que `dotnet build` y las pruebas correspondientes pasen; siga el estilo de código del repositorio.
- Informe de errores y sugerencias mediante [Issue](https://github.com/NewLifeX/AntJob/issues); las estrellas y los PR son bienvenidos.

## Mapa del ecosistema

El ecosistema NewLife se organiza en capas según sus dependencias, y cada proyecto tiene su propio versionado y ciclo de publicación. El siguiente mapa es idéntico literalmente en todos los repositorios de NewLife; cada proyecto enlaza a su repositorio de código y a su paquete de NuGet correspondiente.

| Proyecto | Qué hace | Descargas |
| --- | --- | --- |
| **Fundación** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Biblioteca núcleo que sustenta el ecosistema NewLife: reúne en un solo lugar registro de logs, configuración, caché, red, serialización, programación de tareas y seguimiento APM, con alto rendimiento y bajas asignaciones de memoria. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware de datos .NET de alto rendimiento: sostiene tablas individuales de escala de diez mil millones de filas mediante caché multinivel, particionado automático de tablas y bases de datos, y consultas fuertemente tipadas; compatible con decenas de bases de datos. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Biblioteca de comunicación de red .NET de alto rendimiento: compatible con TCP/UDP y el protocolo SRMP, con mediciones en una sola máquina de 1,77 millones de pps y 4 millones de conexiones persistentes. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Framework unificado de comunicación remota para .NET: transporta RPC, notificaciones en streaming, comandos a dispositivos y actualizaciones automáticas mediante SRMP, HTTP y WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Framework de servicios multiplataforma para aplicaciones .NET de ejecución prolongada: instala el programa como servicio del sistema y ofrece de forma unificada arranque, parada, supervisión, reinicio y recuperación automática. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Conjunto de plantillas `dotnet new` para proyectos NewLife: cubre paneles de administración, WebApi, capas de datos, tareas en segundo plano, servicios del sistema y servicios de red. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Almacenamiento de datos y mensajería** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Cliente Redis .NET de alto rendimiento: latencia de microsegundos, grupo de conexiones y cola de mensajes integrados, y adaptación a Redis de Alibaba Cloud, Tencent Cloud y Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Cliente RocketMQ .NET totalmente administrado: accede mediante los protocolos Remoting y gRPC, sin dependencias de terceros, y se adapta a Apache RocketMQ y a numerosas colas de mensajes en la nube. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implementación del protocolo MQTT sin dependencias de terceros: el mismo paquete incluye cliente y Broker, cubre de la versión 3.1 a la 5.0 e incorpora clúster, puente y motor de reglas. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Base de datos híbrida escrita en C# puro: funciona en modo embebido o en red y combina en un solo motor almacenamiento relacional, series temporales, colas de mensajes y clave-valor; copiar la carpeta basta para respaldar y migrar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Controlador ADO.NET de MySQL en C# puro y sin dependencias de terceros: mejora el rendimiento con escritura por lotes canalizada y asincronía de extremo a extremo, y es compatible con XCode y EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Controlador ADO.NET de TDengine en C# puro: elige automáticamente REST, WebSocket o RPC nativo según la dirección; los dos primeros no requieren bibliotecas dinámicas locales. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Controlador ADO.NET en C# puro y sin dependencias de terceros: un solo paquete es compatible con PrestoDB y Trino, se integra preferentemente con XCode y admite EF Core/EF6 en modo de solo lectura. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web y distribuido** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infraestructura para el desarrollo rápido de paneles de administración .NET: definir una entidad basta para obtener un panel con permisos de usuario y API estándar; incluye SSO, servidor OAuth y soporte para múltiples inquilinos. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Interfaz frontend Vue 3 + Element Plus para Cube: basta con definir controladores y metadatos de campos en el backend para obtener páginas CRUD utilizables; admite sobrescritura parcial y ensamblaje de microfrontends. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Interfaz frontend React 19 + Ant Design 6 para Cube: genera listas y formularios a partir de los metadatos de campos del backend; basta con referenciar el paquete junto a NewLife.Cube para obtener un panel de administración completo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Reúne en una sola plataforma el registro y descubrimiento de servicios, la configuración, la supervisión, el despliegue y la puerta de enlace de aplicaciones distribuidas; basta con añadir dos líneas de código a la aplicación e instalar un agente en cada nodo para integrarse. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Plataforma .NET pura de programación distribuida de tareas y cálculo de datos en tiempo real: divide las tareas grandes en fragmentos paralelos y reintenta automáticamente los fallos; el negocio solo necesita escribir un Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **IA, interfaz y visión** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Biblioteca base de IA de código abierto para .NET: conecta 47 proveedores de servicios de modelos mediante la interfaz unificada IChatClient y ofrece llamadas a funciones, MCP, capacidades multimodales y multiagente. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Sistema web de conversación estándar y puerta de enlace de IA de código abierto basado en NewLife.AI: ofrece conversación con varios modelos, gestión de habilidades y de uso, y puede desplegarse por separado o incrustarse en ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Biblioteca de imágenes .NET totalmente administrada: decodifica y codifica varios formatos, procesa píxeles y realiza renderizado 2D sin componentes gráficos del sistema, y es compatible con NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Framework de interfaz multiplataforma para HMI de control industrial, paneles de supervisión y ofimática con tecnología nacional: ofrece árbol de interfaz, diseño, estilos y enrutamiento de entrada totalmente administrados, con puente nativo preferente y dibujo propio como respaldo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Biblioteca de comprensión visual para .NET: transforma píxeles en resultados de texto, códigos de barras, objetos y rostros que se pueden consultar y utilizar para tomar decisiones, con motor de reconocimiento intercambiable. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Biblioteca de aprendizaje automático para .NET sobre datos tabulares y de flujo continuo: convierte tablas de negocio en modelos desplegables en cuatro pasos —cargar datos, entrenar, guardar y predecir— y reutiliza entrenamientos externos mediante ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrial e IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Biblioteca estándar de Internet de las Cosas: define interfaces de controlador, modelos de dispositivos y contratos de transporte unificados que desacoplan la plataforma IoT de los controladores de hardware, e incluye controladores comunes como puerto serie, TCP y HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Biblioteca del protocolo industrial Modbus: incluye maestro y esclavo, cubre 19 códigos de función y transportes TCP/UDP/RTU/ASCII, y admite adquisición por lotes combinando direcciones contiguas. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Biblioteca del protocolo Siemens S7: accede de forma totalmente administrada a las series S7-200 a S7-1500, lee y escribe bloques de datos (DB) y áreas de entradas y salidas, incluye un simulador de PLC y puede usarse como controlador estándar de IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Biblioteca del protocolo de PLC Omron: cubre modelos de Ethernet y de puerto serie mediante FINS/TCP, FINS/UDP y HostLink, con lectura y escritura de áreas de memoria y supervisión de dispositivos sin dependencias de terceros. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Biblioteca de comunicación para PLC Mitsubishi: cubre las series FX, Q, iQ-R y otras mediante FxLinks por puerto serie y tramas Ethernet MC y SLMP; es totalmente administrada y no depende de bibliotecas comerciales con licencia. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Controlador de comunicación para PLC Schneider: analiza direcciones nativas como %MW, %M, %I y %QW mediante Modbus TCP y oculta los detalles del protocolo con lectura y escritura por etiquetas y conversión automática de tipos. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Controlador de los protocolos OPC UA y OPC DA: unifica ambos tipos de servidor OPC tras una interfaz de lectura y escritura de puntos IoT que devuelve códigos de calidad y marcas de tiempo, pensada para control de procesos y adquisición en la industria manufacturera. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Pila del protocolo de automatización de edificios BACnet/IP: implementación totalmente administrada con descubrimiento de dispositivos, lectura y escritura de propiedades, suscripción a cambios COV y tratamiento de alarmas; dispone de cliente y servidor y puede actuar como controlador de plataformas IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Pila completa de servidores de red y de aplicación LoRaWAN: implementada en C# puro, conecta puertas de enlace Semtech y realiza el registro OTAA/ABP, la programación de enlaces descendentes Class A/C y la persistencia de datos. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Plataforma IoT ligera y puerta de enlace de borde: recoge datos de dispositivos con los controladores de NewLife.IoT, los comunica por HTTP/MQTT y transmite órdenes de control; puede usarse como base para plataformas personalizadas. | — |
| **Telemática vehicular** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Cadena completa de localización y supervisión vehicular JT/T 808: cubre las tres versiones del protocolo (2011, 2013 y 2019) y más de 70 cuerpos de mensaje, e incluye puerta de enlace TCP, gestión web y servicios de consumo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protocolo de interconexión entre plataformas regulatorias JT/T 809: proporciona cliente y servidor para plataformas de supervisión de transporte de nivel superior e inferior, admite cifrado del enlace y cubre las tres versiones 2011/2013/2019 de mensajes de negocio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protocolo de vídeo a bordo JT/T 1078: analiza RTP y lo remultiplexa a FLV/fMP4; ofrece acceso TCP/UDP, transmisión en directo por HTTP/WebSocket y reproducción de grabaciones. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Componentes de dominio** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Biblioteca de documentos de oficina de código abierto para .NET: lee y escribe Excel, Word, PPT, PDF y otros formatos sin dependencias externas, y ofrece instantáneas estructurales y parches por anclas para la edición asistida por IA. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Biblioteca multiplataforma de procesamiento de audio para .NET: prioriza la implementación totalmente administrada de códecs, DSP, preprocesamiento de voz y lectura y escritura de contenedores, con una cadena de señal que se puede combinar libremente. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Biblioteca de vídeo .NET para supervisión IoT y streaming en tiempo real: organiza códecs, contenedores y envío de flujos mediante una API a nivel de fotograma, y cubre escenarios como ONVIF y GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Unifica los servicios geográficos de Baidu, AMap, Tencent, Tianditu y otros mediante una sola interfaz IMap, con conversión de coordenadas y protección por circuit breaker para varias claves; cambiar de proveedor no requiere modificar el código de negocio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Biblioteca de geolocalización IPv4 para servidores: sin conexión realiza búsquedas binarias sobre memoria mapeada para evitar cargar toda la tabla, en línea es opcional y usa caché, y los archivos de datos se actualizan automáticamente. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Biblioteca sin conexión de festivos chinos para control de asistencia, turnos y facturación: incluye los calendarios de vacaciones y días de ajuste laboral de cada año, puede calcular años futuros y añade el calendario lunar y los veinticuatro términos solares. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Herramientas y productos** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Caja de herramientas sin conexión y multiplataforma para desarrolladores y operaciones: reúne generación de código, depuración de redes y dispositivos industriales, cifrado y descifrado, expresiones regulares y procesamiento de texto, entre otras capacidades habituales. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Biblioteca para controlar el orden de ejecución de pruebas xUnit: permite ejecutarlas en el orden del código fuente o establecer prioridades con el atributo TestOrder, para que las pruebas con dependencias se ejecuten según lo esperado. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host de servidor proxy: un solo proceso aloja a la vez reenvío de puertos NAT, proxy HTTP directo e inverso; puede instalarse como servicio del sistema y admite recarga en caliente de la configuración y NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Plataforma Git autoalojada lista para usar: admite repositorios públicos y privados, permisos de equipo y personales en dos niveles, y ofrece navegación de código, revisión con Blame y auditoría de operaciones. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Instalador del entorno de ejecución .NET que puede iniciarse desde hosts antiguos: elige automáticamente la versión LTS/STS según el sistema y la instala de forma silenciosa, incluso en Windows y Linux antiguos. | — |

> Las insignias corresponden al paquete NuGet principal de cada proyecto; OPC muestra juntos los dos paquetes UA y DA, y los demás paquetes de temas, extensiones y satélites figuran en su página de NuGet. Los demás componentes no incluidos en la tabla (extensiones de Office, controladores de protocolo, temas de interfaz, etc.) están en la [organización NewLifeX](https://github.com/NewLifeX) y en [newlifex.com](https://newlifex.com).

## Equipo

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

El equipo NewLife se fundó en 2002 y lleva más de veinte años dedicado al ecosistema tecnológico .NET, Internet de las Cosas e IA. Lidera cerca de cien proyectos de código abierto, de los cuales 48 son proyectos principales recogidos en el mapa del ecosistema, y se guía por el lema «en el aprendizaje no hay antigüedad: quien domina es maestro».

Los proyectos de código abierto abarcan sectores como energía eléctrica, logística y paquetería, salud, electrónica automotriz, control industrial, educación, comercio electrónico transfronterizo, gestión empresarial, Internet, big data y tecnología de la información de innovación nacional, y ofrecen a estos sectores soluciones integradas de software y hardware.

Los componentes de código abierto acumulan <!--nuget-total:start-->6.97M<!--nuget-total:end--> descargas en NuGet (cómputo de todo el ecosistema, a fecha de 2026-12).

Sitio web: https://newlifex.com · Organización de código abierto: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Cuenta oficial de WeChat: 智能大石头 (escanea para seguir)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licencia

Este proyecto se distribuye bajo la licencia [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 Equipo NewLife. Puede usarlo, modificarlo y redistribuirlo libremente.

> Si este proyecto le resulta útil, no dude en darle una estrella, compartirlo con su equipo o enviar sugerencias de mejora mediante Issue/PR.
