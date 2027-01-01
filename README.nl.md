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

## Ecosysteemkaart

Het NewLife-ecosysteem is opgebouwd uit afhankelijkheidslagen; projecten hebben elk hun eigen versie en releasecyclus. De onderstaande kaart is in alle NewLife-repositories woord voor woord gelijk; elk project linkt naar de broncode-repository en het bijbehorende NuGet-pakket.

| Project | Wat het doet | Downloads |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | De kernbibliotheek waarop het NewLife-ecosysteem voortbouwt: één pakket voor logboekregistratie, configuratie, caching, netwerken, serialisatie, planning en APM-tracing, met hoge prestaties en beperkte geheugentoewijzingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Hoogperformante .NET-data-middleware die met meerlaagse caching, automatische sharding over tabellen en databases en sterk getypeerde query's tabellen met tientallen miljarden rijen aankan en met tientallen databases werkt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hoogperformante .NET-netwerkbibliotheek met ondersteuning voor TCP/UDP en SRMP; op één machine gemeten: 1,77 miljoen pps en 4 miljoen langdurige verbindingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Uniform .NET-framework voor communicatie op afstand dat RPC, streaming-pushes, apparaatopdrachten en automatische updates over SRMP, HTTP en WebSocket uitvoert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Platformonafhankelijk serviceframework voor langdurig draaiende .NET-toepassingen: installeert een programma als systeemservice en voorziet in uniform starten en stoppen, monitoring, herstarten en zelfherstel. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Verzameling `dotnet new`-projectsjablonen voor NewLife: voor onder meer beheeromgevingen, WebApi, datalagen, achtergrondtaken, systeemdaemons en netwerkservices. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Opslag en messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Hoogperformante Redis-client voor .NET: latentie in microseconden, een ingebouwde verbindingspool en berichtenwachtrij, en ondersteuning voor Alibaba Cloud, Tencent Cloud en Huawei Cloud Redis. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Volledig beheerde .NET-client voor RocketMQ: ondersteunt zowel Remoting als gRPC, heeft geen afhankelijkheden van derden en werkt met Apache RocketMQ en meerdere cloud-berichtenwachtrijen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-implementatie zonder afhankelijkheden van derden: één pakket levert zowel client als broker, dekt versies 3.1 tot en met 5.0 en bevat clustering, bridging en een regelengine. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Pure C#-hybride database: draait zowel ingebed als via het netwerk; één engine combineert relationele opslag, tijdreeksen, een berichtenwachtrij en sleutel-waardopslag, en voor back-up en migratie volstaat het kopiëren van een map. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pure C#-ADO.NET-stuurprogramma voor MySQL zonder afhankelijkheden van derden: verhoogt de doorvoer via pipelining van batchschrijfacties en end-to-end asynchrone verwerking; ondersteunt XCode en EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pure C#-ADO.NET-stuurprogramma voor TDengine: kiest op basis van het adres automatisch REST, WebSocket of native RPC; de eerste twee vragen geen lokale dynamische bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pure C#-ADO.NET-stuurprogramma zonder afhankelijkheden van derden: één pakket werkt met PrestoDB en Trino, is primair afgestemd op XCode en ondersteunt alleen-lezen-gebruik met EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web en gedistribueerd** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Snelle ontwikkelingsbasis voor .NET-beheeromgevingen: definieer een entiteit en krijg direct een beheeromgeving met gebruikersmachtigingen en standaard-API's; SSO, een OAuth-server en multitenancy zijn ingebouwd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Frontend voor NewLife.Cube op basis van Vue 3 en Element Plus: zodra de backend controllers en veldmetadata definieert, zijn werkende CRUD-pagina's beschikbaar; ondersteunt gedeeltelijke overschrijving en opbouw als microfrontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Frontend voor NewLife.Cube op basis van React 19 en Ant Design 6: genereert lijsten en formulieren uit de veldmetadata van de backend; met NewLife.Cube en één pakketverwijzing krijg je een complete beheeromgeving. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Brengt serviceregistratie en -detectie, configuratie, monitoring, releases en gateways voor gedistribueerde toepassingen samen in één platform; aansluiten kost twee regels code in de toepassing en één agent per knooppunt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Gedistribueerd .NET-platform voor taakplanning en realtime gegevensverwerking: splitst grote taken in parallelle shards en probeert mislukte uitvoeringen automatisch opnieuw; de zakelijke logica bestaat uit één Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, gebruikersinterface en vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Open-source AI-basisbibliotheek voor .NET: ontsluit 47 modelaanbieders via één uniforme IChatClient-interface en biedt functieaanroepen, MCP, multimodale verwerking en multi-agentmogelijkheden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Open-source standaard-webchatsysteem en AI-gateway op basis van NewLife.AI: biedt gesprekken met meerdere modellen en beheer van skills en verbruik, en kan zelfstandig worden uitgerold of in ASP.NET Core worden ingebed. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Volledig beheerde beeldbibliotheek voor .NET: codeert en decodeert meerdere formaten, verwerkt pixels en rendert 2D zonder systeemgrafische componenten, en ondersteunt NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Platformonafhankelijk UI-framework voor industriële HMI, monitoringspanelen en kantoortoepassingen op een onafhankelijke Chinese IT-stack: volledig beheerd, met een UI-boom, lay-out, stijlen en invoerrouting; native bridges krijgen voorrang en eigen rendering dient als terugval. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliotheek voor visuele analyse op .NET: zet pixels om in doorzoekbare resultaten voor tekst, barcodes, objecten en gezichten waarop beslissingen kunnen worden gebaseerd; de herkenningsengine is verwisselbaar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine-learning-bibliotheek voor .NET met tabelgegevens en datastromen: maakt in vier stappen—gegevens ophalen, trainen, opslaan en voorspellen—van bedrijfstabellen inzetbare modellen en hergebruikt externe trainingsresultaten via ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie en IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-standaardbibliotheek: definieert uniforme stuurprogramma-interfaces, een apparaatmodel en transportcontracten, scheidt IoT-platforms van hardwaredrivers en levert algemene drivers voor onder meer seriële poorten, TCP en HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Industriële Modbus-protocolbibliotheek met zowel master als slave, 19 functiecodes en TCP/UDP/RTU/ASCII-transport; ondersteunt het samenvoegen van aaneengesloten adressen voor batchgewijze uitlezing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens S7-protocolbibliotheek: biedt volledig beheerde toegang tot onder meer de series S7-200 tot en met S7-1500, ondersteunt het lezen en schrijven van DB's en I/O-gebieden, bevat een PLC-simulator en kan als IoT-standaarddriver dienen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-PLC-protocolbibliotheek: dekt netwerk- en seriële modellen via FINS/TCP, FINS/UDP en HostLink en biedt lezen en schrijven van geheugengebieden en apparaatbewaking zonder afhankelijkheden van derden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec-PLC-communicatiebibliotheek: dekt onder meer de FX-, Q- en iQ-R-series via seriële FxLinks en MC- en SLMP-ethernetframes; volledig beheerd en zonder afhankelijkheid van commercieel gelicentieerde bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Communicatiestuurprogramma voor Schneider-PLC's: interpreteert native adressen zoals %MW, %M, %I en %QW via Modbus TCP en verbergt protocoldetails achter taggebaseerd lezen en schrijven met automatische typeconversie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Protocolstuurprogramma's voor OPC UA en OPC DA: verenigen beide soorten OPC-servers achter één IoT-interface voor puntuitlezing en -schrijving en retourneren resultaten met kwaliteitscode en tijdstempel; bedoeld voor procesbesturing en gegevensverzameling in de productie. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Volledig beheerde BACnet/IP-protocolstack voor gebouwautomatisering: apparaatdetectie, lezen en schrijven van eigenschappen, COV-abonnementen op wijzigingen en alarmafhandeling; zowel client als server, inzetbaar als IoT-platformdriver. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Volledige LoRaWAN-stack voor netwerk- en applicatieservers in pure C#: koppelt Semtech-gateways en verzorgt OTAA/ABP-toetreding, Class A/C-downlinkplanning en gegevensopslag. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lichtgewicht IoT-platform en edge-gateway: verzamelt zuidwaarts apparaatgegevens met NewLife.IoT-drivers en rapporteert en stuurt besturingen noordwaarts via HTTP/MQTT; bruikbaar als vertrekpunt voor een eigen platform. | — |
| **Voertuigtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | End-to-end keten voor voertuigpositionering en -monitoring met JT/T 808: dekt de edities 2011, 2013 en 2019 en meer dan 70 berichtlichamen, plus TCP-gateway, webbeheer en services die de gegevens verwerken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809-protocol voor de koppeling van platforms: biedt client en server voor transporttoezichthoudende platforms op hoger en lager niveau, ondersteunt versleutelde verbindingen en dekt zakelijke berichten uit 2011, 2013 en 2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078-protocol voor voertuigvideo: parseert RTP en remuxt naar FLV/fMP4; biedt TCP/UDP-toegang, livestreaming via HTTP/WebSocket en weergave van opnamen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domeincomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Open-source bibliotheek voor kantoordocumenten op .NET: leest en schrijft Excel, Word, PPT, PDF en andere formaten via één interface zonder externe afhankelijkheden, en biedt voor AI-bewerking structuursnapshots en ankerpatches. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformonafhankelijke audiobibliotheek voor .NET: primair volledig beheerd, met codecs, DSP, spraakvoorbewerking en het lezen en schrijven van containers; signaalketens zijn vrij samen te stellen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Videobibliotheek voor .NET voor IoT-bewaking en realtime streaming: organiseert codecs, containers en het pushen van streams via een framegebaseerde API en dekt videoscenario's zoals ONVIF en GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Verenigt Baidu, AMap, Tencent, Tianditu en andere geoservices achter één IMap-interface, met ingebouwde coördinatenconversie en circuitbreakers voor meerdere sleutels; het wisselen van provider vereist geen codewijziging. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-geolocatiebibliotheek voor servers: zoekt offline via een memory-mapped binaire zoekopdracht zonder de volledige tabel te laden, biedt optioneel online opzoeking met cache en werkt gegevensbestanden automatisch bij. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Offline bibliotheek met Chinese feestdagen voor aanwezigheidsregistratie, roostering en facturatie: bevat de feestdagen en compensatiewerkdagen van eerdere jaren, kan toekomstige jaren berekenen en omvat ook de maankalender en de 24 zonneperioden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Hulpmiddelen en producten** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Platformonafhankelijke offline gereedschapskist voor ontwikkelaars en beheerders: bundelt dagelijkse functies zoals codegeneratie, foutopsporing van netwerken en industriële apparaten, versleuteling en ontsleuteling, reguliere expressies en tekstverwerking. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliotheek voor het bepalen van de uitvoeringsvolgorde van xUnit-tests: voert tests uit in broncodevolgorde of gebruikt het `TestOrder`-attribuut voor prioriteit, zodat tests met onderlinge afhankelijkheden in de verwachte volgorde draaien. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host voor proxyservers: één proces beheert tegelijk NAT-portforwarding en HTTP-forward- en reverseproxy's, kan als systeemservice worden geïnstalleerd en ondersteunt hot reload van configuratie en NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Direct inzetbaar Git-platform voor zelfhosting: ondersteunt openbare en privé-repositories en rechten op team- en persoonlijk niveau, met ingebouwde codebrowser, Blame-beoordeling en audittrail. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installatieprogramma voor de .NET-runtime dat vanuit een oudere host kan starten: kiest automatisch de juiste LTS- of STS-versie voor het systeem en installeert deze stil, ook op oudere Windows- en Linux-systemen. | — |

> De badges tonen het primaire NuGet-pakket van elk project; bij OPC worden de UA- en DA-pakketten naast elkaar weergegeven. Andere thema-, extensie- en satellietpakketten staan op de betreffende NuGet-pagina's. Overige componenten die niet in de tabel staan (Office-extensies, protocolstuurprogramma's, skins enzovoort) vind je bij de [NewLifeX-organisatie](https://github.com/NewLifeX) en op [newlifex.com](https://newlifex.com).

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Het NewLife-team werd in 2002 opgericht en werkt al meer dan twintig jaar aan het .NET-, IoT- en AI-ecosysteem. Het leidt bijna honderd open-sourceprojecten (waarvan 48 kernprojecten in de ecosysteemkaart staan) en heeft als motto: “leren kent geen anciënniteit — beheersing verdient respect”.

De open-sourceprojecten bestrijken onder meer energie, logistiek en pakketbezorging, gezondheidszorg, voertuigelektronica, industriële besturing, onderwijs, grensoverschrijdende e-commerce, bedrijfsbeheer, internet, big data en Chinese IT-innovatie, en bieden deze sectoren geïntegreerde software- en hardwareoplossingen.

De open-sourcecomponenten zijn <!--nuget-total:start-->6.97M<!--nuget-total:end--> keer gedownload van NuGet (ecosysteembreed, stand 2026-12).

Website: https://newlifex.com · Open-sourceorganisatie: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat-officieel account: 智能大石头 (scan om te volgen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licentie

Dit project valt onder de [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE)-licentie © 2002-2026 NewLife Team. Je mag het vrij gebruiken, wijzigen en herdistribueren.

> Als dit project nuttig voor je is, geef het dan een ster, deel het met je team of dien verbeteringen in via Issue/PR.
