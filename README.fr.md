# NewLife.AntJob - Ordonnancement des fourmis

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

**AntJob** est une plateforme d'ordonnancement de tâches et de données en temps réel, entièrement développée en .NET : toute tâche volumineuse est découpée en tranches temporelles ou de données exécutées en parallèle, distribuée à des nœuds d'exécution élastiques, relancée en cas d'échec et rejouée pour le rattrapage (backfill), avec une console web pour la supervision en direct.

Dépôt open source : [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Tutoriel : [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Démo en ligne (environnement hébergé) : [http://ant.newlifex.com](http://ant.newlifex.com/)  


**Sommaire** : [Démarrage rapide](#démarrage-rapide) · [Fonctionnalités principales](#fonctionnalités-principales) · [Carte de l'écosystème](#carte-de-lécosystème) · [Documentation](#documentation) · [Contribuer](#contribuer) · [Équipe](#équipe) · [Licence](#licence)

## Démarrage rapide

### Installation

```bash
dotnet add package NewLife.AntJob
```

### Modèle (recommandé)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Exemple minimal

Le code source suivant se trouve dans [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Créez un projet .NET Core 3.1+ et référencez AntJob depuis NuGet. Instanciez un Scheduler et configurez un fournisseur réseau.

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

Ajoutez un premier gestionnaire de tâche planifiée :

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

Les gestionnaires de tâches doivent hériter de `Handler` et redéfinir `Execute` pour implémenter la logique métier. Les valeurs Time et Step définies dans le constructeur ne servent qu'au premier enregistrement ; les modifications ultérieures s'effectuent dans la console.

Ou utilisez un gestionnaire de tâche planifiée asynchrone :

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

### Exécution

Au premier démarrage, il tente automatiquement de se connecter à `tcp://127.0.0.1:9999` et `tcp://ant.newlifex.com:9999` (actif/secours), selon la configuration `AntSetting`. Si `Server` est configuré avec une adresse `http(s)://`, le client bascule automatiquement sur le canal HTTP et reçoit les notifications descendantes via WebSocket.

Exemple de journal :

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Console web et réinitialisation

Déployez AntJob.Web (IIS / Kestrel / Docker), puis modifiez le paramètre Server du client pour le faire pointer vers l'adresse de son service. Aucun AntServer distinct n'est nécessaire :

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Après la connexion du client, celui-ci établit une connexion WebSocket persistante sur `/AntJob/Notify` au moyen de heartbeats HTTP afin de recevoir les notifications de changement de tâche et d'arrivée de message ; lorsque WebSocket est indisponible, le client continue de fonctionner selon l'intervalle d'interrogation. Dès qu'une tâche est activée dans la console, le centre d'ordonnancement découpe les tâches par point temporel et les distribue : vous pouvez consulter le détail des tâches, relancer les erreurs et réinitialiser des tâches par lots pour recalculer l'historique. Lancez plusieurs Agents pour monter en charge — chaque tâche donnée n'est exécutée que par un seul nœud, et les échecs sont relancés selon la stratégie définie.

### Ordonnancement local sur fichier uniquement

Lorsque `NetworkJobProvider` n'est pas configuré, le fournisseur local par défaut est utilisé ; il convient au débogage hors ligne sur une seule machine.

### Docker (à titre d'illustration)

> Aucune image officielle n'est encore fournie ; vous pouvez en créer une au sein de votre organisation :

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Topologies de déploiement

| Topologie | Description |
| --- | --- |
| Instance unique | Web + Server + JobApp sur la même machine, pour le développement et les tests |
| Haute disponibilité à double centre | Deux adresses de centre d'ordonnancement séparées par une virgule (actif/secours), avec bascule automatique du client |
| Cluster multi-exécution | Plusieurs nœuds d'exécution, regroupés par activité ou par charge, reliés à un centre d'ordonnancement unifié |
| Hybride | Double centre + plusieurs nœuds d'exécution en production ; clusters distincts pour les environnements de test et de préproduction |

## Fonctionnalités principales

AntJob reprend l'idée des « fourmis qui déménagent » pour découper toute tâche volumineuse en petits morceaux exécutables en parallèle. L'idée est née à Lujiazui (Shanghai) pendant la crise financière de 2008, en réponse au besoin urgent des institutions financières d'analyses de données peu coûteuses et très efficaces. Les systèmes comparables incluent XxlJob, Quartz, Hangfire, Airflow (dans certains scénarios) et des clusters de scripts planifiés maison ; AntJob met l'accent sur le « découpage données/temps + reprise + modes multiples unifiés » et sur une intégration non intrusive à l'écosystème .NET existant de l'entreprise, validée par un ordonnancement à l'échelle des milliers de milliards de tâches et par des dizaines de milliards d'enregistrements de nettoyage de données.

<details>
<summary><b>Cas d'usage typiques</b> (4)</summary>

| Scénario | Pourquoi AntJob convient |
| --- | --- |
| Journaux / commandes / transactions / données d'appareils massifs | Extraction continue et calcul en temps réel sur des jeux de données toujours croissants |
| Agrégation glissante par fenêtre temporelle | Les fenêtres seconde / minute / heure / jour / Cron personnalisé sont calculées tranche par tranche |
| Backfill et recalcul de données | Les plages historiques peuvent être réinitialisées et rejouées sans affecter les fenêtres actives |
| Traitement par lots à forte concurrence | Réparti sur plusieurs centres de données avec un nombre élastique de nœuds |

</details>

<details>
<summary><b>Capacités clés</b> (11)</summary>

| Capacité | Ce qu'elle apporte |
| --- | --- |
| Modes d'ordonnancement multiples | Temps, fenêtre de données, message, Cron, instructions SQL et scripts C# dynamiques |
| Découpage temporel et de données des tâches | Jusqu'à la seconde, avec rattrapage, backfill et réinitialisation par lots |
| Livraison fiable des tâches | Reprise différée automatique en cas d'échec, tolérant les défaillances transitoires des dépendances |
| Cluster élastique | Nœuds d'exécution naturellement sans état, extensibles ou réduits à tout moment |
| Protocoles de communication | REST HTTP + notifications descendantes WebSocket (valeur par défaut recommandée), compatibles avec le RPC TCP de NewLife.Remoting |
| Supervision visuelle | Console web pour les courbes de tâches en temps réel, l'état des tâches et les nœuds en ligne |
| Panneau de tâche | Réglage dynamique des paramètres et statistiques d'exécution depuis la console |
| Fournisseurs enfichables | Implémentations `IJobProvider` pour sources réseau, fichier et personnalisées locales |
| Dépendances légères | Le cœur s'appuie sur l'écosystème NewLife (journalisation, configuration, traçage), ce qui réduit la complexité externe |
| Multiplateforme et multi-TFM | De .NET Framework 4.5 à .NET 8/9 |
| Nommage fort et compatibilité à long terme | Pratique pour le déploiement privé en entreprise et le repackaging |

</details>

<details>
<summary><b>Modes d'ordonnancement</b> (5)</summary>

| Mode | Cas d'usage, granularité et champs clés |
| --- | --- |
| Temps / Cron | Tâches périodiques générales, de la seconde au Cron, pilotées par `Job.Time` / `Cron` ; les expressions Cron remplacent les intervalles fixes Start+Step |
| Données (fenêtre temporelle) | Traite les données nouvellement ajoutées par tranche de temps (de la seconde à n'importe quelle fenêtre), piloté par Start / End ; les fenêtres manquantes sont comblées automatiquement, idéal pour le calcul glissant sur les tables de journaux |
| Message | Mode passif piloté par messages en temps réel : le `Body` d'un message poussé ou mis en file devient une tâche |
| SQL / piloté par les données | Analyse une table de données et la découpe par clé primaire ou par temps (lot) ; composant d'extension souvent utilisé pour le backfill historique ou la migration en masse |
| Script C# dynamique | Expérimentations rapides et mises à jour à chaud de petites logiques ; le script est compilé et exécuté à l'exécution, sous réserve des limites de permission et de bac à sable |

</details>

<details>
<summary><b>Architecture et modules principaux</b> (9)</summary>

| Composant | Responsabilité |
| --- | --- |
| AntJob.Server | Logique serveur du centre d'ordonnancement : métadonnées Job et Task, découpage, affectation et politique de reprise |
| AntJob.Web | Plateforme de gestion visuelle basée sur NewLife.Cube : isolation multi-locataire par application, permissions, supervision |
| AntJob (bibliothèque) | SDK client : abstractions Scheduler et Handler, communication réseau, enveloppes de contexte |
| AntJob.Extensions | Types d'ordonnancement étendus : SqlMessage, DataHandler, MessageHandler, CSharpHandler, etc. |
| Samples | Projets d'exemple (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Moteur d'ordonnancement central qui gère le cycle de vie des gestionnaires et la distribution des tâches |
| Handler | Classe de base des modules métier ; chaque module implémente `Execute` / `ExecuteAsync` |
| IJobProvider | Fournisseur de source de tâches prenant en charge les sources réseau, locales et personnalisées |
| JobContext | Environnement d'exécution et état d'une tâche, y compris les statistiques et les aides à la journalisation |

</details>

<details>
<summary><b>Fiabilité et cohérence</b> (6)</summary>

| Garantie | Fonctionnement |
| --- | --- |
| Affectation atomique des tâches | Un identifiant de tâche donné n'est acquis que par un seul nœud |
| Machine à états | Prêt -> En cours -> Terminé / Erreur / Annulé |
| Reprise automatique | Les tâches en échec sont relancées après un délai (1 minute par défaut), jusqu'à N fois (configurable) |
| Mécanisme de réinitialisation | Réinitialisation par lots d'une plage historique pour recalcul (backfill / correction) |
| Idempotence | La logique métier doit implémenter des écritures idempotentes fondées sur les clés primaires et les fenêtres temporelles |
| Heartbeat et table des nœuds en ligne | Détection en temps réel des nœuds en ligne ou hors ligne, pour une mise à l'échelle élastique |

</details>

<details>
<summary><b>Configuration</b> (7)</summary>

| Paramètre | Signification |
| --- | --- |
| `Server` | Adresse(s) du centre d'ordonnancement. `http(s)://` utilise le canal HTTP + WebSocket, `tcp://` le canal compatible RPC, par ex. `https://a.example.com,https://b.example.com` ou `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Identifiants d'isolation applicative, enregistrés automatiquement ou distribués manuellement |
| `Debug` | Interrupteur de débogage qui produit des journaux plus détaillés |
| `UseRegistry` | Résoudre ou non les adresses de service via le registre Stardust (true par défaut) ; passer à false en cas de connexion directe via une passerelle |
| `MessageIdlePeriod` | Période d'inactivité des requêtes pour les tâches de type message, en secondes (15 par défaut) ; une notification de message sur le canal HTTP la réveille immédiatement |
| Base de données | Les connexions côté Web/Server créent automatiquement les tables via l'ingénierie inverse de XCode |
| Intégration Stardust | Capacités optionnelles de registre, d'APM et de centre de configuration pour le côté Web/Server |

</details>

<details>
<summary><b>Mécanismes d'extension</b> (6)</summary>

| Mécanisme | Utilisation |
| --- | --- |
| Gestionnaire personnalisé | Hériter de `Handler`, redéfinir `Execute(JobContext ctx)` et renvoyer le nombre d'éléments traités avec succès |
| Fournisseur de source de données personnalisé | Implémenter `IJobProvider` (par exemple Kafka / Redis Stream / REST) |
| Ordonnancement de messages | `MessageHandler` transforme un corps de message quelconque en tâches |
| SQL / piloté par les données | `SqlMessage` + `DataHandler` analysent et découpent les données |
| Scripts dynamiques | `CSharpHandler` permet des essais rapides par script (restreindre les permissions en production) |
| Packaging enfichable | Le nommage fort et le support multi-TFM permettent de placer les gestionnaires dans des assemblys séparés et de les brancher à chaud |

</details>

<details>
<summary><b>Performances et dimensionnement</b> (7)</summary>

| Élément | Recommandation |
| --- | --- |
| Volume de tranches par tâche | Jusqu'à des dizaines de milliards d'enregistrements d'historique, selon la capacité de la base |
| Débit par nœud | Dépend de la logique métier du gestionnaire ; la surcharge d'ordonnancement du framework est minime (pilotage en mémoire) |
| Pression sur le GC | Des pools d'objets et des caches sont utilisés en interne, tirant parti des optimisations de NewLife.Core |
| Granularité des tranches | À garder modérée ; des tranches trop fines augmentent la surcharge des métadonnées d'ordonnancement |
| Pression sur la base de données | Utiliser des E/S par lots ou la mise en cache pour réduire la charge |
| Grandes fenêtres de calcul | Préférer le mode Données avec une boucle sur des sous-fenêtres |
| Échelle éprouvée | Envoi massif de SMS par un fonds, 6 milliards de lignes découpées dans une seule table, 12 millions de commandes express par jour, des dizaines de milliards d'enregistrements nettoyés et un ordonnancement annuel à l'échelle des milliers de milliards |

</details>

<details>
<summary><b>Concepts clés</b> (5)</summary>

| Concept | Signification |
| --- | --- |
| Job | Configuration de la tâche : temps/pas/Cron/mode/limite de concurrence, etc. |
| Task | La plus petite unité d'exécution issue de l'instanciation d'une Job, avec un point ou un intervalle temporel et un corps de message |
| Handler | Porteur de la logique métier dont le cycle de vie est géré par le Scheduler |
| JobContext | Contexte d'exécution d'une tâche, incluant la Task, les statistiques et les aides à la journalisation |
| IJobProvider | Fournisseur de source de tâches (réseau/local/personnalisé) |

</details>

<details>
<summary><b>Comparaison avec d'autres ordonnanceurs</b> (4)</summary>

| Système | En quoi AntJob diffère |
| --- | --- |
| Quartz.NET | Bibliothèque pure d'ordonnancement et de Cron ; AntJob ajoute le découpage des données et des messages, le recalcul et un sharding de cluster simple |
| Hangfire | Tâches d'arrière-plan persistantes ; AntJob se concentre sur le découpage continu temps/données plutôt que sur une file de tâches ponctuelles |
| XXL-JOB | Écosystème Java ; AntJob est natif .NET, avec des modes multiples unifiés et du scripting dynamique |
| Airflow | Orchestration de DAG ; AntJob est plus léger et se concentre sur le traitement de fenêtres à haute fréquence, et peut compléter Airflow |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Question | Réponse |
| --- | --- |
| Pourquoi les tâches sont-elles arrêtées par défaut après l'enregistrement ? | Pour éviter un grand nombre de démarrages avant que les paramètres soient configurés ; activez-les manuellement dans la console web |
| Comment recalculer un mois de données ? | Modifiez l'heure de début dans le panneau de tâche, réinitialisez la plage de temps spécifiée, ou sélectionnez des tâches par lots et réinitialisez-les |
| Les tâches en échec bloquent-elles les suivantes ? | Non ; les tâches en échec sont relancées avec un délai pendant que les autres fenêtres continuent d'être ordonnancées |
| Puis-je n'utiliser que HTTP/WebSocket ? | Oui. Définissez `Server` avec une adresse `http://` ou `https://` et le client utilise automatiquement REST HTTP + notifications WebSocket, sans AntServer distinct ; les adresses `tcp://` conservent le canal compatible RPC |
| Comment limiter les risques liés aux scripts ? | Désactivez le CSharpHandler inutilisé, ou isolez-le dans un processus séparé avec une configuration au moindre privilège |

</details>

<details>
<summary><b>Avancement de la migration v4</b> (5)</summary>

| Élément | État |
| --- | --- |
| Accès HTTP | Terminé : AntWeb fournit les services d'ordonnancement, sans AntServer ; les notifications descendantes WebSocket sont livrées avec le canal HTTP |
| Ordonnancement planifié amélioré | Terminé : les expressions Cron sont prises en charge et remplacent progressivement le pas fixe Start+Step |
| Tâches pré-générées | Prévu : exécution exactement à l'heure (amélioration de la précision, à évaluer) |
| Report de tâche actif | Terminé : demander un report pendant l'exécution sans le compter comme un échec |
| Plus de modes d'ordonnancement | Prévu : AntAgent régulier, intégrant l'ordonnancement SQL / C#, avec les modes extraction et push par la suite |

</details>

<details>
<summary><b>Feuille de route au-delà de la v4</b> (4)</summary>

| Élément | Description |
| --- | --- |
| API de report de tâche active | Évaluer un report pendant l'exécution et relancer plus tard sans le compter comme une erreur |
| Canaux d'alerte enfichables | E-mail / Webhook / WeCom et autres canaux |
| Export des métriques de supervision | Export multidimensionnel pour Prometheus / OpenTelemetry |
| Couche DAG optionnelle | Orchestration DAG / de dépendances après stabilisation du cœur |

</details>

### Schémas d'architecture

Topologie des composants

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

Application de tâches (implémente IJob)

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

Architecture maître/esclave du centre d'ordonnancement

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

## Documentation

| Document | Description |
| --- | --- |
| [Exigences](Doc/需求文档.md) | Vision, objectifs clés, exigences fonctionnelles des 7 grands modules et liste des éléments différés |
| [Liste des fonctionnalités](Doc/功能清单.md) | Suivi tridimensionnel implémentation/test/commentaire de 85 fonctionnalités (avec le contrôle obligatoire du découpage) |
| [Architecture](Doc/架构设计.md) | Architecture en couches, responsabilités des composants clés, diagrammes de séquence des processus clés, décisions de conception |
| [Déploiement HTTP et WebSocket](Doc/HTTP与WebSocket部署.md) | Configuration de la passerelle, diffusion Redis, étapes de migration et liste de contrôle de dépannage |
| [Benchmarks des composants clés](Doc/Benchmark/核心组件性能测试.md) | Données de référence et conseils de réglage pour les expressions temporelles, le remplacement de modèles et l'analyse de fragments SQL |

- Tutoriel : [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Démo en ligne : [http://ant.newlifex.com](http://ant.newlifex.com/)
- Règles des README multilingues : [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Contribuer

### Compilation et tests

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI : `.github/workflows/test.yml` compile, exécute les tests et vérifie la localisation ainsi que le sélecteur de langue du README
- Vérifications du README : `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` et `pwsh -File check-readme-structure.ps1`
- Benchmarks : `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Organisation du dépôt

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

### Publication

Poussez un tag préfixé par `v` (par exemple `v5.0.2026.1024`) pour déclencher `.github/workflows/publish.yml`. Le workflow empaquette `AntJob`, `AntJob.Extensions` et `AntJob.Web`, les publie sur NuGet.org et GitHub Packages, puis crée une GitHub Release dont les notes proviennent de la section correspondante de `ChangeLog.md` (les assets incluent nupkg et snupkg). Une exécution manuelle ne publie que les paquets et ne crée pas de Release. Les commits touchant `AntJob/` ou `AntJob.Extensions/` sur master produisent également des paquets bêta via `publish-beta.yml`.

### Retours

- Avant de soumettre, assurez-vous que `dotnet build` et les tests concernés passent ; respectez le style de code du dépôt.
- Signalez les bogues et les suggestions via [Issue](https://github.com/NewLifeX/AntJob/issues) ; les Stars et les PR sont les bienvenues.

## Carte de l'écosystème

L'écosystème NewLife est organisé en couches selon les dépendances ; chaque projet est versionné et publié indépendamment. La carte ci-dessous est reprise à l'identique dans tous les dépôts NewLife ; chaque projet renvoie à son dépôt de code et au paquet NuGet correspondant.

| Projet | Rôle | Téléchargements |
| --- | --- | --- |
| **Fondation** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Bibliothèque centrale de l'écosystème NewLife : fournit de manière unifiée journalisation, configuration, cache, réseau, sérialisation, ordonnancement et traçage APM, avec de hautes performances et des allocations réduites. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Intergiciel de données .NET hautes performances : compatible avec des dizaines de bases de données, il gère des tables uniques de dizaines de milliards de lignes grâce à ses caches multiniveaux, à son partitionnement automatique des tables et des bases et à ses requêtes fortement typées. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Bibliothèque de communication réseau .NET hautes performances : prend en charge les protocoles TCP/UDP et SRMP, avec des mesures sur une seule machine de 1,77 million de paquets par seconde (pps) et de 4 millions de connexions persistantes. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Framework unifié de communication à distance pour .NET : transporte RPC, diffusion en flux continu, transmission de commandes aux appareils et mises à jour automatiques via SRMP, HTTP et WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Framework de services multiplateforme pour applications .NET de longue durée : installe un programme comme service système et gère de manière unifiée son démarrage, son arrêt, sa supervision, son redémarrage et sa récupération automatique. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Collection de modèles dotnet new pour les projets NewLife : couvre les back-offices d'administration, WebApi, la couche de données, les tâches en arrière-plan, les démons système et les services réseau. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Stockage de données et messagerie** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis .NET hautes performances : latence de l'ordre de la microseconde, pool de connexions et files de messages intégrés ; compatible avec les services Redis d'Alibaba Cloud, de Tencent Cloud et de Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ .NET entièrement managé : prend en charge les protocoles Remoting et gRPC, sans aucune dépendance tierce, et est compatible avec Apache RocketMQ ainsi qu'avec plusieurs services de messagerie cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implémentation du protocole MQTT sans dépendance tierce : le même paquet fournit client et broker, couvre les versions 3.1 à 5.0 et intègre clustering, pontage et moteur de règles. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Base de données hybride en C# pur : fonctionne en mode embarqué ou en réseau ; un même moteur réunit données relationnelles, séries temporelles, files de messages et stockage clé-valeur, et la copie du dossier suffit pour la sauvegarde et la migration. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pilote ADO.NET MySQL en C# pur et sans dépendance tierce : les écritures groupées en pipeline et l'asynchronisme de bout en bout améliorent le débit ; compatible avec XCode et EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pilote ADO.NET TDengine en C# pur : choisit automatiquement REST, WebSocket ou RPC natif selon l'adresse ; les deux premiers ne nécessitent aucune bibliothèque native locale. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pilote ADO.NET en C# pur et sans dépendance tierce : un seul paquet compatible avec PrestoDB et Trino, adapté en priorité à XCode et prenant en charge EF Core/EF6 en lecture seule. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web et systèmes distribués** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infrastructure de développement rapide de back-offices pour .NET : il suffit de définir une entité pour obtenir un back-office doté de permissions utilisateurs et d'une API standard, avec SSO, serveur OAuth et gestion multi-locataires intégrés. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Habillage front-end Vue 3 + Element Plus pour Cube : une fois les contrôleurs et les métadonnées de champs définis côté backend, les pages CRUD sont directement utilisables ; prend en charge les surcharges locales et l'assemblage en micro-frontends. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Habillage front-end React 19 + Ant Design 6 pour Cube : génère listes et formulaires à partir des métadonnées de champs du backend ; associé à NewLife.Cube, il suffit d'ajouter les paquets pour obtenir un back-office complet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Réunit en une seule plateforme l'enregistrement et la découverte de services, la configuration, la supervision, la publication et la passerelle pour applications distribuées ; deux lignes de code dans l'application et un agent installé sur chaque nœud suffisent pour l'intégrer. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Plateforme de planification de tâches distribuées et de calcul de données en temps réel, 100 % .NET : découpe les tâches volumineuses en partitions parallèles et réessaie automatiquement en cas d'échec ; côté métier, il suffit d'écrire un seul Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **IA, interfaces et vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Bibliothèque de base d'IA open source pour .NET : l'interface unifiée IChatClient connecte 47 fournisseurs de modèles et fournit appels de fonctions, MCP, multimodalité et capacités multi-agents. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Système de chat Web standard open source et passerelle d'IA basés sur NewLife.AI : ils gèrent les dialogues multi-modèles ainsi que les compétences et la consommation, et peuvent être déployés de façon autonome ou intégrés à ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Bibliothèque fondamentale d'imagerie .NET entièrement managée : encodage et décodage de nombreux formats, traitement des pixels et rendu 2D sans composants graphiques système ; prend en charge NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Framework d'interface multiplateforme pour les HMI industriels, les tableaux de bord de supervision et la bureautique souveraine : entièrement managé, il fournit un arbre d'interface, la disposition, les styles et le routage des entrées, en privilégiant les ponts natifs et en se rabattant sur son propre rendu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliothèque de compréhension visuelle pour .NET : convertit les pixels en résultats de texte, de codes-barres, d'objets et de visages, consultables et exploitables pour la décision, avec des moteurs de reconnaissance interchangeables. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Bibliothèque d'apprentissage automatique pour .NET dédiée aux données tabulaires et aux flux : transforme une table métier en modèle déployable en quatre étapes (extraction, entraînement, sauvegarde et prédiction) et réutilise des modèles entraînés ailleurs grâce à ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie et IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Bibliothèque standard pour l'IoT : définit des interfaces de pilotes, un modèle d'appareils et des contrats de transport unifiés, découple les plateformes IoT des pilotes matériels et fournit des pilotes génériques pour le port série, TCP, HTTP, etc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Bibliothèque du protocole Modbus pour les environnements industriels : rôles maître et esclave, 19 codes de fonction et transports TCP/UDP/RTU/ASCII pris en charge, avec fusion des adresses contiguës pour des acquisitions par lots. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Bibliothèque du protocole Siemens S7 : accès entièrement managé aux séries S7-200 à S7-1500, lecture et écriture des blocs DB et des zones d'entrées/sorties, simulateur d'automate programmable (PLC) intégré et utilisation possible comme pilote IoT standard. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Bibliothèque de protocoles pour les automates programmables Omron : FINS/TCP, FINS/UDP et HostLink couvrent les modèles Ethernet et série ; lecture et écriture des zones mémoire et supervision des équipements sans aucune dépendance tierce. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Bibliothèque de communication pour les automates programmables Mitsubishi : FxLinks en série et trames Ethernet MC et SLMP couvrent les séries FX, Q, iQ-R, etc. ; entièrement managée et sans dépendance à une bibliothèque à licence commerciale. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Pilote de communication pour automates programmables Schneider : s'appuie sur Modbus TCP pour interpréter les adresses natives %MW, %M, %I, %QW, etc. ; la lecture et l'écriture par tags ainsi que la conversion automatique des types masquent les détails du protocole. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Pilotes pour les protocoles OPC UA et OPC DA : unifient les deux types de serveurs OPC derrière une interface de lecture et d'écriture de points IoT, avec un code de qualité et un horodatage dans les résultats ; destinés au contrôle des procédés et à la collecte dans l'industrie manufacturière. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Pile de protocoles BACnet/IP pour l'automatisation des bâtiments : implémentation entièrement managée de la découverte d'équipements, de la lecture et de l'écriture de propriétés, de l'abonnement aux changements de valeur (COV) et du traitement des alarmes ; rôles client et serveur disponibles, utilisable comme pilote de plateforme IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Pile LoRaWAN complète, du serveur réseau au serveur applicatif : implémentée en C# pur, elle se connecte aux passerelles Semtech et assure l'activation OTAA/ABP, l'ordonnancement descendant de classe A/C et la persistance des données. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Plateforme IoT légère et passerelle de périphérie : collecte les données des équipements côté sud via les pilotes NewLife.IoT, les remonte et envoie les commandes côté nord via HTTP/MQTT ; peut servir de base à une plateforme personnalisée. | — |
| **Télématique embarquée** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Chaîne complète de localisation et de supervision de véhicules JT/T 808 : couvre les trois versions 2011/2013/2019 du protocole et plus de 70 corps de messages, avec passerelle TCP, administration Web et services de consommation des messages. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protocole d'interconnexion des plateformes JT/T 809 : fournit les rôles client et serveur pour les plateformes de supervision des transports de niveaux supérieur et inférieur, avec chiffrement des liaisons et prise en charge des messages métier des versions 2011, 2013 et 2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protocole de vidéo embarquée JT/T 1078 : analyse les flux RTP et les réencapsule en FLV/fMP4 ; fournit l'accès TCP/UDP, la diffusion en direct via HTTP/WebSocket et la lecture des enregistrements vidéo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Composants métier** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Bibliothèque open source de documents bureautiques pour .NET : lit et écrit de manière unifiée les formats Excel, Word, PPT, PDF, etc., sans aucune dépendance externe ; fournit à l'édition assistée par IA des instantanés de structure et des correctifs par points d'ancrage. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Bibliothèque de traitement audio multiplateforme pour .NET : privilégie une implémentation entièrement managée pour l'encodage et le décodage, le DSP, le prétraitement vocal, ainsi que la lecture et l'écriture de conteneurs ; la chaîne de signal est librement composable. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Bibliothèque vidéo .NET pour la surveillance IoT et la diffusion multimédia en temps réel : organise l'encodage et le décodage, les conteneurs et la diffusion de flux via une API au niveau des images ; couvre des scénarios vidéo comme ONVIF, GB/T 28181, etc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | L'interface IMap unifie les services géographiques Baidu, AMap, Tencent, Tianditu, etc., avec conversion des coordonnées et disjoncteur multi-clés intégrés ; changer de fournisseur ne nécessite aucune modification du code métier. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Base de localisation d'adresses IPv4 côté serveur : la recherche dichotomique hors ligne sur un fichier mappé en mémoire évite de charger toute la table ; recherche en ligne optionnelle avec cache et mise à jour automatique du fichier de données. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Bibliothèque hors ligne des jours fériés chinois pour le suivi des présences, la planification des équipes et la facturation : intègre les congés et les jours de compensation des années écoulées, peut calculer les années futures et inclut le calendrier lunaire ainsi que les vingt-quatre termes solaires. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Outils et produits** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Boîte à outils hors ligne multiplateforme pour les développeurs et les équipes d'exploitation : génération de code, débogage des réseaux et des équipements industriels, chiffrement et déchiffrement, expressions régulières et traitement de texte, entre autres. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliothèque de contrôle de l'ordre d'exécution des tests xUnit : permet de suivre l'ordre du code source ou de définir une priorité avec l'attribut TestOrder, afin que les tests qui dépendent les uns des autres s'exécutent dans l'ordre prévu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Hôte de serveurs proxy : héberge dans un seul processus la redirection de ports NAT ainsi que les proxies HTTP direct et inverse ; installable comme service système, avec rechargement à chaud de la configuration et prise en charge de NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Plateforme Git auto-hébergée prête à l'emploi : dépôts publics et privés, permissions à deux niveaux (équipe et individu), navigation dans le code, revue Blame et audit des opérations intégrés. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Programme d'installation du runtime .NET capable de démarrer depuis un hôte plus ancien : choisit automatiquement la version LTS ou STS adaptée au système et l'installe en mode silencieux, y compris sur les anciennes versions de Windows et sous Linux. | — |

> Les badges correspondent au paquet NuGet principal de chaque projet ; pour OPC, les deux paquets UA et DA sont affichés côte à côte. Les autres paquets de thèmes, d'extensions et satellites sont répertoriés sur leurs pages NuGet. Les autres composants absents du tableau (extensions Office, pilotes de protocoles, habillages, etc.) sont disponibles dans l'[organisation NewLifeX](https://github.com/NewLifeX) et sur [newlifex.com](https://newlifex.com).

## Équipe

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

NewLife a été fondée en 2002. Depuis plus de vingt ans, l'équipe se consacre à l'écosystème technologique .NET, à l'IoT et à l'IA, et pilote près d'une centaine de projets open source, dont 48 projets principaux recensés dans la carte de l'écosystème. Sa devise : « l'apprentissage ne connaît pas l'ancienneté ; celui qui maîtrise devient maître ».

Les projets open source couvrent l'énergie, la logistique et la livraison express, la santé, l'électronique automobile, le contrôle industriel, l'éducation, le commerce électronique transfrontalier, la gestion d'entreprise, l'Internet, le big data et l'informatique souveraine, entre autres secteurs. Ils fournissent à ces industries des solutions matérielles et logicielles intégrées.

Les composants open source cumulent <!--nuget-total:start-->6.97M<!--nuget-total:end--> téléchargements sur NuGet (ensemble de l'écosystème, chiffres arrêtés en 2026-12).

Site web : https://newlifex.com · Organisation open source : https://github.com/NewLifeX · NuGet : https://www.nuget.org/profiles/newlife

<details>
<summary>Compte officiel WeChat : 智能大石头 (scannez pour suivre)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licence

Ce projet est distribué sous licence [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 Équipe NewLife. Vous pouvez l'utiliser, le modifier et le redistribuer librement.

> Si ce projet vous est utile, n'hésitez pas à lui attribuer une Star, à le partager avec votre équipe ou à proposer des améliorations via Issue/PR.
