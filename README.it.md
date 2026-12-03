# NewLife.AntJob - Scheduling delle formiche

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ Questa traduzione può essere meno aggiornata; il [README in inglese](README.md) è la versione di riferimento.

**AntJob** è una piattaforma per lo scheduling distribuito di attività e dati in tempo reale, sviluppata interamente in .NET: ogni job di grandi dimensioni viene suddiviso in slice parallele di tempo/dati, distribuito a nodi di esecuzione elastici, ritentato in caso di errore e rieseguito per il backfill, con una console web per il monitoraggio in tempo reale.

Codice sorgente: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Demo live (ambiente ospitato): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**Indice**: [Avvio rapido](#avvio-rapido) · [Funzionalità principali](#funzionalità-principali) · [Mappa dell'ecosistema](#mappa-dellecosistema) · [Documentazione](#documentazione) · [Contribuire](#contribuire) · [Team](#team) · [Licenza](#licenza)

## Avvio rapido

### Installazione

```bash
dotnet add package NewLife.AntJob
```

### Template (consigliato)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Esempio minimo

Il codice seguente si trova in [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Creare un progetto .NET Core 3.1+ e fare riferimento ad AntJob da NuGet. Istanziare uno Scheduler e configurare un provider di rete.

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

Aggiungere il primo handler per un job pianificato:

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

Gli handler dei job devono ereditare da `Handler` e sovrascrivere `Execute` per implementare la logica di business. I valori Time e Step impostati nel costruttore sono usati solo per la prima registrazione; le modifiche successive si effettuano dalla console.

Oppure usare un handler asincrono per un job pianificato:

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

### Esecuzione

Al primo avvio prova automaticamente a connettersi a `tcp://127.0.0.1:9999` e `tcp://ant.newlifex.com:9999` (attivo/standby), in base alla configurazione `AntSetting`. Se `Server` è configurato con un indirizzo `http(s)://`, passa automaticamente al canale HTTP e riceve le notifiche downstream via WebSocket.

Esempio di log:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Console web e reset

Distribuire AntJob.Web (IIS / Kestrel / Docker) e poi modificare l'impostazione Server del client in modo che punti all'indirizzo del servizio. Non serve un AntServer separato:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Dopo l'accesso, il client stabilisce tramite heartbeat HTTP una connessione WebSocket persistente a `/AntJob/Notify` per ricevere notifiche di modifica dei job e di arrivo dei messaggi; se WebSocket non è disponibile, continua a funzionare con l'intervallo di polling. Una volta abilitato un job nella console, il centro di scheduling suddivide le attività per punto temporale e le distribuisce: è possibile vedere i dettagli delle attività, ritentare gli errori e reimpostare in blocco le attività per ricalcolare lo storico. Avviare più Agent per scalare orizzontalmente: ogni attività viene eseguita da un solo nodo e gli errori vengono ritentati secondo i criteri configurati.

### Solo pianificazione su file locale

Se `NetworkJobProvider` non è configurato, viene usato il provider locale predefinito, adatto al debug offline su una singola macchina.

### Docker (esempio)

> Non è ancora disponibile un'immagine ufficiale; è possibile crearne una all'interno della propria organizzazione:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Topologie di distribuzione

| Topologia | Descrizione |
| --- | --- |
| Istanza singola | Web + Server + JobApp sulla stessa macchina per sviluppo e test |
| Alta disponibilità con doppio centro | Due indirizzi del centro di scheduling separati da virgola (attivo/standby), con failover automatico del client |
| Cluster multi-esecuzione | Più nodi di esecuzione, raggruppati per business o carico, collegati a un centro di scheduling unificato |
| Ibrida | Doppio centro + più nodi di esecuzione in produzione; cluster separati per test/staging |

## Funzionalità principali

AntJob usa l'idea delle «formiche che trasportano la casa» per suddividere qualsiasi attività di grandi dimensioni in piccoli pezzi eseguibili in parallelo. L'idea è nata a Lujiazui, Shanghai, durante la crisi finanziaria del 2008, come risposta all'esigenza urgente delle istituzioni finanziarie di un'analisi dati a basso costo e ad alta efficienza. Sistemi comparabili includono XxlJob, Quartz, Hangfire, Airflow (in alcuni scenari) e cluster di script pianificati sviluppati internamente; AntJob punta su «slicing di dati/tempo + retry + modalità multiple unificate» e sull'integrazione non invasiva con l'ecosistema .NET esistente dell'azienda, validata da uno scheduling su scala di migliaia di miliardi e da decine di miliardi di record di pulizia dati.

<details>
<summary><b>Casi d'uso tipici</b> (4)</summary>

| Scenario | Perché AntJob è adatto |
| --- | --- |
| Log / ordini / transazioni / dati di dispositivi su larga scala | Estrazione continua e calcolo in tempo reale su insiemi di dati in continua crescita |
| Aggregazione a finestra temporale scorrevole | Finestre a secondi / minuti / ore / giorni / Cron personalizzate, calcolate slice per slice |
| Backfill e ricalcolo dei dati | Gli intervalli storici possono essere reimpostati e rieseguiti senza influire sulle finestre attive |
| Elaborazione batch ad alta concorrenza | Distribuzione su più data center con un numero elastico di nodi |

</details>

<details>
<summary><b>Capacità principali</b> (11)</summary>

| Capacità | Cosa offre |
| --- | --- |
| Modalità di pianificazione multiple | Tempo, finestra dati, messaggi, Cron, istruzioni SQL e script dinamici C# |
| Slicing tempo/dati dei job | Fino alla granularità del secondo, con recupero, backfill e reset in blocco |
| Consegna affidabile delle attività | Nuovo tentativo automatico ritardato in caso di errore, tollerante a errori transitori delle dipendenze |
| Cluster elastico | Nodi di esecuzione naturalmente stateless, scalabili in aumento o riduzione in qualsiasi momento |
| Protocolli di comunicazione | HTTP REST + notifiche downstream WebSocket (predefinito consigliato), compatibile con NewLife.Remoting TCP RPC |
| Monitoraggio visivo | Console web per curve dei job in tempo reale, stato delle attività e nodi online |
| Pannello dei job | Regolazione dinamica dei parametri e statistiche di runtime dalla console |
| Provider collegabili | Implementazioni `IJobProvider` per sorgenti di rete, file e locali personalizzate |
| Dipendenze leggere | Il core si basa sull'ecosistema NewLife (logging, configurazione, tracing), riducendo la complessità esterna |
| Multipiattaforma e multi-TFM | Da .NET Framework 4.5 a .NET 8/9 |
| Strong naming e compatibilità a lungo termine | Comodo per il deployment privato aziendale e il confezionamento secondario |

</details>

<details>
<summary><b>Modalità di pianificazione</b> (5)</summary>

| Modalità | Caso d'uso, granularità e campi chiave |
| --- | --- |
| Tempo / Cron | Attività periodiche generali con granularità da secondi a Cron, gestite da `Job.Time` / `Cron`; le espressioni Cron sostituiscono gli intervalli fissi Start+Step |
| Dati (finestra temporale) | Elabora i dati appena aggiunti per slice temporale (da secondi a qualsiasi finestra), gestiti da Start / End; le finestre mancanti vengono riempite automaticamente, ideale per calcoli scorrevoli su tabelle journal e log |
| Messaggi | Modalità passiva e in tempo reale guidata dai messaggi: il `Body` di un messaggio esterno (push/queue) diventa un'attività |
| SQL / guidato dai dati | Scansiona una tabella di dati e la suddivide per chiave primaria/tempo (batch); componente di estensione spesso usato per backfill storico o migrazione massiva |
| Script dinamico C# | Esperimenti rapidi e hot update per piccole logiche; lo script viene compilato ed eseguito a runtime, con limiti di permessi/sandbox |

</details>

<details>
<summary><b>Architettura e moduli principali</b> (9)</summary>

| Componente | Responsabilità |
| --- | --- |
| AntJob.Server | Logica server del centro di scheduling: metadati Job e Task, slicing, assegnazione e criteri di retry |
| AntJob.Web | Piattaforma di gestione visuale basata su NewLife.Cube: isolamento multi-tenant per App, permessi, monitoraggio |
| AntJob (libreria) | SDK client: astrazioni Scheduler e Handler, comunicazione di rete, wrapper di contesto |
| AntJob.Extensions | Tipi di pianificazione estesi: SqlMessage, DataHandler, MessageHandler, CSharpHandler, ecc. |
| Samples | Progetti di esempio (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Motore di scheduling principale che gestisce il ciclo di vita degli handler e la distribuzione delle attività |
| Handler | Classe base per i moduli di business; ogni modulo implementa `Execute` / `ExecuteAsync` |
| IJobProvider | Provider della sorgente delle attività con supporto a sorgenti di rete, locali e personalizzate |
| JobContext | Ambiente di esecuzione e stato di un'attività, incluse statistiche e helper di logging |

</details>

<details>
<summary><b>Affidabilità e coerenza</b> (6)</summary>

| Garanzia | Come funziona |
| --- | --- |
| Assegnazione atomica delle attività | Un determinato ID attività viene acquisito da un solo nodo |
| Macchina a stati | Ready -> Processing -> Completed / Error / Cancelled |
| Retry automatico | Le attività fallite vengono ritentate dopo un ritardo (1 minuto per impostazione predefinita), fino a N volte (configurabile) |
| Meccanismo di reset | Reset in blocco di un intervallo storico per il ricalcolo (backfill / correzione) |
| Idempotenza | La logica di business deve implementare scritture idempotenti basate su chiavi primarie/finestre temporali |
| Heartbeat e tabella online | Rilevamento in tempo reale dei nodi online/offline, a supporto dello scaling elastico |

</details>

<details>
<summary><b>Configurazione</b> (7)</summary>

| Impostazione | Significato |
| --- | --- |
| `Server` | Indirizzo/i del centro di scheduling. `http(s)://` usa il canale HTTP + WebSocket, `tcp://` il canale compatibile RPC, ad es. `https://a.example.com,https://b.example.com` o `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Credenziali per l'isolamento delle applicazioni, registrate automaticamente o distribuite manualmente |
| `Debug` | Interruttore di debug che produce log più dettagliati |
| `UseRegistry` | Indica se risolvere gli indirizzi dei servizi tramite il registry Stardust (predefinito true); impostare false quando ci si connette direttamente tramite un gateway |
| `MessageIdlePeriod` | Periodo di richiesta inattiva per i job di tipo messaggio, in secondi (predefinito 15); una notifica di messaggio sul canale HTTP lo risveglia immediatamente |
| Database | Le connessioni lato Web/Server creano automaticamente le tabelle tramite il reverse engineering di XCode |
| Integrazione Stardust | Funzionalità opzionali di registry, APM e centro di configurazione per il lato Web/Server |

</details>

<details>
<summary><b>Meccanismi di estensione</b> (6)</summary>

| Meccanismo | Come si usa |
| --- | --- |
| Handler personalizzato | Ereditare da `Handler`, sovrascrivere `Execute(JobContext ctx)` e restituire il numero di elementi elaborati con successo |
| Provider di sorgente dati personalizzato | Implementare `IJobProvider` (ad esempio Kafka / Redis Stream / REST) |
| Pianificazione di messaggi | `MessageHandler` trasforma un corpo di messaggio arbitrario in attività |
| SQL / guidato dai dati | `SqlMessage` + `DataHandler` scansionano e suddividono i dati |
| Script dinamici | `CSharpHandler` consente di sperimentare rapidamente tramite script (limitare i permessi in produzione) |
| Confezionamento basato su plugin | Strong naming e supporto multi-TFM permettono di ospitare gli handler in assembly separati e collegarli a caldo |

</details>

<details>
<summary><b>Prestazioni e pianificazione della capacità</b> (7)</summary>

| Voce | Indicazione |
| --- | --- |
| Volume di slice per job | Fino a decine di miliardi di record storici di attività, in base alla capacità del database |
| Throughput per nodo | Dipende dalla logica di business dell'handler; l'overhead di scheduling del framework è minimo (controllo in memoria) |
| Pressione GC | Internamente si usano pool di oggetti e cache, sfruttando le ottimizzazioni di NewLife.Core |
| Granularità delle slice | Mantenerla moderata; slice troppo fini aumentano l'overhead dei metadati di scheduling |
| Pressione sul database | Usare I/O batch o caching per ridurre il carico del database |
| Finestre di calcolo ampie | Preferire la modalità Dati con un ciclo di sottofinestre |
| Scala comprovata | Invio massivo di SMS per fondi, 6 miliardi di righe suddivise da una singola tabella, 12 milioni di ordini express al giorno, decine di miliardi di record di pulizia dati e scheduling annuale su scala di migliaia di miliardi |

</details>

<details>
<summary><b>Concetti fondamentali</b> (5)</summary>

| Concetto | Significato |
| --- | --- |
| Job | Configurazione del job: tempo/step/Cron/modalità/limite di concorrenza, ecc. |
| Task | Unità di esecuzione minima dopo l'istanziazione di un job, con punto temporale o intervallo e corpo del messaggio |
| Handler | Portatore della logica di business, il cui ciclo di vita è gestito dallo Scheduler |
| JobContext | Contesto di esecuzione di un'attività, inclusi Task, statistiche e helper di logging |
| IJobProvider | Provider della sorgente delle attività (rete/locale/personalizzato) |

</details>

<details>
<summary><b>Confronto con altri scheduler</b> (4)</summary>

| Sistema | Come si differenzia AntJob |
| --- | --- |
| Quartz.NET | Una libreria pura di scheduling/Cron; AntJob aggiunge slicing di dati/messaggi, ricalcolo e sharding semplice dei cluster |
| Hangfire | Job in background persistenti; AntJob si concentra sullo slicing continuo di tempo/dati anziché su una coda di attività una tantum |
| XXL-JOB | Ecosistema Java; AntJob è nativo .NET con modalità multiple unificate e scripting dinamico |
| Airflow | Orchestrazione DAG; AntJob è più leggero e si concentra sull'elaborazione di finestre ad alta frequenza, e può integrare Airflow |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Domanda | Risposta |
| --- | --- |
| Perché i job sono fermati per impostazione predefinita dopo la registrazione? | Per evitare molti avvii prima della configurazione dei parametri; abilitarli manualmente nella console web |
| Come ricalcolo un mese di dati? | Modificare l'ora di inizio nel pannello del job, reimpostare l'intervallo di tempo specificato oppure selezionare le attività in blocco e reimpostarle |
| Le attività fallite bloccano quelle successive? | No; le attività fallite vengono ritentate con un ritardo mentre le altre finestre continuano a essere pianificate |
| Posso usare solo HTTP/WebSocket? | Sì. Impostare `Server` su un indirizzo `http://` o `https://` e il client usa automaticamente HTTP REST + notifiche WebSocket senza un AntServer separato; gli indirizzi `tcp://` mantengono il canale compatibile RPC |
| Come limito il rischio degli script? | Disabilitare i CSharpHandler non utilizzati oppure isolarli in un processo separato con una configurazione di privilegi minimi |

</details>

<details>
<summary><b>Stato dell'aggiornamento a v4</b> (5)</summary>

| Voce | Stato |
| --- | --- |
| Accesso HTTP | Completato: AntWeb fornisce i servizi di scheduling, nessun AntServer richiesto; le notifiche downstream WebSocket sono incluse nel canale HTTP |
| Scheduling pianificato migliorato | Completato: sono supportate le espressioni Cron, che sostituiscono gradualmente il passo fisso Start+Step |
| Attività pre-generate | Pianificato: esecuzione esattamente in orario (miglioramento della precisione, da valutare) |
| Ritardo attivo delle attività | Completato: richiedere un ritardo durante l'esecuzione senza conteggiarlo come errore |
| Più modalità di scheduling | Pianificato: AntAgent regolare, con scheduling SQL / C# e in seguito modalità di estrazione e push |

</details>

<details>
<summary><b>Roadmap oltre la v4</b> (4)</summary>

| Voce | Descrizione |
| --- | --- |
| API di ritardo attivo delle attività | Valutare un ritardo durante l'esecuzione ed eseguire più tardi senza conteggiarlo come errore |
| Canali di allerta collegabili | E-mail / Webhook / WeCom e altri canali |
| Esportazione delle metriche di monitoraggio | Esportazione multidimensionale per Prometheus / OpenTelemetry |
| Livello DAG opzionale | Orchestrazione DAG / delle dipendenze dopo la stabilizzazione del core |

</details>

### Diagrammi di architettura

Topologia dei componenti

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

Applicazione job (implementa IJob)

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

Architettura master/slave del centro di scheduling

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

## Mappa dell'ecosistema

NewLife è un ecosistema a livelli di progetti open source con versioni indipendenti. La mappa seguente è condivisa testualmente da ogni repository NewLife; ogni progetto rimanda al proprio repository e al pacchetto NuGet principale.

| Progetto | Funzione | Download |
| --- | --- | --- |
| **Fondamenta** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logging, configurazione, caching, rete, serializzazione, pianificazione e tracciamento APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dati: tabelle singole su scala di decine di miliardi di righe, sharding automatico, separazione lettura/scrittura, oltre 10 database. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Libreria di rete ad alte prestazioni: 1,77 M pps / 14,5 Gbps su una singola macchina (TCP 1KB, 2026-10), 4 M connessioni TCP persistenti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Comunicazione di protocollo e framework RPC per applicazioni client/server e dispositivi IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Installa applicazioni .NET come servizi di sistema operativo: servizi Windows e systemd di Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Modelli di progetto `dotnet new` per console, web, API, servizi, dati e IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dati e messaggistica** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis con latenza in microsecondi, milioni di operazioni al secondo e code di messaggi integrate. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ interamente gestito per Apache RocketMQ e Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Client e server MQTT, inclusa la connettività IoT di Alibaba Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Database ibrido in C#: embedded o in rete, relazionale, serie temporali, coda di messaggi e KV in un unico prodotto. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Driver MySql e livello di supporto basati sullo stack dati NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Driver ADO.NET TDengine interamente gestito con trasporti REST, WebSocket e RPC nativo, senza dipendenze native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Driver ADO.NET Presto/Trino in puro C# senza dipendenze di terze parti e con integrazione dell'ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web e distribuzione** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Framework rapido per piattaforme di amministrazione: permessi, SSO, server OAuth e scaffolding CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Esempio front-end disaccoppiato per Cube: back-end WebAPI con Swagger e client React, Vue e Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Piattaforma di servizi distribuiti: gestione dei nodi, APM, centro di configurazione, registry e centro di rilascio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Piattaforma di scheduling per attività distribuite e dati in tempo reale con sharding, nuovi tentativi e backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **IA e visione** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Client unificato per 46 provider LLM, più ChatAI, un'applicazione web di chat pronta all'uso. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Base di imaging interamente gestita: modello di pixel, contratti dei codec, disegno e metadati senza alcuna dipendenza nativa. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algoritmi di visione: OCR, codici a barre, rilevamento di oggetti e riconoscimento facciale su NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine learning tabellare per .NET: trasforma tabelle di database e fogli Excel in modelli di previsione e classificazione distribuibili. | — |
| **Industriale e IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Libreria standard IoT che definisce contratti di protocollo e astrazioni dei dispositivi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementazione Modbus TCP/RTU/ASCII su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protocollo per PLC Siemens su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protocollo per PLC Omron su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protocollo per PLC Mitsubishi Melsec su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Driver di comunicazione per PLC Schneider basato su Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Client OPC per l'accesso ai dati industriali. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stack del protocollo BACnet per l'automazione degli edifici. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protocollo LoRaWAN a basso consumo per connettività IoT a lungo raggio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Piattaforma IoT open source leggera con gestione di gateway e dispositivi. | — |
| **Telematica veicolare** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protocollo di posizionamento veicolare JT/T 808: oltre 70 corpi di messaggio, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protocollo piattaforma-piattaforma JT/T 809 per le autorità dei trasporti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video a bordo veicolo JT/T 1078: parsing RTP, remuxing FLV/fMP4 e streaming live. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Componenti di dominio** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Un unico pacchetto per Excel, Word, PPT, PDF e oltre 15 formati di documento. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Audio multipiattaforma: codec, I/O dei dispositivi, DSP, container e streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, formati di container, elaborazione dei frame e streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Interfaccia unificata per Baidu, AMap, Tencent e Tianditu con geocodifica e conversione di coordinate. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolocalizzazione IPv4 con database offline mappato in memoria e fallback su API online. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Libreria per l'identificazione delle festività cinesi e dei giorni lavorativi compensati, con dati annuali integrati e supporto alle festività lunari, completamente offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Strumenti e prodotti** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Cassetta degli attrezzi per sviluppatori: rete, porta seriale, crittografia, regex, Modbus e MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Estensioni per gli unit test: classi base di test, test basati su dati e supporto alla dependency injection. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sistema di gestione del codice sorgente Git ospitato autonomamente. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installa automaticamente il runtime .NET corrispondente quando viene avviato da un host meno recente. | — |

> I badge mostrano il pacchetto principale di ogni progetto; i pacchetti di tema, estensione e satellite sono elencati nelle rispettive pagine NuGet. Gli oltre 30 pacchetti non elencati qui (FTP, estensioni Office, driver di protocollo e altro) sono disponibili nell'[organizzazione NewLifeX](https://github.com/NewLifeX) e su [newlifex.com](https://newlifex.com).

## Documentazione

| Documento | Descrizione |
| --- | --- |
| [Requisiti](Doc/需求文档.md) | Visione, obiettivi principali, requisiti funzionali dei 7 moduli principali e l'elenco delle funzionalità rinviate |
| [Elenco delle funzionalità](Doc/功能清单.md) | Monitoraggio tridimensionale (implementazione/test/commenti) di 85 funzionalità (incluso il controllo obbligatorio di suddivisione) |
| [Architettura](Doc/架构设计.md) | Architettura a livelli, responsabilità dei componenti principali, diagrammi di sequenza dei processi chiave, decisioni di progettazione |
| [Distribuzione HTTP e WebSocket](Doc/HTTP与WebSocket部署.md) | Configurazione del gateway, broadcast Redis, passaggi di migrazione e checklist di risoluzione dei problemi |
| [Benchmark dei componenti principali](Doc/Benchmark/核心组件性能测试.md) | Dati di benchmark e consigli di ottimizzazione per espressioni temporali, sostituzione di template e parsing di frammenti SQL |

- Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Demo live: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Regole per README multilingua: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Contribuire

### Compilazione e test

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` compila, esegue i test e verifica la localizzazione e il selettore di lingua del README
- Controlli README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` e `pwsh -File check-readme-structure.ps1`
- Benchmark: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Struttura del repository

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

### Rilascio

Il push di un tag con prefisso `v` (ad esempio `v5.0.2026.1024`) attiva `.github/workflows/publish.yml`. Il workflow crea i pacchetti `AntJob`, `AntJob.Extensions` e `AntJob.Web`, li pubblica su NuGet.org e GitHub Packages e genera una GitHub Release le cui note provengono dalla sezione corrispondente di `ChangeLog.md` (gli asset includono nupkg e snupkg). Un'esecuzione manuale pubblica solo i pacchetti e non crea una Release. Anche i commit su master che toccano `AntJob/` o `AntJob.Extensions/` producono pacchetti beta tramite `publish-beta.yml`.

### Feedback

- Prima di inviare, assicurarsi che `dotnet build` e i test pertinenti passino; seguire lo stile di codice del repository.
- Segnalare bug e suggerimenti tramite [Issue](https://github.com/NewLifeX/AntJob/issues); Star e PR sono benvenute.

## Team

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Fondato nel 2002, il team NewLife si occupa da più di due decenni dell'ecosistema .NET e IoT, mantiene quasi 100 progetti open source (44 dei quali sono il nucleo di questa mappa) e offre soluzioni integrate hardware e software per i settori energia, logistica, sanità, controllo industriale e internet. Il nostro motto è "l'apprendimento non ha anzianità — la padronanza conquista il rispetto".

I componenti open source sono stati scaricati <!--nuget-total:start-->6.48M<!--nuget-total:end--> volte da NuGet (a livello di ecosistema, al 2026-10).

Sito web: https://newlifex.com · Organizzazione open source: https://github.com/NewLifeX

<details>
<summary>Account ufficiale WeChat: 智能大石头 (scansiona per seguire)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licenza

Questo progetto è distribuito con licenza [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. È possibile usarlo, modificarlo e ridistribuirlo liberamente.

> Se questo progetto ti è utile, lasciagli una Star, condividilo con il tuo team o invia suggerimenti di miglioramento tramite Issue/PR.
