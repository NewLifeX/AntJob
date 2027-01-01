# NewLife.AntJob - アントスケジューリング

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->


**AntJob** は純粋な .NET で構築された分散タスク／リアルタイムデータスケジューリングプラットフォームです。大きなジョブを時間／データのスライスに分割して並列実行し、柔軟に増減できるワーカーノードへ配信します。失敗時はリトライし、バックフィル（補填）のための再実行も可能で、Web コンソールからリアルタイムに監視できます。

オープンソース： [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
チュートリアル： [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
ライブデモ（ホスト環境）： [http://ant.newlifex.com](http://ant.newlifex.com/)  

**目次**： [クイックスタート](#クイックスタート) · [主な機能](#主な機能) · [エコシステムマップ](#エコシステムマップ) · [ドキュメント](#ドキュメント) · [貢献](#貢献) · [新生命開発チーム](#新生命開発チーム) · [ライセンス](#ライセンス)

## クイックスタート

### インストール

```bash
dotnet add package NewLife.AntJob
```

### テンプレート（推奨）

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### 最小サンプル

以下のソースコードは [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent) にあります。.NET Core 3.1 以降のプロジェクトを作成し、NuGet から AntJob を参照してください。Scheduler をインスタンス化し、ネットワークプロバイダーを構成します。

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

最初のスケジュールジョブハンドラーを追加します：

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

ジョブハンドラーは `Handler` を継承し、`Execute` をオーバーライドして業務ロジックを実装する必要があります。コンストラクターで設定した Time と Step は初回登録にのみ使用され、以降の変更はコンソールで行います。

または、非同期のスケジュールジョブハンドラーを使用します：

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

### 実行

初回実行時は、`AntSetting` の構成に基づいて `tcp://127.0.0.1:9999` と `tcp://ant.newlifex.com:9999`（主系／待機系）への接続を自動的に試みます。`Server` に `http(s)://` 形式のアドレスを設定した場合は、自動的に HTTP チャネルへ切り替わり、WebSocket 経由でダウンストリーム通知を受信します。

ログ例：

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Web コンソールとリセット

AntJob.Web（IIS / Kestrel / Docker）をデプロイし、クライアントの Server 設定をそのサービスアドレスへ変更します。独立した AntServer は不要です：

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

クライアントはログイン後、HTTP ハートビートを介して `/AntJob/Notify` の WebSocket 長接続を確立し、ジョブ変更やメッセージ到達の通知を受信します。WebSocket が利用できない場合でも、ポーリング周期で動作を継続します。コンソールでジョブを有効化すると、スケジューリングセンターがタスクを時点ごとにスライスして配信します。タスク詳細の確認、エラーのリトライ、履歴を再計算するためのタスク一括リセットが可能です。複数の Agent を起動すればスケールアウトでき、各タスクは必ず 1 つのノードだけが実行し、失敗はポリシーに従ってリトライされます。

### ローカルファイルスケジューリングのみ

`NetworkJobProvider` を構成しない場合は既定のローカル Provider が使用され、単一マシンでのオフラインなデバッグに適しています。

### Docker（例示）

> 公式イメージはまだ提供されていません。組織内でパッケージ化できます：

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### デプロイトポロジー

| トポロジー | 説明 |
| --- | --- |
| シングルインスタンス | Web + Server + JobApp を同一マシンに置き、開発とテストに使用 |
| デュアルセンター高可用 | カンマ区切りの 2 つのスケジューリングセンターアドレス（主系／待機系）で、クライアントは自動フェイルオーバー |
| マルチ実行クラスタ | 業務や負荷でグループ化した複数の実行ノードが、統一されたスケジューリングセンターへ接続 |
| ハイブリッド | 本番環境はデュアルセンター + 複数の実行ノード、テスト／ステージングは別クラスタ |

## 主な機能

AntJob は「アリの引っ越し」の発想で、あらゆる大きなタスクを並列実行できる小さな断片に分割します。この発想は 2008 年の金融危機のさなか、上海・陸家嘴で、金融機関の低コストかつ高効率なデータ分析への切実な需要に応えて生まれました。類似システムには XxlJob、Quartz、Hangfire、Airflow（一部のシナリオ）や自作の定期スクリプトクラスタなどがあります。AntJob は「データ／時間スライス + リトライ + 複数モードの統一」と、企業の既存 .NET エコシステムへの非侵襲な統合を重視しており、兆件規模のスケジューリングと数百億件のデータクレンジング実績で検証されています。

<details>
<summary><b>典型的なユースケース</b> (4)</summary>

| シナリオ | AntJob が適する理由 |
| --- | --- |
| 膨大なログ／注文／取引／デバイスデータ | 増え続けるデータ集合に対する継続的な抽出とリアルタイム計算 |
| 時間ウィンドウによるローリング集計 | 秒／分／時／日／独自 Cron の各ウィンドウをスライス単位で計算 |
| データのバックフィルと再計算 | 履歴範囲をリセットして再実行でき、稼働中のウィンドウに影響しない |
| 高並列のバッチ処理 | 複数のデータセンターへ分散し、ノード数は伸縮自在 |

</details>

<details>
<summary><b>コア機能</b> (11)</summary>

| 機能 | 得られるもの |
| --- | --- |
| 複数のスケジューリングモード | 時間、データウィンドウ、メッセージ、Cron、SQL 文、C# 動的スクリプト |
| ジョブの時間／データスライス | 秒単位の粒度まで対応し、追いかけ実行・バックフィル・一括リセットが可能 |
| 信頼性の高いタスク配信 | 失敗時は遅延リトライを自動実行し、依存先の一時的な障害に耐える |
| 伸縮自在なクラスタ | 実行ノードは本質的にステートレスで、いつでもスケールアウト／インできる |
| 通信プロトコル | HTTP REST + WebSocket ダウンストリーム通知（推奨の既定）に加え、NewLife.Remoting TCP RPC と互換 |
| 可視化モニタリング | Web コンソールでジョブ曲線、タスク状態、オンラインノードをリアルタイム表示 |
| ジョブパネル | コンソールからパラメーターを動的に調整し、実行時統計を確認 |
| プラグイン可能なプロバイダー | ネットワーク、ファイル、ローカル独自ソース向けの `IJobProvider` 実装 |
| 軽量な依存関係 | コアは NewLife 自前のエコシステム（ログ、構成、トレーシング）に依存し、外部の複雑さを抑える |
| クロスプラットフォーム／マルチ TFM | .NET Framework 4.5 から .NET 8/9 まで |
| 厳密名と長期的な互換性 | 企業のプライベートデプロイや二次パッケージ化に便利 |

</details>

<details>
<summary><b>スケジューリングモード</b> (5)</summary>

| モード | 用途、粒度、主要フィールド |
| --- | --- |
| 時間 / Cron | 秒から Cron までの粒度で一般的な定期タスクを実行し、`Job.Time` / `Cron` で駆動。Cron 式は固定の Start+Step 間隔を置き換える |
| データ（時間ウィンドウ） | Start / End で駆動し、新規追加データを時間スライス（秒〜任意のウィンドウ）で処理。欠落したウィンドウは自動補填され、ジャーナル／ログテーブルのローリング計算に最適 |
| メッセージ | パッシブなリアルタイムメッセージ駆動モード。外部からプッシュ／キューされたメッセージの `Body` が 1 つのタスクになる |
| SQL / データ駆動 | データテーブルをスキャンし、主キー／時間でスライス（バッチ）。履歴バックフィルや一括移行でよく使われる拡張コンポーネント |
| C# 動的スクリプト | 小さなロジックの試験やホット更新向け。スクリプトは実行時にコンパイルされ、権限／サンドボックスの制約を受ける |

</details>

<details>
<summary><b>アーキテクチャとコアモジュール</b> (9)</summary>

| コンポーネント | 責務 |
| --- | --- |
| AntJob.Server | スケジューリングセンターのサーバーロジック。Job / Task のメタデータ、スライス、割り当て、リトライポリシー |
| AntJob.Web | NewLife.Cube 上に構築された可視化管理プラットフォーム。マルチテナントの App 分離、権限、モニタリング |
| AntJob（ライブラリ） | クライアント SDK。Scheduler と Handler の抽象、ネットワーク通信、コンテキストラッパー |
| AntJob.Extensions | 拡張スケジューリング種別。SqlMessage、DataHandler、MessageHandler、CSharpHandler など |
| Samples | サンプルプロジェクト（HisAgent、HisData、HisWeb、HelloWork） |
| Scheduler | Handler のライフサイクルとタスク配信を管理する中核のスケジューリングエンジン |
| Handler | 業務モジュールの基底クラス。各モジュールが `Execute` / `ExecuteAsync` を実装 |
| IJobProvider | ネットワーク、ローカル、独自ソースに対応するタスクソースプロバイダー |
| JobContext | 1 つのタスクの実行環境と状態。統計やログのヘルパーを含む |

</details>

<details>
<summary><b>信頼性と整合性</b> (6)</summary>

| 保証 | 仕組み |
| --- | --- |
| タスク割り当ての原子性 | 同じタスク ID は必ず 1 つのノードだけが取得する |
| ステートマシン | 準備完了 -> 処理中 -> 完了 / エラー / キャンセル |
| 自動リトライ | 失敗したタスクは遅延（既定 1 分）後にリトライし、最大 N 回まで（構成可能） |
| リセット機構 | 履歴範囲を一括リセットして再計算（バックフィル／修正） |
| 冪等性 | 業務ロジックは主キー／時間ウィンドウに基づく冪等な書き込みを実装すべき |
| ハートビートとオンラインテーブル | ノードのオンライン／オフラインをリアルタイムに検出し、伸縮自在なスケーリングを支える |

</details>

<details>
<summary><b>設定</b> (7)</summary>

| 項目 | 意味 |
| --- | --- |
| `Server` | スケジューリングセンターのアドレス。`http(s)://` は HTTP + WebSocket チャネル、`tcp://` は RPC 互換チャネルを使用。例：`https://a.example.com,https://b.example.com` や `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | アプリケーション分離用の資格情報。自動登録または手動配布 |
| `Debug` | より詳細なログを出力するデバッグスイッチ |
| `UseRegistry` | Stardust レジストリ経由でサービスアドレスを解決するかどうか（既定 true）。ゲートウェイ経由で直接接続する場合は false に設定 |
| `MessageIdlePeriod` | メッセージ型ジョブのアイドル要求周期（秒、既定 15）。HTTP チャネルのメッセージ通知が届くと即座に起床する |
| データベース | Web / Server 側の接続は XCode のリバースエンジニアリングによりテーブルを自動作成 |
| Stardust 統合 | Web / Server 側にレジストリ、APM、構成センターの機能を任意で提供 |

</details>

<details>
<summary><b>拡張メカニズム</b> (6)</summary>

| 仕組み | 使い方 |
| --- | --- |
| カスタムハンドラー | `Handler` を継承し、`Execute(JobContext ctx)` をオーバーライドして処理成功件数を返す |
| カスタムデータソースプロバイダー | `IJobProvider` を実装（Kafka / Redis Stream / REST など） |
| メッセージスケジューリング | `MessageHandler` が任意のメッセージ本文をタスクに変換 |
| SQL / データ駆動 | `SqlMessage` + `DataHandler` でデータをスキャンしてスライス |
| 動的スクリプト | `CSharpHandler` によりスクリプトで迅速に試行錯誤できる（本番では権限を制限） |
| プラグインベースのパッケージ化 | 厳密名とマルチ TFM 対応により、Handler を別アセンブリに置いてホットプラグ可能 |

</details>

<details>
<summary><b>パフォーマンスとキャパシティプランニング</b> (7)</summary>

| 項目 | 指針 |
| --- | --- |
| ジョブあたりのスライス量 | タスク履歴は数百億件規模まで。データベースの容量に依存 |
| ノードあたりのスループット | Handler の業務ロジックに依存。フレームワークのスケジューリングオーバーヘッドは最小（インメモリのスケジューリング制御） |
| GC プレッシャー | 内部でオブジェクトプールとキャッシュを使用し、NewLife.Core の最適化を活用 |
| スライス粒度 | 適度に保つ。細かすぎるスライスはスケジューリングメタデータのオーバーヘッドを増やす |
| データベース負荷 | バッチ I/O やキャッシュでデータベース負荷を低減 |
| 大規模な計算ウィンドウ | サブウィンドウループを伴うデータモードを推奨 |
| 実績規模 | 基金 SMS の大量送信、単一テーブル 60 億行のスライス、1 日 1,200 万件の宅配注文、数百億件のデータクレンジング、兆件規模の年間スケジューリング |

</details>

<details>
<summary><b>コア概念</b> (5)</summary>

| 概念 | 意味 |
| --- | --- |
| Job | ジョブ構成。時間／ステップ／Cron／モード／同時実行上限など |
| Task | ジョブをインスタンス化した後の最小実行単位。時点または区間とメッセージ本文を持つ |
| Handler | 業務ロジックの担い手。ライフサイクルは Scheduler が管理 |
| JobContext | 1 つのタスクの実行コンテキスト。Task、統計、ログのヘルパーを含む |
| IJobProvider | タスクソースプロバイダー（ネットワーク／ローカル／カスタム） |

</details>

<details>
<summary><b>他のスケジューラーとの比較</b> (4)</summary>

| システム | AntJob との違い |
| --- | --- |
| Quartz.NET | 純粋なスケジューリング／Cron ライブラリ。AntJob はデータ／メッセージのスライス、再計算、簡易なクラスタシャーディングを追加 |
| Hangfire | 永続化されたバックグラウンドジョブ。AntJob は単発のタスクキューではなく、継続的な時間／データスライスに注力 |
| XXL-JOB | Java エコシステム。AntJob は .NET ネイティブで、複数モードの統一と動的スクリプトを備える |
| Airflow | DAG オーケストレーション。AntJob はより軽量で高頻度のウィンドウ処理に注力し、Airflow を補完できる |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| 質問 | 回答 |
| --- | --- |
| 登録直後のジョブが既定で停止しているのはなぜ？ | パラメーター設定前に大量の起動が発生するのを防ぐため。Web コンソールで手動で有効化する |
| 1 か月分のデータを再計算するには？ | ジョブパネルで開始時刻を変更して指定時間範囲をリセットするか、タスクを複数選択してリセットする |
| 失敗したタスクは後続のタスクをブロックする？ | いいえ。失敗したタスクは遅延リトライされ、その間も他のウィンドウのスケジューリングは継続する |
| HTTP/WebSocket だけを使える？ | はい。`Server` に `http://` または `https://` のアドレスを設定すると、クライアントは独立した AntServer なしで HTTP REST + WebSocket 通知を自動的に使用する。`tcp://` アドレスでは RPC 互換チャネルを維持する |
| スクリプトのリスクを抑えるには？ | 使用しない CSharpHandler を無効化するか、最小権限の構成で別プロセスに分離する |

</details>

<details>
<summary><b>v4 アップグレードの進捗</b> (5)</summary>

| 項目 | 状態 |
| --- | --- |
| HTTP アクセス | 完了：AntWeb がスケジューリングサービスを提供し、AntServer は不要。WebSocket ダウンストリーム通知は HTTP チャネルに同梱 |
| 強化された定期スケジューリング | 完了：Cron 式に対応し、固定の Start+Step ステップを段階的に置き換え |
| 事前生成タスク | 計画中：時刻どおりに実行（精度向上、評価予定） |
| アクティブタスクの遅延 | 完了：実行中に遅延を要求でき、失敗としてカウントしない |
| より多くのスケジューリングモード | 計画中：通常の AntAgent。SQL スケジューリング / C# スケジューリングを取り込み、抽出モードとプッシュモードを順次追加 |

</details>

<details>
<summary><b>v4 以降のロードマップ</b> (4)</summary>

| 項目 | 説明 |
| --- | --- |
| アクティブタスク遅延 API | 実行中に遅延を評価し、エラーとしてカウントせず後で実行 |
| プラグイン可能なアラートチャネル | メール / Webhook / WeCom などのチャネル |
| 監視メトリクスのエクスポート | Prometheus / OpenTelemetry 向けの多次元エクスポート |
| オプションの DAG レイヤー | コアが安定した後の DAG / 依存関係オーケストレーション |

</details>

### アーキテクチャ図

コンポーネントトポロジー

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

ジョブアプリケーション（IJob を実装）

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

スケジューリングセンターの主従アーキテクチャ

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

## ドキュメント

| ドキュメント | 説明 |
| --- | --- |
| [要件定義](Doc/需求文档.md) | ビジョン、中核目標、7 つの主要モジュールの機能要件、および先送り項目一覧 |
| [機能一覧](Doc/功能清单.md) | 85 機能の実装／テスト／コメントの 3 次元ステータス追跡（必須の分割チェックを含む） |
| [アーキテクチャ](Doc/架构设计.md) | レイヤードアーキテクチャ、コアコンポーネントの責務、主要プロセスのシーケンス図、設計判断 |
| [HTTP と WebSocket のデプロイ](Doc/HTTP与WebSocket部署.md) | ゲートウェイ構成、Redis ブロードキャスト、移行手順、トラブルシューティングチェックリスト |
| [コアコンポーネントのベンチマーク](Doc/Benchmark/核心组件性能测试.md) | 時刻表現、テンプレート置換、SQL フラグメント解析のベンチマークデータとチューニングの指針 |

- チュートリアル： [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- ライブデモ： [http://ant.newlifex.com](http://ant.newlifex.com/)
- 多言語 README のルール： [Doc/多语言本地化.md](Doc/多语言本地化.md)

## 貢献

### ビルドとテスト

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI： `.github/workflows/test.yml` がビルド、テスト実行、ローカライズと README の言語切り替えをチェック
- README チェック： `pwsh -File sync-readme-languages.ps1 -Check`、`pwsh -File sync-readme-package.ps1 -Check` と `pwsh -File check-readme-structure.ps1`
- ベンチマーク： `Benchmark/AntJob.Benchmarks`（BenchmarkDotNet）

### リポジトリ構成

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

### リリース

`v` で始まるタグ（例：`v5.0.2026.1024`）をプッシュすると `.github/workflows/publish.yml` が起動します。ワークフローは `AntJob`、`AntJob.Extensions`、`AntJob.Web` をパッケージ化して NuGet.org と GitHub Packages へ公開し、対応する `ChangeLog.md` のセクションからノートを取得した GitHub Release を作成します（アセットには nupkg と snupkg が含まれます）。手動実行ではパッケージの公開のみを行い、Release は作成しません。master 上で `AntJob/` または `AntJob.Extensions/` を変更するコミットは、`publish-beta.yml` によってベータパッケージも生成します。

### フィードバック

- 提出前に `dotnet build` と関連テストが通ることを確認し、リポジトリのコードスタイルに従ってください。
- バグや提案は [Issue](https://github.com/NewLifeX/AntJob/issues) で報告してください。Star と PR を歓迎します。

## エコシステムマップ

NewLife エコシステムは依存関係に基づいて階層化され、各プロジェクトは独立したバージョン管理とリリースを行います。以下のマップはすべての NewLife リポジトリで逐語的に同一であり、各プロジェクトはコードリポジトリと対応する NuGet パッケージにリンクしています。

| プロジェクト | 概要 | ダウンロード数 |
| --- | --- | --- |
| **基盤** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife エコシステムの基盤となるコアライブラリ：ログ、構成、キャッシュ、ネットワーク、シリアライズ、スケジューリング、APM トレーシングを統一的に提供し、高性能と低アロケーションを両立します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 高性能 .NET データミドルウェア：多層キャッシュ、自動シャーディング、型付きクエリにより単一テーブルで数百億件級のデータを支え、数十種類のデータベースに対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 高性能 .NET ネットワーク通信ライブラリ：TCP/UDP と SRMP プロトコルに対応し、単一マシンで 177 万 pps、400 万の長接続を実測しました。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 統一された .NET リモート通信フレームワーク：SRMP、HTTP、WebSocket 上で RPC、ストリーミング配信、デバイスへのコマンド送信、自動更新を提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 長時間稼働する .NET アプリケーション向けのクロスプラットフォームサービスフレームワーク：プログラムをシステムサービスとしてインストールし、起動・停止、監視、再起動、自動復旧を統一的に提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife プロジェクト向けの dotnet new テンプレート集：管理画面、Web API、データレイヤー、バックグラウンドタスク、システムデーモン、ネットワークサービスを網羅します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **データとメッセージング** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | 高性能 .NET Redis クライアント：マイクロ秒級の遅延を実現し、接続プールとメッセージキューを内蔵。Alibaba Cloud、Tencent Cloud、Huawei Cloud の Redis にも対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 純マネージド .NET RocketMQ クライアント：Remoting と gRPC の両プロトコルに対応し、サードパーティ依存はゼロ。Apache RocketMQ と複数のクラウドメッセージキューに適合します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | サードパーティ依存ゼロの MQTT プロトコル実装：1 つのパッケージでクライアントと Broker を提供し、3.1 から 5.0 までをカバー。クラスタリング、ブリッジ、ルールエンジンを内蔵します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | 純 C# 製ハイブリッドデータベース：組み込みとネットワークの 2 モードで動作し、1 つのエンジンに関係型、時系列、メッセージキュー、キーバリューストアを統合。フォルダーをコピーするだけでバックアップと移行ができます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 純 C# かつサードパーティ依存ゼロの MySQL ADO.NET ドライバー：パイプライン化された一括書き込みとエンドツーエンドの非同期処理でスループットを高め、XCode と EF に対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 純 C# 製 TDengine ADO.NET ドライバー：アドレスに応じて REST、WebSocket、ネイティブ RPC を自動選択し、前の 2 つはローカルの動的ライブラリが不要です。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 純 C# かつサードパーティ依存ゼロの ADO.NET ドライバー：1 つのパッケージで PrestoDB と Trino に対応し、XCode を優先的にサポート。読み取り専用の EF Core/EF6 も利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web と分散** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | .NET 向けの管理画面を高速開発するための基盤：エンティティを定義するだけで、ユーザー権限と標準 API を備えた管理画面が得られます。SSO、OAuth サーバー、マルチテナント機能を内蔵します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Cube の Vue 3 + Element Plus フロントエンドスキン：バックエンドでコントローラーとフィールドのメタデータを定義すると、すぐに使える CRUD 画面が得られ、部分的な上書きとマイクロフロントエンドへの組み込みに対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube の React 19 + Ant Design 6 フロントエンドスキン：バックエンドのフィールドメタデータに従って一覧とフォームを生成し、NewLife.Cube と組み合わせてパッケージを参照するだけで完全な管理画面が得られます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 分散アプリケーションの登録・検出、構成、監視、リリース、ゲートウェイを 1 つのプラットフォームに集約。アプリケーションは 2 行のコードを追加し、ノードにはエージェントを 1 つインストールするだけで接続できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 純 .NET 製の分散タスクスケジューリングとリアルタイムデータ計算プラットフォーム：大きなタスクを並列シャードに分割し、失敗時は自動リトライ。ビジネス側は Handler を 1 つ書くだけです。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI・UI・ビジョン** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | .NET 向けのオープンソース AI 基盤ライブラリ：統一された IChatClient インターフェイスで 47 社のモデルサービスプロバイダーに接続し、関数呼び出し、MCP、マルチモーダル、マルチエージェント機能を提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | NewLife.AI をベースにしたオープンソースの標準 Web チャットシステム兼 AI ゲートウェイ：マルチモデル対話、スキル、使用量管理を提供し、単独でデプロイするか ASP.NET Core に組み込めます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 純マネージド .NET 画像基盤ライブラリ：OS のグラフィックスコンポーネントなしで多形式のエンコード・デコード、ピクセル処理、2D レンダリングを実行でき、NativeAOT にも対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | 産業用 HMI、監視パネル、中国の国産 IT 環境でのオフィス業務向けのクロスプラットフォーム UI フレームワーク：純マネージドで UI ツリー、レイアウト、スタイル、入力ルーティングを提供し、ネイティブブリッジを優先して自前描画をフォールバックとします。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | .NET 向けの画像理解ライブラリ：ピクセルを、検索・判断に使えるテキスト、バーコード、検出対象、顔の結果に変換し、認識エンジンは差し替え可能です。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET 向けの表形式・ストリームデータ機械学習ライブラリ：データ取得、学習、保存、推論の 4 ステップで業務テーブルをデプロイ可能なモデルに変え、ONNX を通じて外部の学習成果を再利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **産業と IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT 標準ライブラリ：統一されたドライバーインターフェイス、物モデル、トランスポート契約を定義し、IoT プラットフォームとハードウェアドライバーを分離。シリアルポート、TCP、HTTP などの汎用ドライバーも提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 産業現場向けの Modbus プロトコルライブラリ：マスターとスレーブの両方を備え、19 個のファンクションコードと TCP/UDP/RTU/ASCII 伝送をカバー。連続アドレスをまとめて一括収集できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | シーメンス S7 プロトコルライブラリ：S7-200 から S7-1500 などのシリーズに純マネージドでアクセスし、DB と入出力エリアの読み書き、PLC シミュレーターの内蔵に対応。IoT 標準ドライバーとしても利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | オムロン PLC プロトコルライブラリ：FINS/TCP、FINS/UDP、HostLink で Ethernet 接続機種とシリアル接続機種をカバーし、サードパーティ依存ゼロでメモリエリアの読み書きとデバイス監視を実現します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 三菱 PLC 通信ライブラリ：シリアル FxLinks と MC、SLMP の Ethernet フレームで FX、Q、iQ-R などのシリーズをカバーし、純マネージドで商用ライセンスライブラリに依存しません。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | シュナイダー PLC 通信ドライバー：Modbus TCP をベースに %MW、%M、%I、%QW などのネイティブアドレスを解釈し、タグベースの読み書きと自動型変換でプロトコルの詳細を隠蔽します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA と OPC DA のプロトコルドライバー：2 種類の OPC サーバーを IoT ポイントの読み書きインターフェイスに統一し、品質コードとタイムスタンプ付きの結果を返します。プロセス制御と製造業のデータ収集向けです。 | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP ビルディングオートメーションプロトコルスタック：純マネージドでデバイス検出、プロパティの読み書き、COV 変更購読、アラーム処理を実装し、クライアントとサーバーの両方を備え、IoT プラットフォームのドライバーとして利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN のネットワークサーバーとアプリケーションサーバーのフルスタック：純 C# 実装で、Semtech ゲートウェイに接続し、OTAA/ABP によるネットワーク参加、Class A/C のダウンリンクスケジューリング、データの永続化を行います。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 軽量な IoT プラットフォーム兼エッジゲートウェイ：サウスバウンドでは NewLife.IoT ドライバーでデバイスデータを収集し、ノースバウンドでは HTTP/MQTT で報告と制御コマンドの送信を行います。独自プラットフォームのスキャフォールドとしても使えます。 | — |
| **車載テレマティクス** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 の車両位置情報と監視をエンドツーエンドで扱うライブラリ：2011/2013/2019 の 3 バージョンと 70 以上のメッセージボディに対応し、TCP ゲートウェイ、Web 管理、メッセージ消費サービスを付属します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 プラットフォーム間相互接続プロトコル：上位・下位の運輸监管部门プラットフォーム向けのクライアントとサーバーを提供し、リンク暗号化に対応。2011/2013/2019 の 3 バージョンの業務メッセージをカバーします。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 車載ビデオプロトコル：RTP を解析して FLV/fMP4 にリマックスし、TCP/UDP 接続、HTTP/WebSocket ライブ配信、録画再生を提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **ドメインコンポーネント** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | .NET 向けのオープンソースオフィス文書ライブラリ：外部依存ゼロで Excel、Word、PPT、PDF などの形式を統一的に読み書きし、AI 編集向けに構造スナップショットとアンカーパッチを提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | .NET 向けのクロスプラットフォーム音声処理ライブラリ：純マネージド実装を優先してコーデック、DSP、音声前処理、コンテナの読み書きを実現し、信号チェーンを自由に組み合わせられます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | IoT 監視とリアルタイムストリーミング向けの .NET ビデオライブラリ：フレーム単位の API でコーデック、コンテナ、ストリーム配信を構成し、ONVIF や GB/T 28181 などの映像シーンをカバーします。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 1 つの IMap インターフェイスで百度地図、高徳地図、テンセント地図、天地図などの地理サービスを統合。座標相互変換とマルチ Key のサーキットブレーカーを内蔵し、ベンダーを切り替えてもコードを変更する必要はありません。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | サーバー向けの IPv4 ジオロケーションデータベース：オフラインではメモリマップ上の二分検索でテーブル全体の読み込みを回避し、オンライン検索は任意でキャッシュ付き。データファイルは自動更新されます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 勤怠、シフト管理、課金向けのオフライン中国祝日ライブラリ：例年の休日と振替休日を内蔵し、将来の年も算出可能。旧暦と二十四節気も付属します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ツールと製品** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 開発者と運用担当者向けのクロスプラットフォーム・オフラインツールボックス：コード生成、ネットワークと産業機器のデバッグ、暗号化・復号、正規表現、テキスト処理などの一般的な機能を統合します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit テストの実行順序を制御するライブラリ：ソースの順序での実行に対応し、TestOrder 属性で優先度を指定して、依存関係のあるテストケースを意図どおりに実行できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | プロキシサーバーホスト：1 つのプロセスで NAT ポート転送、HTTP フォワードプロキシとリバースプロキシを同時にホストし、システムサービスとしてインストール可能。構成のホットリロードと NativeAOT に対応します。 | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | すぐに使えるセルフホスト型 Git プラットフォーム：パブリックとプライベートのリポジトリ、チームと個人の 2 段階の権限に対応し、コード閲覧、Blame レビュー、操作監査を内蔵します。 | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 低バージョンのホストから起動できる .NET ランタイムインストーラー：OS に応じて LTS/STS バージョンを自動選択してサイレントインストールし、古い Windows と Linux にも対応します。 | — |

> バッジは各プロジェクトの主要な NuGet パッケージを示します。OPC は UA と DA の 2 パッケージを並べて表示しています。その他のテーマパッケージ、拡張パッケージ、サテライトパッケージは各 NuGet ページを参照してください。表に掲載していないその他のコンポーネント（Office 拡張、各種プロトコルドライバー、スキンなど）は [NewLifeX 組織](https://github.com/NewLifeX) と [newlifex.com](https://newlifex.com) をご覧ください。

## 新生命開発チーム

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

新生命チーム（NewLife）は 2002 年に設立され、20 年以上にわたり .NET、IoT、AI の技術エコシステムに注力してきました。100 近いオープンソースプロジェクトを主導し（エコシステムマップには 48 の主要プロジェクトを収録）、「学問に先後なし、達する者が師である」を信条としています。

オープンソースプロジェクトは、電力、物流・宅配、医療・健康、自動車エレクトロニクス、産業制御、教育、越境 EC、企業管理、インターネット、ビッグデータ、中国の IT 国産化（信創）などの業界に広がり、これらの業界にソフトウェアとハードウェアを一体化したソリューションを提供しています。

オープンソースコンポーネントは NuGet で累計 <!--nuget-total:start-->6.97M<!--nuget-total:end--> 回ダウンロードされています（エコシステム全体、2026-12 時点）。

ウェブサイト：https://newlifex.com · オープンソース組織：https://github.com/NewLifeX · NuGet：https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat 公式アカウント：智能大石头（スキャンしてフォロー）</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## ライセンス

本プロジェクトは [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) ライセンスで提供されています © 2002-2026 NewLife Team。自由に使用、変更、再配布できます。

> このプロジェクトがお役に立ったら、Star を付ける、チーム内で共有する、Issue/PR で改善提案を送るなどしていただけると幸いです。
