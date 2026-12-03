# NewLife.AntJob - Mierenplanning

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

**AntJob** is een volledig in .NET gebouwd platform voor gedistribueerde taken en realtime gegevensplanning: elke grote taak wordt opgesplitst in parallelle tijd- en gegevenssegmenten, verdeeld over elastische werkknooppunten, bij fouten opnieuw geprobeerd en voor backfills opnieuw afgespeeld, met een webconsole voor live monitoring.

Open source: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Handleiding: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Live demo (gehoste omgeving): [http://ant.newlifex.com](http://ant.newlifex.com/)  

> ⚠️ Deze vertaling kan verouderd zijn; de [Engelse README](README.md) is de gezaghebbende versie.

**Inhoud**: [Snelstart](#snelstart) · [Hoofdfuncties](#hoofdfuncties) · [Ecosysteemkaart](#ecosysteemkaart) · [Documentatie](#documentatie) · [Bijdragen](#bijdragen) · [Team](#team) · [Licentie](#licentie)

## Snelstart

### Installatie

```bash
dotnet add package NewLife.AntJob
```

### Sjabloon (aanbevolen)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Minimaal voorbeeld

De volgende broncode staat in [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Maak een .NET Core 3.1+-project en voeg een verwijzing naar AntJob uit NuGet toe. Maak een Scheduler-instantie en configureer een netwerkprovider.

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

Voeg de eerste handler voor een geplande job toe:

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

Job-handlers moeten overerven van `Handler` en `Execute` overschrijven om de bedrijfslogica te implementeren. De Time en Step die in de constructor worden ingesteld, gelden alleen voor de eerste registratie; latere wijzigingen verlopen via de console.

Of gebruik een asynchrone handler voor een geplande job:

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

### Uitvoeren

Bij de eerste start probeert de client automatisch verbinding te maken met `tcp://127.0.0.1:9999` en `tcp://ant.newlifex.com:9999` (actief/stand-by), op basis van de configuratie `AntSetting`. Als `Server` een `http(s)://`-adres bevat, schakelt hij automatisch over op het HTTP-kanaal en ontvangt hij downstreammeldingen via WebSocket.

Voorbeeld van een logboek:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Webconsole en resetten

Implementeer AntJob.Web (IIS / Kestrel / Docker) en wijzig daarna de instelling `Server` van de client naar het serviceadres. Een aparte AntServer is niet nodig:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Nadat de client is ingelogd, opent hij via HTTP-heartbeats een langdurige WebSocket-verbinding naar `/AntJob/Notify` om meldingen over jobwijzigingen en binnenkomende berichten te ontvangen; als WebSocket niet beschikbaar is, blijft hij werken op het polling-interval. Zodra een job in de console is ingeschakeld, splitst het planningscentrum de taken op tijdstip en verdeelt ze: je kunt taakdetails bekijken, fouten opnieuw proberen en taken in bulk resetten om de geschiedenis opnieuw te berekenen. Start meerdere agents om horizontaal te schalen — elke taak wordt door precies één knooppunt uitgevoerd en fouten worden volgens beleid opnieuw geprobeerd.

### Alleen lokale bestandsplanning

Als `NetworkJobProvider` niet is geconfigureerd, wordt de standaard lokale provider gebruikt; die is geschikt voor offline debuggen op één machine.

### Docker (illustratief)

> Er is nog geen officieel image beschikbaar; je kunt er zelf een bouwen binnen je organisatie:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Implementatietopologieën

| Topologie | Beschrijving |
| --- | --- |
| Enkele instantie | Web + Server + JobApp op dezelfde machine voor ontwikkeling en tests |
| Hoge beschikbaarheid met twee centra | Twee door komma's gescheiden adressen van het planningscentrum (actief/stand-by), met automatische failover van de client |
| Cluster met meerdere uitvoeringsknooppunten | Meerdere uitvoeringsknooppunten, gegroepeerd naar bedrijfsonderdeel of belasting, verbonden met één centraal planningscentrum |
| Hybride | Twee centra + meerdere uitvoeringsknooppunten in productie; aparte clusters voor test/staging |

## Hoofdfuncties

AntJob gebruikt het idee van “mieren die een huis verhuizen” om elke grote taak op te splitsen in kleine stukken die parallel kunnen draaien. Het idee ontstond in 2008 in Lujiazui, Shanghai, tijdens de financiële crisis, als antwoord op de dringende behoefte van financiële instellingen aan goedkope en efficiënte gegevensanalyse. Vergelijkbare systemen zijn XxlJob, Quartz, Hangfire, Airflow (in bepaalde scenario's) en zelfgebouwde clusters van geplande scripts; AntJob benadrukt “gegevens-/tijdssegmenten + herhaling + uniforme meervoudige modi” en niet-invasieve integratie in het bestaande .NET-ecosysteem van een onderneming, bewezen door planning op biljoenenschaal en gegevensopschoningsrecords van tientallen miljarden.

<details>
<summary><b>Typische toepassingsscenario's</b> (4)</summary>

| Scenario | Waarom AntJob past |
| --- | --- |
| Enorme logboeken / bestellingen / transacties / apparaatgegevens | Continue extractie en realtime berekeningen over steeds groeiende gegevensverzamelingen |
| Rollerende aggregatie per tijdvenster | Seconden-, minuten-, uren- en dagenvensters of aangepaste Cron-vensters worden segment voor segment berekend |
| Gegevens backfillen en herberekenen | Historische bereiken kunnen opnieuw worden gereset en afgespeeld zonder lopende vensters te beïnvloeden |
| Hoogparallelle batchverwerking | Verdeeld over datacenters met een elastisch aantal knooppunten |

</details>

<details>
<summary><b>Kernmogelijkheden</b> (11)</summary>

| Mogelijkheid | Wat het je oplevert |
| --- | --- |
| Meerdere planningsmodi | Tijd, gegevensvenster, bericht, Cron, SQL-instructies en dynamische C#-scripts |
| Tijd- en gegevenssegmentering per job | Tot op secondeniveau, met inhaalslag, backfill en bulk-reset |
| Betrouwbare taakaflevering | Automatische herhaling met vertraging bij fouten, bestand tegen tijdelijke uitval van afhankelijkheden |
| Elastisch cluster | Van nature staatloze uitvoeringsknooppunten die op elk moment kunnen opschalen of afschalen |
| Communicatieprotocollen | HTTP REST + WebSocket-downstreammeldingen (aanbevolen standaard), compatibel met NewLife.Remoting TCP RPC |
| Visuele monitoring | Webconsole voor realtime jobcurves, taakstatus en online knooppunten |
| Jobpaneel | Dynamische parameteraanpassing plus runtimestatistieken vanuit de console |
| Inplugbare providers | `IJobProvider`-implementaties voor netwerk-, bestands- en lokale aangepaste bronnen |
| Lichte afhankelijkheden | De kern leunt op het eigen NewLife-ecosysteem (logboekregistratie, configuratie, tracing) en beperkt zo de externe complexiteit |
| Platformonafhankelijk en multi-TFM | Van .NET Framework 4.5 tot .NET 8/9 |
| Sterke namen en langdurige compatibiliteit | Handig voor private implementatie en secundaire verpakking binnen ondernemingen |

</details>

<details>
<summary><b>Planningsmodi</b> (5)</summary>

| Modus | Gebruiksscenario, granulariteit en belangrijkste velden |
| --- | --- |
| Tijd / Cron | Algemene periodieke taken met granulariteit van seconden tot Cron, aangestuurd door `Job.Time` / `Cron`; Cron-expressies vervangen vaste Start+Step-intervallen |
| Gegevens (tijdvenster) | Verwerkt nieuw toegevoegde gegevens per tijdssegment (van seconde tot willekeurig venster), aangestuurd door Start / End; ontbrekende vensters worden automatisch aangevuld, ideaal voor rollende berekeningen over journaal- en logtabellen |
| Bericht | Passieve, realtime berichtgestuurde modus: de `Body` van een van buitenaf gepusht of uit een wachtrij afkomstig bericht wordt een taak |
| SQL / gegevensgestuurd | Doorzoekt een gegevenstabel en splitst die op primaire sleutel of tijd (batch); een uitbreidingscomponent die vaak wordt gebruikt voor historische backfill of bulkmigratie |
| Dynamisch C#-script | Snelle experimenten en hot updates voor kleine logica; het script wordt tijdens runtime gecompileerd en uitgevoerd, binnen de grenzen van rechten en sandbox |

</details>

<details>
<summary><b>Architectuur en kernmodules</b> (9)</summary>

| Component | Verantwoordelijkheid |
| --- | --- |
| AntJob.Server | Serverlogica van het planningscentrum: metadata van jobs en taken, segmentering, toewijzing en herhalingsbeleid |
| AntJob.Web | Visueel beheerplatform op basis van NewLife.Cube: app-isolatie per tenant, machtigingen en monitoring |
| AntJob (bibliotheek) | Client-SDK: Scheduler- en Handler-abstracties, netwerkcommunicatie en contextwrappers |
| AntJob.Extensions | Uitgebreide planningstypen: SqlMessage, DataHandler, MessageHandler, CSharpHandler enz. |
| Samples | Voorbeeldprojecten (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Kernplanningsengine die de levenscycli van handlers en de taakverdeling beheert |
| Handler | Basisklasse voor bedrijfsmodules; elke module implementeert `Execute` / `ExecuteAsync` |
| IJobProvider | Provider voor taakbronnen met ondersteuning voor netwerk-, lokale en aangepaste bronnen |
| JobContext | Uitvoeringsomgeving en -status van één taak, inclusief statistieken en hulpmiddelen voor logboekregistratie |

</details>

<details>
<summary><b>Betrouwbaarheid en consistentie</b> (6)</summary>

| Garantie | Werking |
| --- | --- |
| Atomaire taaktoewijzing | Een bepaalde taak-ID wordt door precies één knooppunt verworven |
| Toestandsmachine | Ready -> Processing -> Completed / Error / Cancelled |
| Automatische herhaling | Mislukte taken worden na een vertraging (standaard 1 minuut) opnieuw geprobeerd, tot N keer (configureerbaar) |
| Resetmechanisme | Een historisch bereik wordt in bulk gereset en opnieuw berekend (backfill / correctie) |
| Idempotentie | Bedrijfslogica moet idempotente schrijfacties implementeren op basis van primaire sleutels en tijdvensters |
| Heartbeat en online-tabel | Realtime detectie van online en offline knooppunten, ter ondersteuning van elastisch schalen |

</details>

<details>
<summary><b>Configuratie</b> (7)</summary>

| Instelling | Betekenis |
| --- | --- |
| `Server` | Adres(sen) van het planningscentrum. `http(s)://` gebruikt het HTTP- + WebSocket-kanaal, `tcp://` het RPC-compatibele kanaal, bijvoorbeeld `https://a.example.com,https://b.example.com` of `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Inloggegevens voor applicatie-isolatie, automatisch geregistreerd of handmatig verstrekt |
| `Debug` | Debugschakelaar die uitgebreidere logboeken uitvoert |
| `UseRegistry` | Bepaalt of serviceadressen via de Stardust-registry worden opgelost (standaard true); zet dit op false bij een directe verbinding via een gateway |
| `MessageIdlePeriod` | Interval van lege aanvragen voor jobs van het berichttype, in seconden (standaard 15); een berichtmelding via het HTTP-kanaal wekt de client onmiddellijk |
| Database | Verbindingen aan web- en serverzijde maken tabellen automatisch aan via XCode-reverse-engineering |
| Stardust-integratie | Optionele registry-, APM- en configuratiecentrummogelijkheden voor de web- en serverzijde |

</details>

<details>
<summary><b>Uitbreidingsmechanismen</b> (6)</summary>

| Mechanisme | Gebruik |
| --- | --- |
| Aangepaste handler | Erf van `Handler`, overschrijf `Execute(JobContext ctx)` en retourneer het aantal succesvol verwerkte items |
| Aangepaste gegevensbronprovider | Implementeer `IJobProvider` (bijvoorbeeld Kafka / Redis Stream / REST) |
| Berichtplanning | `MessageHandler` maakt van een willekeurige berichtinhoud taken |
| SQL / gegevensgestuurd | `SqlMessage` + `DataHandler` doorzoeken en segmenteren gegevens |
| Dynamische scripts | `CSharpHandler` maakt snel uitproberen via scripts mogelijk (beperk rechten in productie) |
| Plug-inverpakking | Sterke namen en multi-TFM-ondersteuning maken het mogelijk handlers in afzonderlijke assembly's onder te brengen en hot te pluggen |

</details>

<details>
<summary><b>Prestaties en capaciteitsplanning</b> (7)</summary>

| Item | Richtlijn |
| --- | --- |
| Segmentvolume per job | Tot tientallen miljarden historische taakrecords, afhankelijk van de databasecapaciteit |
| Doorvoer per knooppunt | Hangt af van de bedrijfslogica van de handler; de planningskosten van het framework zijn minimaal (in-memory planningssturing) |
| GC-druk | Intern worden objectpools en caches gebruikt, waardoor de optimalisaties van NewLife.Core worden benut |
| Segmentgranulariteit | Houd die gematigd; te fijne segmenten verhogen de metadatakosten van de planning |
| Databasedruk | Gebruik batch-I/O of caching om de databasebelasting te verlagen |
| Grote berekeningsvensters | Geef de voorkeur aan de gegevensmodus met een lus over subvensters |
| Bewezen schaal | Massale sms-verzending voor fondsen, 6 miljard rijen uit één enkele tabel gesegmenteerd, 12 miljoen expresbestellingen per dag, tientallen miljarden gegevensopschoningsrecords en jaarlijkse planning op biljoenenschaal |

</details>

<details>
<summary><b>Kernconcepten</b> (5)</summary>

| Concept | Betekenis |
| --- | --- |
| Job | Jobconfiguratie: tijd/step/Cron/modus/gelijktijdigheidslimiet enz. |
| Task | Kleinste uitvoeringseenheid nadat een job is geïnstantieerd, met een tijdstip of interval en berichtinhoud |
| Handler | Drager van bedrijfslogica, waarvan de levenscyclus door de Scheduler wordt beheerd |
| JobContext | Uitvoeringscontext van één taak, inclusief de Task, statistieken en hulpmiddelen voor logboekregistratie |
| IJobProvider | Provider voor taakbronnen (netwerk/lokaal/aangepast) |

</details>

<details>
<summary><b>Vergelijking met andere schedulers</b> (4)</summary>

| Systeem | Verschil met AntJob |
| --- | --- |
| Quartz.NET | Een pure plannings- en Cron-bibliotheek; AntJob voegt gegevens- en berichtsegmentering, herberekening en eenvoudige clustersharding toe |
| Hangfire | Persistente achtergrondtaken; AntJob richt zich op continue tijd- en gegevenssegmentering in plaats van een eenmalige taakwachtrij |
| XXL-JOB | Java-ecosysteem; AntJob is .NET-native met uniforme meervoudige modi en dynamische scripts |
| Airflow | DAG-orkestratie; AntJob is lichter en richt zich op hoogfrequente vensterverwerking en kan Airflow aanvullen |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Vraag | Antwoord |
| --- | --- |
| Waarom staan jobs na registratie standaard uit? | Om te voorkomen dat er veel taken starten voordat de parameters zijn geconfigureerd; schakel ze handmatig in via de webconsole |
| Hoe bereken ik een maand aan gegevens opnieuw? | Wijzig de starttijd in het jobpaneel, reset het opgegeven tijdsbereik of selecteer taken in bulk en reset ze |
| Blokkeren mislukte taken de volgende taken? | Nee; mislukte taken worden met vertraging opnieuw geprobeerd terwijl andere vensters gewoon worden gepland |
| Kan ik uitsluitend HTTP/WebSocket gebruiken? | Ja. Stel `Server` in op een `http://`- of `https://`-adres en de client gebruikt automatisch HTTP REST + WebSocket-meldingen zonder aparte AntServer; `tcp://`-adressen behouden het RPC-compatibele kanaal |
| Hoe beperk ik het risico van scripts? | Schakel ongebruikte CSharpHandler uit of isoleer die in een apart proces met minimale rechten |

</details>

<details>
<summary><b>Voortgang van de v4-upgrade</b> (5)</summary>

| Item | Status |
| --- | --- |
| HTTP-toegang | Klaar: AntWeb levert de planningsdiensten, geen AntServer nodig; WebSocket-downstreammeldingen zitten in het HTTP-kanaal |
| Verbeterde geplande uitvoering | Klaar: Cron-expressies worden ondersteund en vervangen geleidelijk de vaste Start+Step-stappen |
| Vooraf gegenereerde taken | Gepland: precies op tijd uitvoeren (nauwkeurigheidsverbetering, nog te evalueren) |
| Actieve taakvertraging | Klaar: tijdens de uitvoering om uitstel vragen zonder dat dit als fout telt |
| Meer planningsmodi | Gepland: reguliere AntAgent, inclusief SQL- en C#-planning, later gevolgd door extractie- en pushmodus |

</details>

<details>
<summary><b>Roadmap na v4</b> (4)</summary>

| Item | Beschrijving |
| --- | --- |
| API voor actieve taakvertraging | Tijdens de uitvoering een vertraging evalueren en later uitvoeren zonder dat dit als fout telt |
| Inplugbare meldingskanalen | E-mail / Webhook / WeCom en andere kanalen |
| Export van monitoringmetrieken | Meerdimensionale export voor Prometheus / OpenTelemetry |
| Optionele DAG-laag | DAG- en afhankelijkheidsorkestratie nadat de kern stabiel is |

</details>

### Architectuurdiagrammen

Componenttopologie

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

Jobapplicatie (implementeert IJob)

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

Master/slave-architectuur van het planningscentrum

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

## Ecosysteemkaart

NewLife is een gelaagd ecosysteem van onafhankelijk geversioneerde open-sourceprojecten. De onderstaande kaart wordt woordelijk gedeeld door elke NewLife-repository; elk project linkt naar zijn repository en zijn primaire NuGet-pakket.

| Project | Wat het doet | Downloads |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logboekregistratie, configuratie, caching, netwerken, serialisatie, planning en APM-tracing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Data-middleware: enkele tabellen op de schaal van tientallen miljarden rijen, automatische sharding, lees-/schrijfsplitsing, meer dan 10 databases. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hoogperformante netwerkbibliotheek: 1,77 miljoen pps / 14,5 Gbps op één machine (TCP 1KB, 2026-10), 4 miljoen langdurige TCP-verbindingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Protocolcommunicatie en RPC-framework voor client/server-toepassingen en IoT-apparaten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Installeert .NET-toepassingen als OS-daemons: Windows-services en Linux-systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | `dotnet new`-projectsjablonen voor console-, web-, API-, service-, data- en IoT-projecten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data en messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Redis-client met latentie in microseconden, miljoenen bewerkingen per seconde en ingebouwde berichtenwachtrijen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Volledig beheerde RocketMQ-client voor Apache RocketMQ en Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-client en -server, inclusief connectiviteit met Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybride database in C#: ingebed of via het netwerk, relationeel, tijdreeksen, berichtenwachtrij en KV in één. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | MySql-stuurprogramma en hulplaag bovenop de NewLife-gegevensstack. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Volledig beheerd TDengine ADO.NET-stuurprogramma met REST-, WebSocket- en native RPC-transport, zonder native afhankelijkheden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Zuiver C# ADO.NET-stuurprogramma voor Presto/Trino zonder afhankelijkheden van derden, met XCode-ORM-integratie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web en gedistribueerd** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Snel framework voor beheerplatforms: machtigingen, SSO, OAuth-server en CRUD-scaffolding. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Ontkoppeld front-endvoorbeeld voor Cube: WebAPI-backend met Swagger plus React-, Vue- en Blazor-clients. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Gedistribueerd serviceplatform: knooppuntbeheer, APM, configuratiecentrum, registry en releasecentrum. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform voor gedistribueerde taken en realtime gegevensplanning met sharding, herhalingen en backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI en vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Uniforme client voor 46 LLM-aanbieders plus ChatAI, een direct bruikbare webchattoepassing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Volledig beheerde imaging-basis: pixelmodel, codec-contracten, tekenen en metadata zonder native afhankelijkheden. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Vision-algoritmen: OCR, barcodes, objectdetectie en gezichtsherkenning bovenop NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Tabelgebaseerd machine learning voor .NET: zet databasetabellen en Excel-bladen om in inzetbare voorspellings- en classificatiemodellen. | — |
| **Industrie en IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-standaardbibliotheek met protocolcontracten en apparaatabstracties. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Modbus TCP/RTU/ASCII-implementatie bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Communicatiestuurprogramma voor Schneider-PLC's, gebouwd op Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC-client voor industriële gegevenstoegang. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet-protocolstack voor gebouwautomatisering. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN-protocol met laag energieverbruik voor IoT-verbindingen over lange afstand. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lichtgewicht open-source-IoT-platform met gateway- en apparaatbeheer. | — |
| **Voertuigtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808-protocol voor voertuigpositionering: meer dan 70 berichtlichamen, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809-platform-naar-platformprotocol voor vervoersautoriteiten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078-voertuigvideo: RTP-parsing, FLV/fMP4-remuxing en live streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domeincomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Eén pakket voor Excel, Word, PPT, PDF en meer dan 15 documentindelingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformonafhankelijke audio: codecs, apparaat-I/O, DSP, containers en streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Videocodecs, containerindelingen, frameverwerking en streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Uniforme interface voor Baidu, AMap, Tencent en Tianditu met geocodering en coördinatenconversie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-geolocatie met een offline memory-mapped database en een online-API als terugvaloptie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Bibliotheek voor het herkennen van Chinese feestdagen en compensatiewerkdagen, met ingebouwde jaarlijkse gegevens en ondersteuning voor maanfeesten, volledig offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Hulpmiddelen en producten** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Ontwikkelaarstoolbox: netwerk, seriële poort, crypto, regex, Modbus en MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Uitbreidingen voor unit-tests: testbasisklassen, datagestuurde tests en hulpmiddelen voor dependency injection. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Zelf gehost Git-systeem voor broncodebeheer. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installeert automatisch de juiste .NET-runtime wanneer het vanuit een oudere host wordt gestart. | — |

> Badges tonen het primaire pakket van elk project; thema-, extensie- en satellietpakketten staan op de bijbehorende NuGet-pagina's. De meer dan 30 pakketten die hier niet zijn vermeld (FTP, Office-extensies, protocolstuurprogramma's en meer) zijn beschikbaar binnen de [NewLifeX-organisatie](https://github.com/NewLifeX) en op [newlifex.com](https://newlifex.com).

## Documentatie

| Document | Beschrijving |
| --- | --- |
| [Vereisten](Doc/需求文档.md) | Visie, kerndoelen, functionele vereisten van de 7 hoofdmodules en de lijst met uitgestelde onderwerpen |
| [Functielijst](Doc/功能清单.md) | Driedimensionale statusregistratie (implementatie/test/commentaar) van 85 functies (inclusief de verplichte splitsingscontrole) |
| [Architectuur](Doc/架构设计.md) | Gelaagde architectuur, verantwoordelijkheden van kerncomponenten, sequentiediagrammen van kernprocessen en ontwerpbeslissingen |
| [HTTP- en WebSocket-implementatie](Doc/HTTP与WebSocket部署.md) | Gatewayconfiguratie, Redis-broadcast, migratiestappen en checklist voor probleemoplossing |
| [Benchmarks van kerncomponenten](Doc/Benchmark/核心组件性能测试.md) | Benchmarkgegevens en tuningadvies voor tijdexpressies, sjabloonvervanging en SQL-fragmentparsing |

- Handleiding: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Live demo: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Regels voor meertalige README's: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Bijdragen

### Bouwen en testen

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` bouwt, voert tests uit en controleert lokalisatie plus de README-taalwisselaar
- README-controles: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` en `pwsh -File check-readme-structure.ps1`
- Benchmarks: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Repository-indeling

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

### Release

Push een tag met het voorvoegsel `v` (bijvoorbeeld `v5.0.2026.1024`) om `.github/workflows/publish.yml` te starten. De workflow verpakt `AntJob`, `AntJob.Extensions` en `AntJob.Web`, publiceert ze naar NuGet.org en GitHub Packages en maakt een GitHub Release waarvan de notities uit het bijbehorende gedeelte van `ChangeLog.md` komen (de assets omvatten nupkg en snupkg). Een handmatige run publiceert alleen pakketten en maakt geen Release. Commits op master die `AntJob/` of `AntJob.Extensions/` raken, leveren via `publish-beta.yml` ook bètapakketten op.

### Feedback

- Controleer vóór het indienen dat `dotnet build` en de relevante tests slagen; volg de codestijl van de repository.
- Meld bugs en suggesties via [Issue](https://github.com/NewLifeX/AntJob/issues); stars en PR's zijn welkom.

## Team

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Het NewLife-team is opgericht in 2002 en werkt al meer dan twee decennia aan het .NET- en IoT-ecosysteem. Het onderhoudt bijna 100 open-sourceprojecten (waarvan 44 kernprojecten in deze kaart) en levert geïntegreerde software- en hardwareoplossingen voor de energie-, logistiek-, gezondheidszorg-, industriële automatiserings- en internetsector. Ons motto is “leren kent geen anciënniteit — beheersing verdient respect”.

De open-sourcecomponenten zijn <!--nuget-total:start-->6.48M<!--nuget-total:end--> keer gedownload van NuGet (ecosysteembreed, stand 2026-10).

Website: https://newlifex.com · Open-sourceorganisatie: https://github.com/NewLifeX

<details>
<summary>WeChat-officieel account: 智能大石头 (scan om te volgen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licentie

Dit project valt onder de [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE)-licentie © 2002-2026 NewLife Team. Je mag het vrij gebruiken, wijzigen en herdistribueren.

> Als dit project nuttig voor je is, geef het dan een ster, deel het met je team of dien verbeteringen in via Issue/PR.
