# NewLife.AntJob - Ameisen-Scheduling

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->


**AntJob** ist eine rein in .NET umgesetzte Plattform für verteiltes Aufgaben- und Echtzeit-Datenscheduling: Jede große Aufgabe wird in parallele Zeit-/Datenscheiben (Slices) zerlegt, auf elastische Worker-Knoten verteilt, bei Fehlern erneut versucht und für Backfills erneut abgespielt – mit einer Web-Konsole zur Live-Überwachung.

Open Source: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Live-Demo (gehostete Umgebung): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**Inhalt**: [Schnellstart](#schnellstart) · [Hauptfunktionen](#hauptfunktionen) · [Ökosystem-Karte](#ökosystem-karte) · [Dokumentation](#dokumentation) · [Mitwirken](#mitwirken) · [Team](#team) · [Lizenz](#lizenz)

## Schnellstart

### Installation

```bash
dotnet add package NewLife.AntJob
```

### Vorlage (empfohlen)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Minimales Beispiel

Der folgende Quellcode liegt in [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Erstellen Sie ein .NET-Core-3.1+-Projekt und referenzieren Sie AntJob aus NuGet. Instanziieren Sie einen Scheduler und konfigurieren Sie einen Netzwerk-Provider.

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

Fügen Sie den ersten Handler für einen geplanten Job hinzu:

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

Job-Handler müssen von `Handler` erben und `Execute` überschreiben, um die Geschäftslogik umzusetzen. Die im Konstruktor gesetzten Werte für Time und Step gelten nur für die Erstregistrierung; spätere Änderungen erfolgen in der Konsole.

Oder verwenden Sie einen asynchronen Handler für einen geplanten Job:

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

### Ausführen

Beim ersten Start versucht der Client automatisch, sich mit `tcp://127.0.0.1:9999` und `tcp://ant.newlifex.com:9999` (aktiv/Standby) zu verbinden; gesteuert wird dies über die Konfiguration `AntSetting`. Ist `Server` mit einer `http(s)://`-Adresse konfiguriert, wechselt er automatisch auf den HTTP-Kanal und empfängt Downstream-Benachrichtigungen über WebSocket.

Log-Beispiel:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Web-Konsole und Zurücksetzen

Stellen Sie AntJob.Web bereit (IIS / Kestrel / Docker) und ändern Sie anschließend die Einstellung `Server` des Clients auf die Dienstadresse. Ein separater AntServer ist nicht erforderlich:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Nach der Anmeldung des Clients baut dieser per HTTP-Heartbeat eine langlebige WebSocket-Verbindung zu `/AntJob/Notify` auf, um Benachrichtigungen über Job-Änderungen und eintreffende Nachrichten zu erhalten; ist WebSocket nicht verfügbar, arbeitet er weiter im Polling-Intervall. Sobald ein Job in der Konsole aktiviert ist, zerlegt das Scheduling-Zentrum die Aufgaben nach Zeitpunkten und verteilt sie: Sie können Aufgabendetails einsehen, Fehler erneut ausführen und Aufgaben gesammelt zurücksetzen, um den Verlauf neu zu berechnen. Betreiben Sie mehrere Agents, um horizontal zu skalieren – jede Aufgabe wird von genau einem Knoten ausgeführt, und Fehler werden gemäß Richtlinie erneut versucht.

### Nur lokale Dateiplanung

Ist kein `NetworkJobProvider` konfiguriert, wird der standardmäßige lokale Provider verwendet; er eignet sich für Offline-Debugging auf einem einzelnen Rechner.

### Docker (beispielhaft)

> Ein offizielles Image gibt es noch nicht; Sie können eines innerhalb Ihrer Organisation paketieren:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Bereitstellungstopologien

| Topologie | Beschreibung |
| --- | --- |
| Einzelinstanz | Web + Server + JobApp auf derselben Maschine für Entwicklung und Tests |
| Hochverfügbarkeit mit zwei Zentren | Zwei durch Kommas getrennte Adressen des Scheduling-Zentrums (aktiv/Standby) mit automatischem Client-Failover |
| Multi-Ausführungs-Cluster | Mehrere Ausführungsknoten, gruppiert nach Geschäftsbereich oder Last, angebunden an ein einheitliches Scheduling-Zentrum |
| Hybrid | Zwei Zentren + mehrere Ausführungsknoten in der Produktion; getrennte Cluster für Test/Staging |

## Hauptfunktionen

AntJob nutzt die Idee der „Ameisen, die ein Haus tragen“, um jede große Aufgabe in kleine, parallel ausführbare Teile zu zerlegen. Die Idee entstand 2008 in Lujiazui, Shanghai, während der Finanzkrise – als Antwort auf den dringenden Bedarf von Finanzinstituten an kostengünstiger, hocheffizienter Datenanalyse. Vergleichbare Systeme sind XxlJob, Quartz, Hangfire, Airflow (in bestimmten Szenarien) sowie selbstgebaute Cluster aus geplanten Skripten; AntJob betont „Daten-/Zeitscheiben + Wiederholung + einheitliche vielfältige Modi“ und die nicht-invasive Integration in das bestehende .NET-Ökosystem eines Unternehmens, belegt durch Scheduling im Billionen-Maßstab und Datenbereinigungsprotokolle im Umfang von zig Milliarden.

<details>
<summary><b>Typische Anwendungsfälle</b> (4)</summary>

| Szenario | Warum AntJob passt |
| --- | --- |
| Massenhafte Logs / Bestellungen / Transaktionen / Gerätedaten | Kontinuierliche Extraktion und Echtzeitberechnung über ständig wachsende Datenmengen |
| Rollierende Aggregation nach Zeitfenster | Sekunden- / Minuten- / Stunden- / Tages- / benutzerdefinierte Cron-Fenster werden Scheibe für Scheibe berechnet |
| Daten-Backfill und Neuberechnung | Historische Bereiche lassen sich zurücksetzen und erneut abspielen, ohne laufende Fenster zu beeinflussen |
| Hochparallele Stapelverarbeitung | Verteilung über Rechenzentren mit elastischer Knotenanzahl |

</details>

<details>
<summary><b>Kernfunktionen</b> (11)</summary>

| Fähigkeit | Was sie liefert |
| --- | --- |
| Mehrere Planungsmodi | Zeit, Datenfenster, Nachricht, Cron, SQL-Anweisungen und dynamische C#-Skripte |
| Zeit-/Datenscheiben für Jobs | Bis zur Sekundengranularität, mit Aufholen, Backfill und Stapel-Zurücksetzen |
| Zuverlässige Aufgabenauslieferung | Automatische verzögerte Wiederholung bei Fehlern, tolerant gegenüber temporären Abhängigkeitsausfällen |
| Elastischer Cluster | Von Natur aus zustandslose Ausführungsknoten, die jederzeit skaliert werden können |
| Kommunikationsprotokolle | HTTP REST + WebSocket-Downstream-Benachrichtigungen (empfohlener Standard), kompatibel mit NewLife.Remoting TCP RPC |
| Visuelle Überwachung | Web-Konsole für Echtzeit-Job-Kurven, Aufgabenstatus und Online-Knoten |
| Job-Panel | Dynamische Parameteranpassung plus Laufzeitstatistiken aus der Konsole |
| Austauschbare Provider | `IJobProvider`-Implementierungen für Netzwerk-, Datei- und lokale benutzerdefinierte Quellen |
| Leichte Abhängigkeiten | Der Kern stützt sich auf das eigene NewLife-Ökosystem (Logging, Konfiguration, Tracing) und senkt so die externe Komplexität |
| Plattformübergreifend und Multi-TFM | Von .NET Framework 4.5 bis .NET 8/9 |
| Starke Namen und langfristige Kompatibilität | Praktisch für private Unternehmensbereitstellung und Sekundärverpackung |

</details>

<details>
<summary><b>Planungsmodi</b> (5)</summary>

| Modus | Anwendungsfall, Granularität und Schlüsselfelder |
| --- | --- |
| Zeit / Cron | Allgemeine periodische Aufgaben mit Granularität von Sekunden bis Cron, gesteuert über `Job.Time` / `Cron`; Cron-Ausdrücke ersetzen feste Start+Step-Intervalle |
| Daten (Zeitfenster) | Verarbeitet neu hinzugekommene Daten zeitscheibenweise (Sekunde bis beliebiges Fenster), gesteuert über Start / End; fehlende Fenster werden automatisch nachgefüllt, ideal für rollierende Berechnungen über Journal- und Logtabellen |
| Nachricht | Passiver, echtzeitgetriebener Nachrichtenmodus: Der `Body` einer von außen eingeschleusten Nachricht bzw. Queue-Nachricht wird zur Aufgabe |
| SQL / datengetrieben | Durchsucht eine Datentabelle und schneidet sie nach Primärschlüssel/Zeit (Batch); eine Erweiterungskomponente, die häufig für historisches Backfill oder Massenmigration genutzt wird |
| Dynamisches C#-Skript | Schnelle Experimente und Hot Updates für kleine Logik; das Skript wird zur Laufzeit kompiliert und ausgeführt, vorbehaltlich Berechtigungs- und Sandbox-Grenzen |

</details>

<details>
<summary><b>Architektur und Kernmodule</b> (9)</summary>

| Komponente | Verantwortung |
| --- | --- |
| AntJob.Server | Serverlogik des Scheduling-Zentrums: Job- und Task-Metadaten, Slicing, Zuweisung und Wiederholungsrichtlinie |
| AntJob.Web | Visuelle Verwaltungsplattform auf Basis von NewLife.Cube: Mandanten-App-Isolation, Berechtigungen, Überwachung |
| AntJob (Bibliothek) | Client-SDK: Scheduler- und Handler-Abstraktionen, Netzwerkkommunikation, Kontext-Wrapper |
| AntJob.Extensions | Erweiterte Planungstypen: SqlMessage, DataHandler, MessageHandler, CSharpHandler usw. |
| Samples | Beispielprojekte (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Kern-Scheduling-Engine, die Handler-Lebenszyklen und Aufgabenverteilung verwaltet |
| Handler | Basisklasse für Geschäftsmodule; jedes Modul implementiert `Execute` / `ExecuteAsync` |
| IJobProvider | Provider für Aufgabenquellen mit Unterstützung für Netzwerk-, lokale und benutzerdefinierte Quellen |
| JobContext | Ausführungsumgebung und -zustand einer Aufgabe, einschließlich Statistiken und Logging-Hilfen |

</details>

<details>
<summary><b>Zuverlässigkeit und Konsistenz</b> (6)</summary>

| Garantie | Funktionsweise |
| --- | --- |
| Atomare Aufgabenzuweisung | Eine bestimmte Aufgaben-ID wird von genau einem Knoten übernommen |
| Zustandsmaschine | Ready -> Processing -> Completed / Error / Cancelled |
| Automatische Wiederholung | Fehlgeschlagene Aufgaben werden nach einer Verzögerung (standardmäßig 1 Minute) erneut versucht, bis zu N-mal (konfigurierbar) |
| Zurücksetzen | Ein historischer Bereich wird gesammelt zurückgesetzt und neu berechnet (Backfill / Korrektur) |
| Idempotenz | Die Geschäftslogik sollte idempotente Schreibvorgänge auf Basis von Primärschlüsseln/Zeitfenstern implementieren |
| Heartbeat und Online-Tabelle | Echtzeiterkennung von Online-/Offline-Knoten, unterstützt elastische Skalierung |

</details>

<details>
<summary><b>Konfiguration</b> (7)</summary>

| Einstellung | Bedeutung |
| --- | --- |
| `Server` | Adresse(n) des Scheduling-Zentrums. `http(s)://` nutzt den HTTP- + WebSocket-Kanal, `tcp://` den RPC-kompatiblen Kanal, z. B. `https://a.example.com,https://b.example.com` oder `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Zugangsdaten zur Anwendungsisolation, automatisch registriert oder manuell verteilt |
| `Debug` | Debug-Schalter, der ausführlichere Protokolle ausgibt |
| `UseRegistry` | Ob Dienstadressen über die Stardust-Registry aufgelöst werden (Standard true); auf false setzen, wenn die Verbindung direkt über ein Gateway erfolgt |
| `MessageIdlePeriod` | Leerlauf-Anfrageintervall für nachrichtentypisierte Jobs in Sekunden (Standard 15); eine Nachrichtenbenachrichtigung über den HTTP-Kanal weckt ihn sofort auf |
| Datenbank | Verbindungen auf Web-/Server-Seite erstellen Tabellen automatisch über XCode-Reverse-Engineering |
| Stardust-Integration | Optionale Registry-, APM- und Konfigurationszentrum-Fähigkeiten für die Web-/Server-Seite |

</details>

<details>
<summary><b>Erweiterungsmechanismen</b> (6)</summary>

| Mechanismus | Verwendung |
| --- | --- |
| Benutzerdefinierter Handler | Von `Handler` erben, `Execute(JobContext ctx)` überschreiben und die Anzahl erfolgreich verarbeiteter Elemente zurückgeben |
| Benutzerdefinierter Datenquellen-Provider | `IJobProvider` implementieren (zum Beispiel Kafka / Redis Stream / REST) |
| Nachrichtenplanung | `MessageHandler` macht aus einem beliebigen Nachrichtenrumpf Aufgaben |
| SQL / datengetrieben | `SqlMessage` + `DataHandler` durchsuchen und schneiden Daten |
| Dynamische Skripte | `CSharpHandler` ermöglicht schnelles Ausprobieren über Skripte (Berechtigungen in der Produktion einschränken) |
| Plugin-basierte Paketierung | Starke Namen und Multi-TFM-Unterstützung erlauben Handler in separaten Assemblys und Hot-Plugging |

</details>

<details>
<summary><b>Leistung und Kapazitätsplanung</b> (7)</summary>

| Punkt | Empfehlung |
| --- | --- |
| Slice-Volumen pro Job | Bis zu zig Milliarden Aufgabenverlaufsdatensätze, abhängig von der Datenbankkapazität |
| Durchsatz pro Knoten | Hängt von der Geschäftslogik des Handlers ab; der Planungs-Overhead des Frameworks ist minimal (In-Memory-Scheduling-Steuerung) |
| GC-Druck | Intern kommen Objektpools und Caches zum Einsatz, wodurch die Optimierungen von NewLife.Core greifen |
| Slice-Granularität | Moderater Wert; zu feine Slices erhöhen den Metadaten-Overhead der Planung |
| Datenbankdruck | Batch-I/O oder Caching verwenden, um die Datenbanklast zu senken |
| Große Berechnungsfenster | Data-Modus mit Unterfenster-Schleife bevorzugen |
| Erprobter Maßstab | Massenversand von Fonds-SMS, 6 Milliarden Zeilen aus einer einzelnen Tabelle geschnitten, 12 Millionen Expressbestellungen pro Tag, zig Milliarden Datenbereinigungsdatensätze und jährliches Scheduling im Billionen-Maßstab |

</details>

<details>
<summary><b>Kernkonzepte</b> (5)</summary>

| Konzept | Bedeutung |
| --- | --- |
| Job | Job-Konfiguration: Zeit/Step/Cron/Modus/Nebenläufigkeitslimit usw. |
| Task | Kleinste Ausführungseinheit, nachdem ein Job instanziiert wurde, mit Zeitpunkt oder Intervall und Nachrichtenrumpf |
| Handler | Träger der Geschäftslogik, dessen Lebenszyklus vom Scheduler verwaltet wird |
| JobContext | Ausführungskontext einer Aufgabe, einschließlich Task, Statistiken und Logging-Hilfen |
| IJobProvider | Provider für Aufgabenquellen (Netzwerk/lokal/benutzerdefiniert) |

</details>

<details>
<summary><b>Vergleich mit anderen Schedulern</b> (4)</summary>

| System | Unterschied zu AntJob |
| --- | --- |
| Quartz.NET | Eine reine Scheduling-/Cron-Bibliothek; AntJob ergänzt Daten-/Nachrichten-Slicing, Neuberechnung und einfaches Cluster-Sharding |
| Hangfire | Persistente Hintergrundjobs; AntJob konzentriert sich auf kontinuierliches Zeit-/Daten-Slicing statt auf eine einmalige Aufgabenwarteschlange |
| XXL-JOB | Java-Ökosystem; AntJob ist .NET-nativ mit einheitlichen vielfältigen Modi und dynamischer Skripterstellung |
| Airflow | DAG-Orchestrierung; AntJob ist leichter, fokussiert auf hochfrequente Fensterverarbeitung und kann Airflow ergänzen |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Frage | Antwort |
| --- | --- |
| Warum sind Jobs nach der Registrierung standardmäßig gestoppt? | Um eine Vielzahl von Starts vor der Parameterkonfiguration zu verhindern; aktivieren Sie sie manuell in der Web-Konsole |
| Wie berechne ich einen Monat an Daten neu? | Ändern Sie die Startzeit im Job-Panel, setzen Sie den angegebenen Zeitraum zurück oder wählen Sie Aufgaben gesammelt aus und setzen Sie sie zurück |
| Blockieren fehlgeschlagene Aufgaben die nachfolgenden? | Nein; fehlgeschlagene Aufgaben werden mit Verzögerung wiederholt, während andere Fenster weiter geplant werden |
| Kann ich ausschließlich HTTP/WebSocket verwenden? | Ja. Setzen Sie `Server` auf eine `http://`- oder `https://`-Adresse, und der Client nutzt automatisch HTTP REST + WebSocket-Benachrichtigungen ohne separaten AntServer; `tcp://`-Adressen behalten den RPC-kompatiblen Kanal |
| Wie begrenze ich das Skriptrisiko? | Nicht genutzte CSharpHandler deaktivieren oder in einem separaten Prozess mit minimalen Berechtigungen isolieren |

</details>

<details>
<summary><b>Fortschritt beim v4-Upgrade</b> (5)</summary>

| Punkt | Status |
| --- | --- |
| HTTP-Zugang | Erledigt: AntWeb bietet die Planungsdienste, kein AntServer erforderlich; WebSocket-Downstream-Benachrichtigungen sind im HTTP-Kanal enthalten |
| Verbessertes geplantes Scheduling | Erledigt: Cron-Ausdrücke werden unterstützt und ersetzen schrittweise das feste Start+Step-Stepping |
| Vorab generierte Aufgaben | Geplant: exakt zur geplanten Zeit ausführen (Genauigkeitsverbesserung, noch zu bewerten) |
| Aktive Aufgabenverzögerung | Erledigt: während der Ausführung eine Verzögerung anfordern, ohne sie als Fehler zu zählen |
| Weitere Planungsmodi | Geplant: regulärer AntAgent inklusive SQL- und C#-Scheduling, später folgen Extraktions- und Push-Modus |

</details>

<details>
<summary><b>Roadmap nach v4</b> (4)</summary>

| Punkt | Beschreibung |
| --- | --- |
| API für aktive Aufgabenverzögerung | Verzögerung während der Ausführung bewerten und später ausführen, ohne sie als Fehler zu zählen |
| Austauschbare Alarmkanäle | E-Mail / Webhook / WeCom und weitere Kanäle |
| Export von Überwachungsmetriken | Mehrdimensionaler Export für Prometheus / OpenTelemetry |
| Optionale DAG-Ebene | DAG-/Abhängigkeitsorchestrierung nach Stabilisierung des Kerns |

</details>

### Architekturdiagramme

Komponententopologie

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

Job-Anwendung (implementiert IJob)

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

Master/Slave-Architektur des Scheduling-Zentrums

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

## Dokumentation

| Dokument | Beschreibung |
| --- | --- |
| [Anforderungen](Doc/需求文档.md) | Vision, Kernziele, funktionale Anforderungen der 7 Hauptmodule und die Zurückstellungsliste |
| [Funktionsliste](Doc/功能清单.md) | Dreidimensionale Statusverfolgung (Implementierung/Test/Kommentar) von 85 Funktionen (inklusive verpflichtender Split-Prüfung) |
| [Architektur](Doc/架构设计.md) | Geschichtete Architektur, Verantwortlichkeiten der Kernkomponenten, Sequenzdiagramme der Kernabläufe, Designentscheidungen |
| [HTTP- und WebSocket-Bereitstellung](Doc/HTTP与WebSocket部署.md) | Gateway-Konfiguration, Redis-Broadcast, Migrationsschritte und Checkliste zur Fehlerbehebung |
| [Benchmarks der Kernkomponenten](Doc/Benchmark/核心组件性能测试.md) | Benchmark-Daten und Tuning-Empfehlungen für Zeitausdrücke, Vorlagenersetzung und SQL-Fragment-Parsing |

- Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Live-Demo: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Regeln für mehrsprachige READMEs: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Mitwirken

### Build und Test

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` baut, führt Tests aus und prüft Lokalisierung sowie den README-Sprachumschalter
- README-Prüfungen: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` und `pwsh -File check-readme-structure.ps1`
- Benchmarks: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Repository-Struktur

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

### Veröffentlichung

Lösen Sie einen Tag mit Präfix `v` aus (zum Beispiel `v5.0.2026.1024`), um `.github/workflows/publish.yml` zu starten. Der Workflow packt `AntJob`, `AntJob.Extensions` und `AntJob.Web`, veröffentlicht sie auf NuGet.org und GitHub Packages und erstellt ein GitHub Release, dessen Notizen dem passenden Abschnitt der `ChangeLog.md` entnommen werden (die Assets umfassen nupkg und snupkg). Ein manueller Lauf veröffentlicht nur Pakete und erstellt kein Release. Commits auf master, die `AntJob/` oder `AntJob.Extensions/` berühren, erzeugen über `publish-beta.yml` zusätzlich Beta-Pakete.

### Feedback

- Stellen Sie vor dem Einreichen sicher, dass `dotnet build` und die relevanten Tests durchlaufen; halten Sie sich an den Code-Stil des Repositorys.
- Melden Sie Fehler und Vorschläge über [Issue](https://github.com/NewLifeX/AntJob/issues); Stars und PRs sind willkommen.

## Ökosystem-Karte

NewLife ist ein geschichtetes Ökosystem aus Open-Source-Projekten, die jeweils eigene Versionen und Release-Zyklen haben. Die folgende Karte ist in allen NewLife-Repositories wortgleich; jedes Projekt verlinkt auf sein Repository und das zugehörige NuGet-Paket.

| Projekt | Funktion | Downloads |
| --- | --- | --- |
| **Grundlagen** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Die grundlegende Kernbibliothek des NewLife-Ökosystems: einheitlich für Protokollierung, Konfiguration, Caching, Netzwerk, Serialisierung, Zeitplanung und APM-Tracing – auf hohe Leistung und wenige Allokationen ausgelegt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Hochleistungs-Datenmiddleware für .NET: mehrstufiges Caching, automatisches Sharding von Tabellen und Datenbanken sowie stark typisierte Abfragen tragen Einzeltabellen mit Dutzenden Milliarden Zeilen und sind mit Dutzenden Datenbanken kompatibel. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hochleistungs-Netzwerkbibliothek für .NET mit TCP/UDP und SRMP; auf einer Maschine gemessen 1,77 Mio. pps und 4 Mio. langlebige Verbindungen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Einheitliches .NET-Framework für Fernkommunikation: über SRMP, HTTP und WebSocket für RPC, Streaming-Push, Gerätebefehle und automatische Updates. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Plattformübergreifendes Service-Framework für lang laufende .NET-Anwendungen: installiert Programme als Systemdienst und bietet Start/Stopp, Überwachung, Neustart und Selbstheilung aus einer Hand. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | dotnet-new-Vorlagen für NewLife-Projekte: Verwaltungsbackend, WebApi, Datenschicht, Hintergrundaufgaben, Systemdienste und Netzwerkdienste. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Datenspeicher & Messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Hochleistungs-Redis-Client für .NET: Latenz im Mikrosekundenbereich, integrierter Verbindungspool und Nachrichtenwarteschlangen; angepasst an Redis-Dienste von Alibaba Cloud, Tencent Cloud und Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Vollständig verwalteter RocketMQ-Client für .NET: Anbindung über Remoting und gRPC, ohne Abhängigkeiten von Drittanbietern; geeignet für Apache RocketMQ und Message-Queue-Dienste mehrerer Clouds. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-Implementierung ohne Abhängigkeiten von Drittanbietern: Client und Broker in einem Paket, MQTT 3.1 bis 5.0, mit Cluster, Bridging und Regelwerk ab Werk. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybride Datenbank in reinem C#: läuft eingebettet oder im Netzwerk; eine Engine vereint relationale, Zeitreihen-, Nachrichtenwarteschlangen- und Schlüssel-Wert-Speicherung. Für Backup und Umzug genügt eine Ordnerkopie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | MySQL-ADO.NET-Treiber in reinem C#, ohne Abhängigkeiten von Drittanbietern: gepipelte Batch-Schreibvorgänge und durchgängige Asynchronität erhöhen den Durchsatz; Unterstützung für XCode und EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | TDengine-ADO.NET-Treiber in reinem C#: wählt anhand der Adresse automatisch REST, WebSocket oder natives RPC; die beiden erstgenannten Varianten benötigen keine lokalen dynamischen Bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ADO.NET-Treiber in reinem C#, ohne Abhängigkeiten von Drittanbietern: ein Paket für PrestoDB und Trino, vorrangig an XCode angepasst, mit Unterstützung für schreibgeschütztes EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & verteilt** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Schnelle Infrastruktur für .NET-Verwaltungsbackends: einmal die Entität definiert, erhält man eine Administrationsoberfläche mit Benutzerrechten und Standard-APIs; SSO, OAuth-Server und Mandantenfähigkeit sind integriert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Frontend-Theme für Cube auf Vue 3 + Element Plus: Sobald das Backend Controller und Feldmetadaten definiert, stehen nutzbare CRUD-Seiten bereit; partielle Überschreibungen und Micro-Frontend-Montage werden unterstützt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Frontend-Theme für Cube auf React 19 + Ant Design 6: erzeugt Listen und Formulare aus den Feldmetadaten des Backends; zusammen mit NewLife.Cube genügt das Referenzieren der Pakete für ein vollständiges Verwaltungsbackend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Bündelt Registrierung/Discovery, Konfiguration, Überwachung, Releases und Gateway einer verteilten Anwendung in einer Plattform: zwei Zeilen Code in der Anwendung und ein Agent pro Knoten genügen zur Anbindung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Reine .NET-Plattform für verteilte Aufgabenplanung und Echtzeit-Datenverarbeitung: teilt große Aufgaben in parallele Shards, wiederholt Fehlschläge automatisch; in der Fachlogik genügt ein Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **KI, Oberfläche & Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Open-Source-KI-Basisbibliothek für .NET: einheitliches IChatClient-Interface für 47 Modellanbieter, mit Funktionsaufrufen, MCP, Multimodalität und Multi-Agent-Unterstützung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Open-Source-Webchat-System und KI-Gateway auf Basis von NewLife.AI: Unterhaltungen mit mehreren Modellen sowie Skill- und Verbrauchsverwaltung; eigenständig bereitstellbar oder in ASP.NET Core einbettbar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Vollständig verwaltete .NET-Grundbibliothek für Bilder: mehrformatige Kodierung und Dekodierung, Pixelverarbeitung und 2D-Rendering ohne Grafikkomponenten des Systems; NativeAOT-fähig. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Plattformübergreifendes UI-Framework für industrielle HMI, Monitoring-Panels und souveräne Büroanwendungen: Die verwaltete Schicht liefert UI-Baum, Layout, Stile und Eingabe-Routing; native Brücken haben Vorrang, eigenes Zeichnen dient als Rückfallebene. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliothek für visuelles Verstehen in .NET: macht aus Pixeln durchsuchbare und entscheidungsfähige Ergebnisse zu Text, Barcodes, Objekten und Gesichtern; die Erkennungs-Engine ist austauschbar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine-Learning-Bibliothek für tabellarische und streamende Daten in .NET: In vier Schritten – Daten abrufen, trainieren, speichern, vorhersagen – werden Fachtabellen zu einsatzfähigen Modellen; über ONNX lassen sich extern trainierte Ergebnisse wiederverwenden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-Standardbibliothek: definiert einheitliche Treiberschnittstellen, Gerätemodelle und Transportverträge, entkoppelt IoT-Plattformen von Hardwaretreibern und liefert allgemeine Treiber für serielle Schnittstellen, TCP, HTTP und mehr. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Modbus-Protokollbibliothek für die Industrie: Master und Slave, 19 Funktionscodes und die Übertragungsarten TCP, UDP, RTU und ASCII; aufeinanderfolgende Adressen lassen sich für die Batch-Erfassung zusammenfassen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens-S7-Protokollbibliothek: rein verwalteter Zugriff auf die Reihen S7-200 bis S7-1500, Lesen und Schreiben von DB- sowie Ein- und Ausgangsbereichen, integrierter SPS-Simulator und Einsatz als Standard-IoT-Treiber. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-SPS-Protokollbibliothek: über FINS/TCP, FINS/UDP und HostLink für Geräte mit Netzwerk- oder serieller Schnittstelle; ohne Abhängigkeiten von Drittanbietern werden Speicherbereiche gelesen, geschrieben und Geräte überwacht. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Kommunikationsbibliothek für Mitsubishi-SPS: über serielles FxLinks sowie MC- und SLMP-Ethernet-Frames für die Reihen FX, Q, iQ-R und weitere; rein verwaltet und ohne kommerzielle Lizenzbibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Kommunikationstreiber für Schneider-SPS: liest und schreibt native Adressen wie %MW, %M, %I und %QW über Modbus TCP; tagbasiertes Lesen und Schreiben sowie automatische Typumwandlung kapseln die Protokolldetails. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC-UA- und OPC-DA-Treiber: vereinheitlicht beide OPC-Servertypen unter einer Schnittstelle zum Lesen und Schreiben von IoT-Punkten; Ergebnisse enthalten Qualitätskennzeichen und Zeitstempel, gedacht für Prozesssteuerung und Datenerfassung in der Fertigung. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP-Protokollstack für die Gebäudeautomation: rein verwaltete Geräteerkennung, Eigenschafts-Lese- und Schreibzugriffe, COV-Änderungsabonnements und Alarmbehandlung; Client und Server in einem, einsetzbar als IoT-Plattformtreiber. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Kompletter LoRaWAN-Netzwerk- und Anwendungsserver in reinem C#: bindet Semtech-Gateways an und übernimmt OTAA-/ABP-Registrierung, Downlink-Planung für Class A/C sowie Datenpersistenz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Leichtgewichtige IoT-Plattform und Edge-Gateway: sammelt Gerätedaten über NewLife.IoT-Treiber, meldet per HTTP/MQTT nach oben und sendet Steuerbefehle; dient als Grundgerüst für eigene Plattformen. | — |
| **Fahrzeugtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Kompletter JT/T-808-Pfad für Fahrzeugortung und -überwachung: alle drei Protokollversionen 2011/2013/2019 mit über 70 Nachrichtenkörpern sowie TCP-Gateway, Web-Verwaltung und konsumierende Dienste. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T-809-Protokoll für die Kopplung von Transportaufsichtsplattformen: Client und Server für über- und untergeordnete Plattformen, verschlüsselte Verbindungen und Geschäftsnachrichten der drei Versionen 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T-1078-Fahrzeugvideoprotokoll: parst RTP und remuxt zu FLV/fMP4; bietet TCP/UDP-Anbindung, Live-Streaming per HTTP/WebSocket sowie Wiedergabe von Aufzeichnungen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domänenkomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Open-Source-Bibliothek für Office-Dokumente in .NET: liest und schreibt Excel, Word, PPT, PDF und weitere Formate ohne externe Abhängigkeiten; für KI-gestützte Bearbeitung mit Struktur-Snapshots und Anker-Patches. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Plattformübergreifende Audiobibliothek für .NET: Codecs, DSP, Sprachvorverarbeitung und Container-Lese-/Schreibzugriffe, vorrangig rein verwaltet; die Signalverarbeitungskette lässt sich frei kombinieren. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | .NET-Videobibliothek für IoT-Überwachung und Echtzeit-Streaming: eine Frame-basierte API bündelt Codecs, Container und Streaming-Einspeisung; deckt Szenarien wie ONVIF und GB/T 28181 ab. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Ein IMap-Interface vereint geografische Dienste wie Baidu, AMap, Tencent und Tianditu; eingebaut sind Koordinatenumrechnung und ein Circuit-Breaker für mehrere Schlüssel, sodass ein Anbieterwechsel ohne Codeänderung möglich ist. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-Zuordnungsdatenbank für den Servereinsatz: offline per speichergemappter binärer Suche ohne Laden der gesamten Tabelle, online optional mit Cache; die Datendatei wird automatisch aktualisiert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Offline-Bibliothek chinesischer Feiertage für Anwesenheit, Schichtplanung und Abrechnung: enthält Feiertage und Ausgleichstage vergangener Jahre, kann künftige Jahre ableiten und liefert Mondkalender sowie die 24 Solarterme. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Werkzeuge & Produkte** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Plattformübergreifende Offline-Werkzeugkiste für Entwickler und Betrieb: bündelt Codegenerierung, Debuggen von Netzwerk und Industriegeräten, Ver- und Entschlüsselung, reguläre Ausdrücke und Textverarbeitung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliothek zur Steuerung der Ausführungsreihenfolge von xUnit-Tests: Tests laufen in Quellcode-Reihenfolge oder nach Priorität über das TestOrder-Attribut, sodass voneinander abhängige Fälle wie vorgesehen ausgeführt werden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host für Proxyserver: Ein Prozess betreibt gleichzeitig NAT-Portweiterleitung sowie HTTP-Forward- und -Reverse-Proxy; als Systemdienst installierbar, mit Hot Reload der Konfiguration und NativeAOT-Unterstützung. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sofort einsetzbare selbst gehostete Git-Plattform: unterstützt öffentliche und private Repositorys sowie Rechte auf Team- und Personenebene; Code-Browser, Blame-Überprüfung und Betriebsprotokollierung sind integriert. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | .NET-Laufzeitinstaller, der sich aus älteren Hosts starten lässt: wählt je nach System automatisch eine LTS- oder STS-Version und installiert sie still; deckt auch ältere Windows- und Linux-Systeme ab. | — |

> Die Badges zeigen das Haupt-NuGet-Paket jedes Projekts; bei OPC werden UA und DA nebeneinander aufgeführt. Weitere Theme-, Erweiterungs- und Satellitenpakete stehen auf den jeweiligen NuGet-Seiten. Weitere hier nicht aufgeführte Komponenten (Office-Erweiterungen, Protokolltreiber, Themes und mehr) sind in der [NewLifeX-Organisation](https://github.com/NewLifeX) und auf [newlifex.com](https://newlifex.com) zu finden.

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

NewLife wurde 2002 gegründet und widmet sich seit mehr als zwei Jahrzehnten dem .NET-, IoT- und KI-Ökosystem. Das Team verantwortet fast 100 Open-Source-Projekte, davon 48 Hauptprojekte in der Ökosystem-Karte. Unser Leitspruch lautet: „Lernen kennt kein Dienstalter – wer es beherrscht, wird zum Lehrmeister“.

Die Open-Source-Projekte decken die Bereiche Energie, Logistik und Paketzustellung, Gesundheitswesen, Automobilelektronik, Industrieautomation, Bildung, grenzüberschreitenden E-Commerce, Unternehmensführung, Internet, Big Data und souveräne IT ab und liefern für diese Branchen integrierte Hard- und Softwarelösungen.

Die Open-Source-Komponenten wurden auf NuGet insgesamt <!--nuget-total:start-->6.97M<!--nuget-total:end--> Mal heruntergeladen (gesamtes Ökosystem, Stand 2026-12).

Website: https://newlifex.com · Open-Source-Organisation: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat-Offizieller Account: 智能大石头 (zum Folgen scannen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lizenz

Dieses Projekt steht unter der [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE)-Lizenz © 2002-2026 NewLife Team. Sie dürfen es frei verwenden, verändern und weitergeben.

> Wenn dieses Projekt für Sie hilfreich ist, geben Sie ihm gerne einen Star, teilen Sie es in Ihrem Team oder reichen Sie Verbesserungsvorschläge über Issue/PR ein.
