# NewLife.AntJob - Mrówkowe planowanie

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

**AntJob** to rozproszona platforma planowania zadań i danych w czasie rzeczywistym, zbudowana w całości w .NET: każde duże zadanie jest dzielone na równoległe fragmenty czasu i danych, przydzielane do elastycznych węzłów roboczych, ponawiane w przypadku błędu i odtwarzane w celu uzupełnienia danych, a konsola webowa umożliwia monitorowanie na żywo.

Kod źródłowy: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Samouczek: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Demo na żywo (środowisko hostowane): [http://ant.newlifex.com](http://ant.newlifex.com/)  

> ⚠️ To tłumaczenie może być nieaktualne; wiążący jest [English README](README.md).

**Spis treści**: [Szybki start](#szybki-start) · [Główne funkcje](#główne-funkcje) · [Mapa ekosystemu](#mapa-ekosystemu) · [Dokumentacja](#dokumentacja) · [Współtworzenie](#współtworzenie) · [Zespół](#zespół) · [Licencja](#licencja)

## Szybki start

### Instalacja

```bash
dotnet add package NewLife.AntJob
```

### Szablon (zalecany)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Minimalny przykład

Poniższy kod źródłowy znajduje się w [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Utwórz projekt .NET Core 3.1+ i dodaj odwołanie do AntJob z NuGet. Utwórz instancję Scheduler i skonfiguruj dostawcę sieciowego.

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

Dodaj pierwszą procedurę obsługi zaplanowanego zadania:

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

Handlery zadań muszą dziedziczyć po `Handler` i przesłaniać `Execute`, aby zaimplementować logikę biznesową. Wartości Time i Step ustawione w konstruktorze są używane tylko przy pierwszej rejestracji; późniejsze zmiany wykonuje się w konsoli.

Możesz też użyć asynchronicznego handlera zaplanowanego zadania:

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

### Uruchomienie

Klient przy pierwszym uruchomieniu automatycznie próbuje połączyć się z `tcp://127.0.0.1:9999` i `tcp://ant.newlifex.com:9999` (aktywny/rezerwowy), zgodnie z konfiguracją `AntSetting`. Jeśli w `Server` skonfigurowano adres `http(s)://`, automatycznie przełącza się na kanał HTTP i odbiera powiadomienia wypychane przez WebSocket.

Przykładowy log:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Konsola webowa i resetowanie

Wdróż AntJob.Web (IIS / Kestrel / Docker), a następnie zmień ustawienie Server klienta na adres usługi. Osobny AntServer nie jest wymagany:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Po zalogowaniu klienta nawiązuje on długotrwałe połączenie WebSocket z `/AntJob/Notify` poprzez heartbeaty HTTP, aby odbierać powiadomienia o zmianach zadań i nadejściu komunikatów; gdy WebSocket jest niedostępny, nadal działa w interwale odpytywania. Po włączeniu zadania w konsoli centrum planowania dzieli zadania według punktów czasu i przydziela je: możesz przeglądać szczegóły zadań, ponawiać nieudane zadania i zbiorczo resetować zadania, aby ponownie obliczyć historię. Uruchom kilka agentów, aby skalować w poziomie — każde zadanie jest wykonywane przez dokładnie jeden węzeł, a nieudane zadania są ponawiane zgodnie z polityką.

### Planowanie wyłącznie z plików lokalnych

Gdy `NetworkJobProvider` nie jest skonfigurowany, używany jest domyślny lokalny dostawca, odpowiedni do debugowania offline na jednej maszynie.

### Docker (przykładowo)

> Oficjalny obraz nie jest jeszcze udostępniany; możesz przygotować własny w swojej organizacji:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Topologie wdrożeń

| Topologia | Opis |
| --- | --- |
| Pojedyncza instancja | Web + Server + JobApp na tej samej maszynie do celów programistycznych i testowych |
| Wysoka dostępność dwóch centrów | Dwa adresy centrum planowania oddzielone przecinkami (aktywny/rezerwowy) z automatycznym przełączaniem awaryjnym klienta |
| Klaster wielu węzłów wykonawczych | Kilka węzłów wykonawczych pogrupowanych według biznesu lub obciążenia, połączonych ze wspólnym centrum planowania |
| Hybrydowa | Dwa centra + wiele węzłów wykonawczych w produkcji; osobne klastry dla testów i środowiska przedprodukcyjnego |

## Główne funkcje

AntJob wykorzystuje ideę „mrówek przenoszących dom”, aby dzielić każde duże zadanie na małe części, które mogą być wykonywane równolegle. Pomysł powstał w Lujiazui w Szanghaju podczas kryzysu finansowego w 2008 roku, w odpowiedzi na pilną potrzebę instytucji finansowych dotyczącą taniej i wydajnej analizy danych. Porównywalne systemy to XxlJob, Quartz, Hangfire, Airflow (w niektórych scenariuszach) oraz własne klastry skryptów uruchamianych według harmonogramu; AntJob kładzie nacisk na „dzielenie danych/czasu + ponawianie + ujednoliconą obsługę wielu trybów” oraz nieinwazyjną integrację z istniejącym ekosystemem .NET przedsiębiorstwa, co potwierdzono planowaniem w skali bilionów i dziesiątkami miliardów rekordów czyszczenia danych.

<details>
<summary><b>Typowe przypadki użycia</b> (4)</summary>

| Scenariusz | Dlaczego AntJob pasuje |
| --- | --- |
| Ogromne ilości logów / zamówień / transakcji / danych urządzeń | Ciągłe wydobywanie i obliczenia w czasie rzeczywistym na stale rosnących zbiorach danych |
| Agregacja krocząca według okna czasu | Okna sekundowe / minutowe / godzinowe / dzienne / niestandardowe okna Cron są obliczane fragment po fragmencie |
| Uzupełnianie i ponowne obliczanie danych | Historyczne zakresy można resetować i odtwarzać bez wpływu na bieżące okna |
| Przetwarzanie wsadowe o wysokiej współbieżności | Rozproszone między centrami danych z elastyczną liczbą węzłów |

</details>

<details>
<summary><b>Kluczowe możliwości</b> (11)</summary>

| Możliwość | Co daje |
| --- | --- |
| Wiele trybów planowania | Czas, okno danych, komunikat, Cron, instrukcje SQL i dynamiczne skrypty C# |
| Dzielenie zadań na fragmenty czasu i danych | Do granularności sekundowej, z nadrabianiem zaległości, uzupełnianiem i zbiorczym resetowaniem |
| Niezawodne dostarczanie zadań | Automatyczne ponawianie z opóźnieniem w przypadku błędu, tolerujące przejściowe awarie zależności |
| Elastyczny klaster | Z natury bezstanowe węzły wykonawcze, które można skalować w dowolnym momencie |
| Protokoły komunikacji | HTTP REST + powiadomienia wypychane przez WebSocket (zalecane domyślnie), zgodne z TCP RPC z NewLife.Remoting |
| Wizualne monitorowanie | Konsola webowa z wykresami zadań w czasie rzeczywistym, statusem zadań i węzłami online |
| Panel zadania | Dynamiczna regulacja parametrów oraz statystyki czasu działania z konsoli |
| Wymienne dostawcy | Implementacje `IJobProvider` dla źródeł sieciowych, plikowych oraz własnych źródeł lokalnych |
| Lekkie zależności | Rdzeń opiera się na własnym ekosystemie NewLife (logowanie, konfiguracja, śledzenie), co ogranicza zewnętrzną złożoność |
| Wieloplatformowość i wiele TFM | Od .NET Framework 4.5 do .NET 8/9 |
| Silne nazwy i długoterminowa zgodność | Wygodne dla prywatnych wdrożeń korporacyjnych i pakowania wtórnego |

</details>

<details>
<summary><b>Tryby planowania</b> (5)</summary>

| Tryb | Zastosowanie, granularność i kluczowe pola |
| --- | --- |
| Czas / Cron | Ogólne zadania cykliczne o granularności od sekund do Cron, sterowane przez `Job.Time` / `Cron`; wyrażenia Cron zastępują stałe interwały Start+Step |
| Dane (okno czasu) | Tryb przetwarza nowo dodane dane według fragmentów czasu (od sekundy do dowolnego okna), sterowany przez Start / End; brakujące okna są uzupełniane automatycznie, idealne do obliczeń kroczących na tabelach dzienników i logów |
| Komunikat | Pasywny, sterowany komunikatami tryb czasu rzeczywistego: `Body` komunikatu wypychanego z zewnątrz lub pochodzącego z kolejki staje się zadaniem |
| SQL / oparte na danych | Skanuje tabelę danych i dzieli ją według klucza głównego/czasu (wsadowo); komponent rozszerzenia często używany do uzupełniania danych historycznych lub migracji masowej |
| Dynamiczny skrypt C# | Szybkie eksperymenty i aktualizacje na gorąco dla małej logiki; skrypt jest kompilowany i wykonywany w czasie działania, z uwzględnieniem ograniczeń uprawnień i piaskownicy |

</details>

<details>
<summary><b>Architektura i moduły rdzenia</b> (9)</summary>

| Komponent | Odpowiedzialność |
| --- | --- |
| AntJob.Server | Logika serwera centrum planowania: metadane Job i Task, fragmentowanie, przydzielanie i polityka ponawiania |
| AntJob.Web | Platforma zarządzania wizualnego zbudowana na NewLife.Cube: izolacja aplikacji wielu dzierżawców, uprawnienia, monitorowanie |
| AntJob (biblioteka) | SDK klienta: abstrakcje Scheduler i Handler, komunikacja sieciowa, opakowania kontekstu |
| AntJob.Extensions | Rozszerzone typy planowania: SqlMessage, DataHandler, MessageHandler, CSharpHandler itp. |
| Samples | Przykładowe projekty (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Silnik planowania zarządzający cyklem życia handlerów i wysyłaniem zadań |
| Handler | Klasa bazowa dla modułów biznesowych; każdy moduł implementuje `Execute` / `ExecuteAsync` |
| IJobProvider | Dostawca źródeł zadań obsługujący źródła sieciowe, lokalne i niestandardowe |
| JobContext | Środowisko wykonania i stan jednego zadania, w tym statystyki i pomocniki logowania |

</details>

<details>
<summary><b>Niezawodność i spójność</b> (6)</summary>

| Gwarancja | Jak to działa |
| --- | --- |
| Atomowe przydzielanie zadań | Dany identyfikator zadania jest przejmowany przez dokładnie jeden węzeł |
| Maszyna stanów | Ready -> Processing -> Completed / Error / Cancelled |
| Automatyczne ponawianie | Nieudane zadania są ponawiane po opóźnieniu (domyślnie 1 minuta), do N razy (konfigurowalne) |
| Mechanizm resetowania | Zbiorcze resetowanie zakresu historycznego w celu ponownego obliczenia (uzupełnienie / korekta) |
| Idempotencja | Logika biznesowa powinna implementować zapisy idempotentne oparte na kluczach głównych i oknach czasu |
| Heartbeat i tabela obecności | Wykrywanie online/offline węzłów w czasie rzeczywistym, obsługa elastycznego skalowania |

</details>

<details>
<summary><b>Konfiguracja</b> (7)</summary>

| Ustawienie | Znaczenie |
| --- | --- |
| `Server` | Adres(y) centrum planowania. `http(s)://` używa kanału HTTP + WebSocket, `tcp://` używa kanału zgodnego z RPC, np. `https://a.example.com,https://b.example.com` lub `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Poświadczenia izolacji aplikacji, rejestrowane automatycznie lub rozdzielane ręcznie |
| `Debug` | Przełącznik debugowania, który wypisuje bardziej szczegółowe logi |
| `UseRegistry` | Czy rozwiązywać adresy usług przez rejestr Stardust (domyślnie true); ustaw false, jeśli łączysz się bezpośrednio przez bramę |
| `MessageIdlePeriod` | Okres bezczynnego odpytywania dla zadań typu komunikat w sekundach (domyślnie 15); powiadomienie o komunikacie przez kanał HTTP natychmiast je wybudza |
| Baza danych | Połączenia po stronie Web/Server automatycznie tworzą tabele poprzez inżynierię odwrotną XCode |
| Integracja ze Stardust | Opcjonalne możliwości rejestru, APM i centrum konfiguracji po stronie Web/Server |

</details>

<details>
<summary><b>Mechanizmy rozszerzeń</b> (6)</summary>

| Mechanizm | Jak używać |
| --- | --- |
| Niestandardowy handler | Dziedzicz po `Handler`, przesłoń `Execute(JobContext ctx)` i zwróć liczbę pomyślnie przetworzonych elementów |
| Niestandardowy dostawca źródła danych | Zaimplementuj `IJobProvider` (na przykład Kafka / Redis Stream / REST) |
| Planowanie komunikatów | `MessageHandler` zamienia dowolną treść komunikatu w zadania |
| SQL / oparte na danych | `SqlMessage` + `DataHandler` skanują i dzielą dane |
| Skrypty dynamiczne | `CSharpHandler` umożliwia szybkie eksperymentowanie metodą prób i błędów za pomocą skryptów (ogranicz uprawnienia w produkcji) |
| Pakowanie oparte na wtyczkach | Silne nazwy i obsługa wielu TFM pozwalają umieszczać handlery w osobnych zestawach i podłączać je na gorąco |

</details>

<details>
<summary><b>Wydajność i planowanie pojemności</b> (7)</summary>

| Pozycja | Wskazówki |
| --- | --- |
| Liczba fragmentów na zadanie | Do dziesiątek miliardów rekordów historii zadań, w zależności od pojemności bazy danych |
| Przepustowość na węzeł | Zależy od logiki biznesowej handlera; narzut planowania frameworka jest minimalny (sterowanie planowaniem w pamięci) |
| Obciążenie GC | Wewnętrznie używane są pule obiektów i pamięci podręczne, wykorzystujące optymalizacje NewLife.Core |
| Granularność fragmentów | Utrzymuj umiarkowaną; zbyt drobne fragmenty zwiększają narzut metadanych planowania |
| Obciążenie bazy danych | Stosuj wsadowe operacje we/wy lub pamięć podręczną, aby zmniejszyć obciążenie bazy danych |
| Duże okna obliczeniowe | Preferuj tryb Data z pętlą po podoknach |
| Sprawdzona skala | Masowa wysyłka SMS-ów dla funduszy, 6 miliardów wierszy pociętych z jednej tabeli, 12 milionów zamówień kurierskich dziennie, dziesiątki miliardów rekordów czyszczenia danych i roczne planowanie w skali bilionów |

</details>

<details>
<summary><b>Podstawowe pojęcia</b> (5)</summary>

| Pojęcie | Znaczenie |
| --- | --- |
| Job | Konfiguracja zadania: czas/krok/Cron/tryb/limit współbieżności itp. |
| Task | Najmniejsza jednostka wykonawcza po utworzeniu zadania, z punktem czasu lub przedziałem i treścią komunikatu |
| Handler | Nośnik logiki biznesowej, którego cyklem życia zarządza Scheduler |
| JobContext | Kontekst wykonania jednego zadania, obejmujący Task, statystyki i pomocniki logowania |
| IJobProvider | Dostawca źródeł zadań (sieciowy/lokalny/niestandardowy) |

</details>

<details>
<summary><b>Porównanie z innymi systemami planowania</b> (4)</summary>

| System | Czym AntJob się różni |
| --- | --- |
| Quartz.NET | Czysta biblioteka planowania/Cron; AntJob dodaje dzielenie danych i komunikatów, ponowne obliczanie i proste fragmentowanie klastra |
| Hangfire | Trwałe zadania w tle; AntJob koncentruje się na ciągłym dzieleniu czasu i danych, a nie na jednorazowej kolejce zadań |
| XXL-JOB | Ekosystem Java; AntJob jest natywny dla .NET, z ujednoliconą obsługą wielu trybów i dynamicznymi skryptami |
| Airflow | Orkiestracja DAG; AntJob jest lżejszy i koncentruje się na przetwarzaniu okien o wysokiej częstotliwości, może uzupełniać Airflow |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Pytanie | Odpowiedź |
| --- | --- |
| Dlaczego zadania po rejestracji są domyślnie zatrzymane? | Aby zapobiec masowemu uruchamianiu przed skonfigurowaniem parametrów; włącz je ręcznie w konsoli webowej |
| Jak ponownie obliczyć miesiąc danych? | Zmień czas rozpoczęcia w panelu zadania, zresetuj określony zakres czasu lub zbiorczo zaznacz zadania i zresetuj je |
| Czy nieudane zadania blokują kolejne? | Nie; nieudane zadania są ponawiane z opóźnieniem, a inne okna są nadal planowane |
| Czy mogę używać tylko HTTP/WebSocket? | Tak. Ustaw `Server` na adres `http://` lub `https://`, a klient automatycznie użyje HTTP REST + powiadomień WebSocket bez osobnego AntServer; adresy `tcp://` zachowują kanał zgodny z RPC |
| Jak ograniczyć ryzyko skryptów? | Wyłącz nieużywany CSharpHandler lub odizoluj go w osobnym procesie z konfiguracją minimalnych uprawnień |

</details>

<details>
<summary><b>Postęp aktualizacji do wersji v4</b> (5)</summary>

| Pozycja | Status |
| --- | --- |
| Dostęp HTTP | Gotowe: AntWeb zapewnia usługi planowania, AntServer nie jest wymagany; powiadomienia wypychane przez WebSocket są dostarczane wraz z kanałem HTTP |
| Ulepszone planowanie cykliczne | Gotowe: obsługiwane są wyrażenia Cron, stopniowo zastępujące stałe krokowanie Start+Step |
| Wstępnie generowane zadania | Planowane: wykonanie dokładnie na czas (poprawa dokładności, do oceny) |
| Aktywne opóźnienie zadania | Gotowe: żądanie opóźnienia podczas wykonywania bez liczenia tego jako błąd |
| Więcej trybów planowania | Planowane: standardowy AntAgent, obejmujący planowanie SQL / C#, a następnie tryby ekstrakcji i wypychania |

</details>

<details>
<summary><b>Plan rozwoju po v4</b> (4)</summary>

| Pozycja | Opis |
| --- | --- |
| API aktywnego opóźnienia zadania | Oceń opóźnienie podczas wykonywania i uruchom później bez liczenia tego jako błąd |
| Wymienne kanały alertów | E-mail / Webhook / WeCom i inne kanały |
| Eksport metryk monitorowania | Wielowymiarowy eksport dla Prometheus / OpenTelemetry |
| Opcjonalna warstwa DAG | Orkiestracja DAG / zależności po ustabilizowaniu rdzenia |

</details>

### Diagramy architektury

Topologia komponentów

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

Aplikacja zadaniowa (implementuje IJob)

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

Architektura master/slave centrum planowania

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

## Mapa ekosystemu

NewLife to warstwowy ekosystem niezależnie wersjonowanych projektów open source. Poniższa mapa jest udostępniana dosłownie w każdym repozytorium NewLife; każdy projekt zawiera link do swojego repozytorium i głównego pakietu NuGet.

| Projekt | Co robi | Pobrania |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Rejestrowanie logów, konfiguracja, pamięć podręczna, obsługa sieci, serializacja, harmonogram zadań i śledzenie APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Oprogramowanie pośredniczące do danych: pojedyncze tabele w skali dziesiątek miliardów wierszy, automatyczne fragmentowanie, rozdzielenie odczytu i zapisu, ponad 10 baz danych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Wydajna biblioteka sieciowa: 1,77 mln pps / 14,5 Gbps na jednej maszynie (TCP 1KB, 2026-10), 4 mln długotrwałych połączeń TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikacja protokołami i framework RPC dla aplikacji klient/serwer oraz urządzeń IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Instaluje aplikacje .NET jako demony systemowe: usługi Windows i systemd w Linuksie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Szablony projektów `dotnet new` dla projektów konsolowych, web, API, usług, danych i IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dane i komunikacja** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klient Redis z opóźnieniem w mikrosekundach, milionami operacji na sekundę i wbudowanymi kolejkami komunikatów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | W pełni zarządzany klient RocketMQ dla Apache RocketMQ i Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klient i serwer MQTT, w tym łączność z Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybrydowa baza danych w C#: wbudowana lub sieciowa, relacyjna, szeregów czasowych, kolejka komunikatów i KV w jednym. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Sterownik MySql i warstwa pomocnicza zbudowana na stosie danych NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | W pełni zarządzany sterownik ADO.NET do TDengine z transportem REST, WebSocket i natywnym RPC, bez zależności natywnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Czysty sterownik ADO.NET Presto/Trino w C# bez zależności innych firm, z integracją z ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web i systemy rozproszone** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Framework do szybkiego budowania platform administracyjnych: uprawnienia, SSO, serwer OAuth i szkielet CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Rozdzielony przykład frontendu dla Cube: backend WebAPI z dokumentacją Swagger oraz klienci React, Vue i Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Rozproszona platforma usług: zarządzanie węzłami, APM, centrum konfiguracji, rejestr usług i centrum wydań. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platforma do rozproszonych zadań i planowania danych w czasie rzeczywistym z fragmentowaniem, ponowieniami i uzupełnianiem zaległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI i wizja** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Ujednolicony klient dla 46 dostawców LLM oraz ChatAI — gotowa do uruchomienia aplikacja czatu webowego. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | W pełni zarządzany fundament przetwarzania obrazu: model pikseli, kontrakty kodeków, rysowanie i metadane bez zależności natywnych. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algorytmy wizji komputerowej: OCR, kody kreskowe, wykrywanie obiektów i rozpoznawanie twarzy na bazie NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Uczenie maszynowe na danych tabelarycznych dla .NET: zamień tabele baz danych i arkusze Excel w gotowe do wdrożenia modele prognozowania i klasyfikacji. | — |
| **Przemysł i IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Standardowa biblioteka IoT definiująca kontrakty protokołów i abstrakcje urządzeń. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementacja Modbus TCP/RTU/ASCII na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokół sterowników Siemens PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokół sterowników Omron PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokół sterowników Mitsubishi Melsec PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Sterownik komunikacji ze sterownikami Schneider zbudowany na Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klient OPC do dostępu do danych przemysłowych. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stos protokołów automatyki budynkowej BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokół LoRaWAN o małym zużyciu energii do łączności IoT na duże odległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lekka platforma IoT open source z zarządzaniem bramami i urządzeniami. | — |
| **Telematyka pojazdów** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokół pozycjonowania pojazdów JT/T 808: ponad 70 typów treści komunikatów, wersje 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokół platforma-platforma JT/T 809 dla organów transportu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Wideo pokładowe JT/T 1078: parsowanie RTP, remuksowanie do FLV/fMP4 i transmisja strumieniowa na żywo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponenty domenowe** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Jeden pakiet dla Excel, Word, PPT, PDF i ponad 15 formatów dokumentów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Wieloplatformowe audio: kodeki, wejście/wyjście urządzeń, DSP, kontenery i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Kodeki wideo, formaty kontenerów, przetwarzanie klatek i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Ujednolicony interfejs dla Baidu, AMap, Tencent i Tianditu z geokodowaniem i konwersją współrzędnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokalizacja IPv4 z bazą danych offline mapowaną w pamięci i zapasowym interfejsem API online. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Biblioteka rozpoznawania chińskich świąt i dni roboczych wyrównawczych z wbudowanymi danymi rocznymi i obsługą świąt księżycowych, w pełni offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Narzędzia i produkty** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Zestaw narzędzi dla programistów: sieć, port szeregowy, kryptografia, wyrażenia regularne, Modbus i MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Rozszerzenia testów jednostkowych: klasy bazowe testów, testy sterowane danymi i pomocniki wstrzykiwania zależności. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Samodzielnie hostowany system zarządzania kodem źródłowym Git. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Automatycznie instaluje pasujące środowisko uruchomieniowe .NET, gdy zostanie uruchomiony ze starszego hosta. | — |

> Odznaki pokazują główny pakiet każdego projektu; pakiety motywów, rozszerzeń i satelitarne są wymienione na ich stronach NuGet. Ponad 30 pakietów niewymienionych tutaj (FTP, rozszerzenia Office, sterowniki protokołów i inne) jest dostępnych w [organizacji NewLifeX](https://github.com/NewLifeX) i na [newlifex.com](https://newlifex.com).

## Dokumentacja

| Dokument | Opis |
| --- | --- |
| [Wymagania](Doc/需求文档.md) | Wizja, cele główne, wymagania funkcjonalne 7 głównych modułów i lista odłożonych pozycji |
| [Lista funkcji](Doc/功能清单.md) | Trójwymiarowe śledzenie statusu implementacji/testów/komentarzy 85 funkcji (w tym obowiązkowa kontrola podziału) |
| [Architektura](Doc/架构设计.md) | Architektura warstwowa, odpowiedzialności kluczowych komponentów, diagramy sekwencji kluczowych procesów, decyzje projektowe |
| [Wdrożenie HTTP i WebSocket](Doc/HTTP与WebSocket部署.md) | Konfiguracja bramy, rozgłaszanie Redis, kroki migracji i lista kontrolna rozwiązywania problemów |
| [Testy wydajności komponentów rdzenia](Doc/Benchmark/核心组件性能测试.md) | Dane z testów porównawczych i zalecenia dotyczące strojenia dla wyrażeń czasu, zastępowania szablonów i analizy fragmentów SQL |

- Samouczek: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Demo na żywo: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Zasady wielojęzycznych README: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Współtworzenie

### Kompilacja i testy

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` kompiluje, uruchamia testy i sprawdza lokalizację oraz przełącznik języków w README
- Kontrole README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` i `pwsh -File check-readme-structure.ps1`
- Testy wydajności: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Struktura repozytorium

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

### Wydanie

Wypchnij tag z prefiksem `v` (na przykład `v5.0.2026.1024`), aby uruchomić `.github/workflows/publish.yml`. Workflow pakuje `AntJob`, `AntJob.Extensions` i `AntJob.Web`, publikuje je w NuGet.org i GitHub Packages oraz tworzy GitHub Release, którego opis pochodzi z odpowiedniej sekcji `ChangeLog.md` (zasoby obejmują nupkg i snupkg). Ręczne uruchomienie tylko publikuje pakiety i nie tworzy Release. Commity na master, które zmieniają `AntJob/` lub `AntJob.Extensions/`, generują również pakiety beta przez `publish-beta.yml`.

### Opinie

- Przed zgłoszeniem upewnij się, że `dotnet build` i odpowiednie testy przechodzą; przestrzegaj stylu kodu repozytorium.
- Zgłaszaj błędy i sugestie przez [Issue](https://github.com/NewLifeX/AntJob/issues); gwiazdki i PR-y są mile widziane.

## Zespół

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Zespół NewLife, założony w 2002 roku, od ponad dwóch dekad działa w ekosystemie .NET i IoT, utrzymuje blisko 100 projektów open source (44 z nich to projekty kluczowe dla tej mapy) i dostarcza zintegrowane rozwiązania sprzętowo-programowe dla branż energetycznej, logistycznej, ochrony zdrowia, sterowania przemysłowego i internetowej. Kierujemy się motto „nauka nie ma starszeństwa — mistrzostwo budzi szacunek”.

Komponenty open source zostały pobrane z NuGet <!--nuget-total:start-->6.48M<!--nuget-total:end--> razy (w całym ekosystemie, stan na 2026-10).

Strona internetowa: https://newlifex.com · Organizacja open source: https://github.com/NewLifeX

<details>
<summary>Oficjalne konto WeChat: 智能大石头 (zeskanuj, aby obserwować)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licencja

Ten projekt jest objęty licencją [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. Możesz go swobodnie używać, modyfikować i redystrybuować.

> Jeśli ten projekt jest dla Ciebie pomocny, zostaw gwiazdkę, udostępnij go swojemu zespołowi lub zgłoś sugestie ulepszeń przez Issue/PR.
