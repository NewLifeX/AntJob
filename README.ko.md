# NewLife.AntJob - Ant 스케줄링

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->


**AntJob**은 순수 .NET으로 구현한 분산 작업 및 실시간 데이터 스케줄링 플랫폼입니다. 대형 작업을 시간/데이터 슬라이스로 분할해 탄력적인 워커 노드에 분배하고, 실패 시 재시도하며 재실행(백필)로 보완하고, 웹 콘솔에서 실시간으로 모니터링합니다.

오픈소스: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
튜토리얼: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
라이브 데모(호스팅 환경): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**목차**: [빠른 시작](#빠른-시작) · [주요 기능](#주요-기능) · [생태계 지도](#생태계-지도) · [문서](#문서) · [기여하기](#기여하기) · [뉴라이프 개발팀](#뉴라이프-개발팀) · [라이선스](#라이선스)

## 빠른 시작

### 설치

```bash
dotnet add package NewLife.AntJob
```

### 템플릿(권장)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### 최소 예제

다음 소스 코드는 [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent)에 있습니다. .NET Core 3.1+ 프로젝트를 만들고 NuGet에서 AntJob을 참조한 뒤, Scheduler를 인스턴스화하고 네트워크 공급자를 구성합니다.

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

첫 번째 예약 작업 핸들러를 추가합니다:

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

작업 핸들러는 `Handler`를 상속하고 `Execute`를 재정의해 비즈니스 로직을 구현해야 합니다. 생성자에서 설정한 Time과 Step은 최초 등록에만 사용되며, 이후 변경은 콘솔에서 수행합니다.

또는 비동기 예약 작업 핸들러를 사용할 수 있습니다:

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

### 실행

최초 실행 시 `AntSetting` 구성에 따라 `tcp://127.0.0.1:9999`와 `tcp://ant.newlifex.com:9999`(액티브/스탠바이)에 자동으로 연결을 시도합니다. `Server`에 `http(s)://` 주소를 설정하면 자동으로 HTTP 채널로 전환하고 WebSocket으로 하향 알림을 수신합니다.

로그 예시:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### 웹 콘솔과 재설정

AntJob.Web(IIS / Kestrel / Docker)을 배포한 뒤 클라이언트의 Server 설정을 해당 서비스 주소로 변경합니다. 별도의 AntServer는 필요하지 않습니다:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

클라이언트는 로그인 후 HTTP 하트비트를 통해 장기 연결인 `/AntJob/Notify` WebSocket을 수립해 작업 변경과 메시지 도착 알림을 수신하며, WebSocket을 사용할 수 없을 때는 폴링 주기로 계속 동작합니다. 콘솔에서 작업을 활성화하면 스케줄링 센터가 시점 기준으로 작업을 분할해 배분하며, 작업 상세 조회, 오류 재시도, 작업 일괄 재설정으로 이력을 재계산할 수 있습니다. Agent를 여러 개 실행해 확장할 수 있고, 특정 작업은 정확히 하나의 노드만 실행하며 실패는 정책에 따라 재시도됩니다.

### 로컬 파일 스케줄링만 사용

`NetworkJobProvider`를 구성하지 않으면 기본 로컬 Provider가 사용되며, 단일 머신에서의 오프라인 디버깅에 적합합니다.

### Docker(예시)

> 아직 공식 이미지는 제공되지 않습니다. 조직 내부에서 직접 패키징할 수 있습니다:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### 배포 토폴로지

| 토폴로지 | 설명 |
| --- | --- |
| 단일 인스턴스 | 개발 및 테스트를 위해 Web + Server + JobApp을 한 머신에 배포 |
| 이중 센터 고가용성 | 쉼표로 구분한 두 개의 스케줄링 센터 주소(액티브/스탠바이)로, 클라이언트가 자동으로 장애 조치 |
| 다중 실행 클러스터 | 업무나 부하에 따라 그룹화된 여러 실행 노드가 하나의 스케줄링 센터에 연결 |
| 하이브리드 | 운영 환경은 이중 센터 + 다중 실행 노드, 테스트/스테이징은 별도 클러스터 |

## 주요 기능

AntJob은 ‘개미 이사’ 발상으로 대형 작업을 병렬 실행 가능한 작은 조각으로 나눕니다. 이 아이디어는 2008년 금융 위기 당시 상하이 루자쭈이에서 금융 기관의 저비용·고효율 데이터 분석에 대한 절박한 수요에 대응해 탄생했습니다. 비교 대상 시스템으로는 XxlJob, Quartz, Hangfire, Airflow(일부 시나리오)와 자체 구축한 예약 스크립트 클러스터가 있으며, AntJob은 ‘데이터/시간 슬라이싱 + 재시도 + 통합 다중 모드’와 기업의 기존 .NET 생태계에 대한 비침투적 통합을 강조합니다. 이는 조 단위 스케줄링과 수백억 건의 데이터 정리 기록으로 검증되었습니다.

<details>
<summary><b>대표 사용 사례</b> (4)</summary>

| 시나리오 | AntJob이 적합한 이유 |
| --- | --- |
| 대규모 로그 / 주문 / 거래 / 장치 데이터 | 끊임없이 늘어나는 데이터 집합에 대한 지속적 추출과 실시간 연산 |
| 시간 창 기준 롤링 집계 | 초 / 분 / 시 / 일 / 사용자 정의 Cron 창을 슬라이스 단위로 계산 |
| 데이터 백필과 재계산 | 실시간 창에 영향을 주지 않고 과거 구간을 재설정해 재실행 |
| 고동시성 배치 처리 | 여러 데이터 센터에 걸쳐 탄력적인 노드 수로 분산 |

</details>

<details>
<summary><b>핵심 기능</b> (11)</summary>

| 기능 | 제공 효과 |
| --- | --- |
| 다중 스케줄링 모드 | 시간, 데이터 창, 메시지, Cron, SQL 문, C# 동적 스크립트 |
| 작업 시간/데이터 슬라이싱 | 초 단위까지 분할하며 따라잡기, 백필, 일괄 재설정 지원 |
| 신뢰성 있는 작업 전달 | 실패 시 자동 지연 재시도로 일시적인 의존성 장애를 견딤 |
| 탄력적 클러스터 | 본질적으로 무상태인 실행 노드로 언제든 확장하거나 축소 |
| 통신 프로토콜 | HTTP REST + WebSocket 하향 알림(권장 기본값), NewLife.Remoting TCP RPC 호환 |
| 시각적 모니터링 | 실시간 작업 곡선, 작업 상태, 온라인 노드를 보여주는 웹 콘솔 |
| 작업 패널 | 콘솔에서 파라미터를 동적으로 조정하고 런타임 통계를 확인 |
| 플러그형 공급자 | 네트워크, 파일, 로컬 사용자 정의 소스를 위한 `IJobProvider` 구현 |
| 가벼운 의존성 | 코어가 NewLife 자체 생태계(로깅, 구성, 추적)에 의존해 외부 복잡성을 감소 |
| 크로스 플랫폼 및 멀티 TFM | .NET Framework 4.5부터 .NET 8/9까지 |
| 강력한 이름 서명과 장기 호환성 | 기업 내부 배포와 2차 패키징에 편리 |

</details>

<details>
<summary><b>스케줄링 모드</b> (5)</summary>

| 모드 | 사용 사례, 세분성 및 핵심 필드 |
| --- | --- |
| 시간 / Cron | 초에서 Cron까지의 세분성을 갖는 일반 주기 작업으로 `Job.Time` / `Cron`이 구동하며, Cron 식이 고정 Start+Step 간격을 대체 |
| 데이터(시간 창) | 시간 슬라이스(초에서 임의 창까지) 단위로 신규 데이터를 처리하고 Start / End가 구동하며, 누락된 창은 자동 보충되어 저널 및 로그 테이블의 롤링 계산에 적합 |
| 메시지 | 수동적인 실시간 메시지 기반 모드로, 외부 푸시/큐 메시지의 `Body`가 하나의 작업이 됨 |
| SQL / 데이터 기반 | 데이터 테이블을 스캔해 기본 키/시간 기준으로 분할(배치)하며, 과거 백필이나 대량 마이그레이션에 주로 쓰는 확장 컴포넌트 |
| C# 동적 스크립트 | 소규모 로직을 빠르게 실험하고 핫 업데이트하며, 스크립트는 런타임에 컴파일·실행되고 권한/샌드박스 제약을 받음 |

</details>

<details>
<summary><b>아키텍처와 핵심 모듈</b> (9)</summary>

| 컴포넌트 | 역할 |
| --- | --- |
| AntJob.Server | 스케줄링 센터 서버 로직: Job & Task 메타데이터, 슬라이싱, 할당 및 재시도 정책 |
| AntJob.Web | NewLife.Cube 기반 시각적 관리 플랫폼: 멀티 테넌트 App 격리, 권한, 모니터링 |
| AntJob(라이브러리) | 클라이언트 SDK: Scheduler와 Handler 추상화, 네트워크 통신, 컨텍스트 래퍼 |
| AntJob.Extensions | 확장 스케줄링 유형: SqlMessage, DataHandler, MessageHandler, CSharpHandler 등 |
| Samples | 예제 프로젝트(HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | 핸들러 생명주기와 작업 배분을 관리하는 핵심 스케줄링 엔진 |
| Handler | 비즈니스 모듈의 기본 클래스로, 각 모듈이 `Execute` / `ExecuteAsync`를 구현 |
| IJobProvider | 네트워크, 로컬, 사용자 정의 소스를 지원하는 작업 소스 공급자 |
| JobContext | 하나의 작업에 대한 실행 환경과 상태로, 통계 및 로깅 도우미 포함 |

</details>

<details>
<summary><b>신뢰성과 일관성</b> (6)</summary>

| 보장 | 동작 방식 |
| --- | --- |
| 작업 할당 원자성 | 주어진 작업 ID는 정확히 하나의 노드만 획득 |
| 상태 머신 | Ready -> Processing -> Completed / Error / Cancelled |
| 자동 재시도 | 실패한 작업은 지연 후(기본 1분) 최대 N회(구성 가능) 재시도 |
| 재설정 메커니즘 | 과거 구간을 일괄 재설정해 재계산(백필 / 보정) |
| 멱등성 | 비즈니스 로직은 기본 키/시간 창 기반의 멱등 쓰기를 구현해야 함 |
| 하트비트와 온라인 테이블 | 노드 온라인/오프라인을 실시간 감지해 탄력적 확장 지원 |

</details>

<details>
<summary><b>구성</b> (7)</summary>

| 설정 | 의미 |
| --- | --- |
| `Server` | 스케줄링 센터 주소. `http(s)://`는 HTTP + WebSocket 채널, `tcp://`는 RPC 호환 채널을 사용하며, 예: `https://a.example.com,https://b.example.com` 또는 `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | 애플리케이션 격리 자격 증명으로, 자동 등록되거나 수동으로 배포됨 |
| `Debug` | 더 자세한 로그를 출력하는 디버그 스위치 |
| `UseRegistry` | Stardust 등록 센터를 통해 서비스 주소를 확인할지 여부(기본 true). 게이트웨이를 통해 직접 연결할 때는 false로 설정 |
| `MessageIdlePeriod` | 메시지형 작업의 유휴 요청 주기(초, 기본 15). HTTP 채널의 메시지 알림이 오면 즉시 깨어남 |
| 데이터베이스 | Web/Server 측 연결은 XCode 역공학을 통해 테이블을 자동 생성 |
| Stardust 통합 | Web/Server 측을 위한 선택적 등록 센터, APM 및 구성 센터 기능 |

</details>

<details>
<summary><b>확장 메커니즘</b> (6)</summary>

| 메커니즘 | 사용 방법 |
| --- | --- |
| 사용자 정의 핸들러 | `Handler`를 상속하고 `Execute(JobContext ctx)`를 재정의해 성공 처리 건수를 반환 |
| 사용자 정의 데이터 소스 공급자 | `IJobProvider` 구현(예: Kafka / Redis Stream / REST) |
| 메시지 스케줄링 | `MessageHandler`가 임의의 메시지 본문을 작업으로 변환 |
| SQL / 데이터 기반 | `SqlMessage` + `DataHandler`가 데이터를 스캔하고 분할 |
| 동적 스크립트 | `CSharpHandler`로 스크립트를 통한 빠른 시행착오 가능(운영 환경에서는 권한 제한) |
| 플러그인 패키징 | 강력한 이름 서명과 멀티 TFM 지원으로 핸들러를 별도 어셈블리에 두고 핫 플러그 가능 |

</details>

<details>
<summary><b>성능과 용량 계획</b> (7)</summary>

| 항목 | 가이드 |
| --- | --- |
| 작업당 슬라이스 양 | 데이터베이스 용량에 따라 최대 수백억 건의 작업 이력 |
| 노드당 처리량 | 핸들러 비즈니스 로직에 따라 달라지며, 프레임워크 스케줄링 오버헤드는 최소(메모리 내 스케줄링 제어) |
| GC 부담 | 내부적으로 객체 풀과 캐시를 사용하며 NewLife.Core 최적화를 활용 |
| 슬라이스 세분성 | 적당하게 유지. 너무 잘게 나누면 스케줄링 메타데이터 오버헤드가 증가 |
| 데이터베이스 부담 | 배치 I/O나 캐시를 사용해 데이터베이스 부하를 감소 |
| 대형 계산 창 | 하위 창 루프를 사용하는 데이터 모드를 선호 |
| 검증된 규모 | 펀드 문자 대량 발송, 단일 테이블 60억 행 슬라이스, 일일 택배 주문 1,200만 건, 수백억 건의 데이터 정리 기록, 연간 조 단위 스케줄링 |

</details>

<details>
<summary><b>핵심 개념</b> (5)</summary>

| 개념 | 의미 |
| --- | --- |
| Job | 작업 구성: 시간/단계/Cron/모드/동시성 제한 등 |
| Task | 작업이 인스턴스화된 뒤의 최소 실행 단위로, 시점 또는 구간과 메시지 본문을 가짐 |
| Handler | 비즈니스 로직의 담체로, 생명주기는 Scheduler가 관리 |
| JobContext | 하나의 작업에 대한 실행 컨텍스트로, Task와 통계 및 로깅 도우미 포함 |
| IJobProvider | 작업 소스 공급자(네트워크/로컬/사용자 정의) |

</details>

<details>
<summary><b>다른 스케줄러와의 비교</b> (4)</summary>

| 시스템 | AntJob과의 차이 |
| --- | --- |
| Quartz.NET | 순수 스케줄링/Cron 라이브러리로, AntJob은 데이터/메시지 슬라이싱, 재계산, 간단한 클러스터 샤딩을 추가 |
| Hangfire | 영속 백그라운드 작업으로, AntJob은 일회성 작업 큐가 아니라 연속적인 시간/데이터 슬라이싱에 집중 |
| XXL-JOB | Java 생태계로, AntJob은 .NET 네이티브이며 통합된 다중 모드와 동적 스크립팅 제공 |
| Airflow | DAG 오케스트레이션으로, AntJob은 더 가볍고 고빈도 창 처리에 집중하며 Airflow를 보완할 수 있음 |

</details>

<details>
<summary><b>자주 묻는 질문(FAQ)</b> (5)</summary>

| 질문 | 답변 |
| --- | --- |
| 등록 후 작업이 기본적으로 중지 상태인 이유는 무엇인가요? | 파라미터를 구성하기 전에 대량으로 시작되는 것을 막기 위해서이며, 웹 콘솔에서 수동으로 활성화합니다 |
| 한 달치 데이터를 다시 계산하려면 어떻게 하나요? | 작업 패널에서 시작 시간을 변경하거나, 지정한 시간 범위를 재설정하거나, 작업을 일괄 선택해 재설정합니다 |
| 실패한 작업이 이후 작업을 막나요? | 아니요. 실패한 작업은 지연 재시도되는 동안 다른 창은 계속 스케줄링됩니다 |
| HTTP/WebSocket만 사용할 수 있나요? | 가능합니다. `Server`를 `http://` 또는 `https://` 주소로 설정하면 클라이언트가 별도의 AntServer 없이 HTTP REST + WebSocket 알림을 자동으로 사용하며, `tcp://` 주소는 RPC 호환 채널을 유지합니다 |
| 스크립트 위험을 제한하려면 어떻게 하나요? | 사용하지 않는 CSharpHandler를 비활성화하거나, 최소 권한 구성으로 별도 프로세스에 격리합니다 |

</details>

<details>
<summary><b>v4 업그레이드 진행 상황</b> (5)</summary>

| 항목 | 상태 |
| --- | --- |
| HTTP 접속 | 완료: AntWeb이 스케줄링 서비스를 제공하므로 AntServer가 필요 없고, WebSocket 하향 알림이 HTTP 채널에 포함됨 |
| 강화된 예약 스케줄링 | 완료: Cron 식을 지원하며 고정 Start+Step 방식을 점진적으로 대체 |
| 사전 생성 작업 | 계획: 정시에 정확히 실행(정확도 향상, 검토 예정) |
| 활성 작업 지연 | 완료: 실행 중 지연을 요청하고 실패로 계산하지 않음 |
| 더 많은 스케줄링 모드 | 계획: 정기 AntAgent, SQL 스케줄링/C# 스케줄링 통합, 이후 추출 및 푸시 모드 추가 |

</details>

<details>
<summary><b>v4 이후 로드맵</b> (4)</summary>

| 항목 | 설명 |
| --- | --- |
| 활성 작업 지연 API | 실행 중 지연을 평가해 오류로 계산하지 않고 나중에 실행 |
| 플러그형 알림 채널 | 이메일 / Webhook / 위챗 워크 등 채널 |
| 모니터링 지표 내보내기 | Prometheus / OpenTelemetry용 다차원 내보내기 |
| 선택적 DAG 계층 | 코어가 안정화된 이후의 DAG / 의존성 오케스트레이션 |

</details>

### 아키텍처 다이어그램

컴포넌트 토폴로지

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

작업 애플리케이션(IJob 구현)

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

스케줄링 센터 마스터/슬레이브 아키텍처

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

## 문서

| 문서 | 설명 |
| --- | --- |
| [요구사항](Doc/需求文档.md) | 비전, 핵심 목표, 7대 모듈의 기능 요구사항 및 보류 목록 |
| [기능 목록](Doc/功能清单.md) | 85개 기능의 구현/테스트/주석 3차원 상태 추적(필수 분할 점검 포함) |
| [아키텍처](Doc/架构设计.md) | 계층 아키텍처, 핵심 컴포넌트 책임, 주요 프로세스 시퀀스 다이어그램, 설계 결정 |
| [HTTP 및 WebSocket 배포](Doc/HTTP与WebSocket部署.md) | 게이트웨이 구성, Redis 브로드캐스트, 마이그레이션 단계 및 문제 해결 체크리스트 |
| [핵심 컴포넌트 벤치마크](Doc/Benchmark/核心组件性能测试.md) | 시간 표현식, 템플릿 치환, SQL 조각 파싱의 벤치마크 데이터와 튜닝 조언 |

- 튜토리얼: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- 라이브 데모: [http://ant.newlifex.com](http://ant.newlifex.com/)
- 다국어 README 규칙: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## 기여하기

### 빌드 및 테스트

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml`에서 빌드와 테스트를 실행하고 현지화 및 README 언어 전환기를 검사
- README 검사: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` 및 `pwsh -File check-readme-structure.ps1`
- 벤치마크: `Benchmark/AntJob.Benchmarks`(BenchmarkDotNet)

### 저장소 구조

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

### 릴리스

`v`로 시작하는 태그(예: `v5.0.2026.1024`)를 푸시하면 `.github/workflows/publish.yml`이 실행됩니다. 이 워크플로는 `AntJob`, `AntJob.Extensions`, `AntJob.Web`을 패키징해 NuGet.org와 GitHub Packages에 게시하고, 해당 `ChangeLog.md` 섹션을 릴리스 노트로 사용하는 GitHub Release를 만듭니다(자산에는 nupkg와 snupkg가 포함됨). 수동 실행은 패키지만 게시하며 Release는 만들지 않습니다. master에서 `AntJob/` 또는 `AntJob.Extensions/`를 수정한 커밋은 `publish-beta.yml`을 통해 베타 패키지도 생성합니다.

### 피드백

- 제출 전에 `dotnet build`와 관련 테스트가 통과하는지 확인하고, 저장소 코드 스타일을 따르세요.
- 버그와 제안은 [Issue](https://github.com/NewLifeX/AntJob/issues)로 알려 주세요. Star와 PR을 환영합니다.

## 생태계 지도

NewLife 생태계는 의존 관계에 따라 계층이 나뉘며, 각 프로젝트는 버전과 릴리스를 독립적으로 관리합니다. 아래 지도는 모든 NewLife 저장소에서 글자까지 동일하게 유지되며, 각 프로젝트는 코드 저장소와 해당 NuGet 패키지로 연결됩니다.

| 프로젝트 | 한 줄 소개 | 다운로드 |
| --- | --- | --- |
| **기반 계층** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife 생태계의 기반 핵심 라이브러리: 로깅, 구성, 캐시, 네트워크, 직렬화, 예약 스케줄링과 APM 추적을 한데 모아 제공하며, 높은 성능과 적은 메모리 할당을 함께 지향합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 고성능 .NET 데이터 미들웨어: 다단계 캐시, 자동 테이블·데이터베이스 분할과 강력한 형식의 쿼리로 수백억 건 규모의 단일 테이블을 뒷받침하며 수십 종의 데이터베이스와 호환됩니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 고성능 .NET 네트워크 통신 라이브러리로 TCP/UDP와 SRMP 프로토콜을 지원하며, 단일 장비에서 177만 pps와 400만 개의 장기 연결을 실측했습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 통합 .NET 원격 통신 프레임워크: SRMP, HTTP와 WebSocket을 기반으로 RPC, 스트리밍 푸시, 장치 명령 전달과 자동 업데이트를 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 장시간 실행되는 .NET 애플리케이션을 위한 크로스 플랫폼 서비스 프레임워크: 프로그램을 시스템 서비스로 설치하고 시작·중지, 모니터링, 재시작과 자가 복구를 통합적으로 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife 프로젝트용 dotnet new 템플릿 모음: 관리 백오피스, WebApi, 데이터 계층, 백그라운드 작업, 시스템 데몬과 네트워크 서비스를 아우릅니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **데이터 저장 및 메시징** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | 고성능 .NET Redis 클라이언트: 마이크로초 수준의 지연 시간이 특징이며, 연결 풀과 메시지 큐를 내장하고 알리바바 클라우드, 텐센트 클라우드와 화웨이 클라우드 Redis에 맞춰 동작합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 순수 관리형 .NET RocketMQ 클라이언트: Remoting과 gRPC 두 프로토콜을 모두 지원하며 서드파티 의존성이 없고, Apache RocketMQ와 여러 클라우드 메시지 큐에 맞춰 동작합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | 서드파티 의존성이 없는 MQTT 프로토콜 구현: 하나의 패키지에서 클라이언트와 브로커를 모두 제공하고 3.1부터 5.0까지 지원하며, 클러스터링, 브리징과 규칙 엔진을 내장했습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | 순수 C# 하이브리드 데이터베이스: 임베디드와 네트워크 두 모드로 실행되며, 하나의 엔진이 관계형, 시계열, 메시지 큐와 키-값 저장소를 아우릅니다. 폴더만 복사하면 백업과 마이그레이션이 끝납니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 순수 C#으로 구현한 서드파티 의존성 없는 MySQL ADO.NET 드라이버: 파이프라인 방식의 일괄 쓰기와 전 구간 비동기 처리로 처리량을 높이며 XCode와 EF를 지원합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 순수 C# TDengine ADO.NET 드라이버: 주소에 따라 REST, WebSocket 또는 네이티브 RPC를 자동으로 선택하며, 앞의 두 방식은 로컬 동적 라이브러리가 필요 없습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 순수 C#으로 구현한 서드파티 의존성 없는 ADO.NET 드라이버: 하나의 패키지로 PrestoDB와 Trino를 모두 지원하고 XCode 호환을 우선하며, 읽기 전용 EF Core/EF6도 지원합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web 및 분산** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | .NET 백오피스를 빠르게 구축하기 위한 인프라: 엔터티를 정의하면 사용자 권한과 표준 API를 갖춘 관리 백오피스가 완성되며, SSO, OAuth 서버와 멀티테넌트 기능을 내장했습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Cube용 Vue 3 + Element Plus 프런트엔드 스킨: 백엔드에서 컨트롤러와 필드 메타데이터를 정의하면 바로 사용할 수 있는 CRUD 페이지가 완성되며, 부분 재정의와 마이크로 프런트엔드 조립을 지원합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube용 React 19 + Ant Design 6 프런트엔드 스킨: 백엔드 필드 메타데이터에 따라 목록과 폼을 생성하며, NewLife.Cube와 함께 패키지를 추가하기만 하면 완전한 관리 백오피스를 사용할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 분산 애플리케이션의 서비스 등록·검색, 구성, 모니터링, 배포와 게이트웨이를 하나의 플랫폼에 모았습니다. 애플리케이션에는 코드 두 줄만 추가하고 노드에는 에이전트 하나만 설치하면 바로 연동됩니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 순수 .NET 기반 분산 작업 스케줄링 및 실시간 데이터 컴퓨팅 플랫폼: 큰 작업을 병렬 샤드로 나누고 실패 시 자동으로 재시도하며, 비즈니스 로직은 핸들러 하나만 작성하면 됩니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, UI 및 비전** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | .NET용 오픈소스 AI 기반 라이브러리: 통합 IChatClient 인터페이스로 47개 모델 서비스 제공업체에 연결하며, 함수 호출, MCP, 멀티모달과 멀티 에이전트 기능을 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | NewLife.AI 기반의 오픈소스 표준 웹 대화 시스템과 AI 게이트웨이: 멀티모델 대화, 스킬과 사용량 관리를 제공하며, 독립적으로 배포하거나 ASP.NET Core에 포함할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 순수 관리형 .NET 이미징 기반 라이브러리: 시스템 그래픽 구성 요소 없이도 여러 형식의 인코딩·디코딩, 픽셀 처리와 2D 렌더링을 수행하며 NativeAOT를 지원합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | 산업 제어 HMI, 모니터링 대시보드와 중국 정보기술 자립화 사무 환경을 위한 크로스 플랫폼 UI 프레임워크: 순수 관리형으로 UI 트리, 레이아웃, 스타일과 입력 라우팅을 제공하며, 네이티브 브리지를 우선하고 자체 렌더링을 대안으로 사용합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | .NET용 시각 이해 라이브러리: 픽셀을 검색과 의사 결정에 활용할 수 있는 텍스트, 바코드, 객체와 얼굴 결과로 변환하며, 인식 엔진을 교체할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | 테이블과 스트리밍 데이터를 위한 .NET 머신러닝 라이브러리: 데이터 가져오기, 학습, 저장, 예측의 네 단계로 업무 테이블을 배포 가능한 모델로 바꾸며, ONNX를 통해 외부에서 학습한 결과를 재사용할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **산업 및 IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | 사물인터넷 표준 라이브러리: 통합 드라이버 인터페이스, 사물 모델과 전송 계약을 정의하여 IoT 플랫폼과 하드웨어 드라이버를 분리하고, 시리얼 포트, TCP, HTTP 등 범용 드라이버를 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 산업 현장용 Modbus 프로토콜 라이브러리: 마스터와 슬레이브를 모두 지원하고 19개 기능 코드와 TCP/UDP/RTU/ASCII 전송을 아우르며, 연속 주소를 묶어 일괄 수집할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | 지멘스 S7 프로토콜 라이브러리: 순수 관리형으로 S7-200부터 S7-1500까지의 시리즈에 접속하고 DB와 입출력 영역 읽기·쓰기를 지원하며, PLC 시뮬레이터를 내장하고 IoT 표준 드라이버로도 사용할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | 오므론 PLC 프로토콜 라이브러리: FINS/TCP, FINS/UDP와 HostLink로 이더넷 및 시리얼 포트 모델을 지원하며, 서드파티 의존성 없이 메모리 영역 읽기·쓰기와 장치 모니터링을 구현합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 미쓰비시 PLC 통신 라이브러리: 시리얼 FxLinks와 MC, SLMP 이더넷 프레임으로 FX, Q, iQ-R 등 시리즈를 지원하며, 순수 관리형으로 상용 라이선스 라이브러리 없이 동작합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | 슈나이더 PLC 통신 드라이버: Modbus TCP를 기반으로 %MW, %M, %I, %QW 같은 네이티브 주소를 해석하며, 태그 기반 읽기·쓰기와 자동 형 변환으로 프로토콜 세부 사항을 숨깁니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA와 OPC DA 프로토콜 드라이버: 두 종류의 OPC 서버를 IoT 포인트 읽기·쓰기 인터페이스로 통일하고 품질 코드와 타임스탬프가 담긴 결과를 반환하여, 공정 제어와 제조업 데이터 수집에 활용됩니다. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP 빌딩 자동화 프로토콜 스택: 순수 관리형으로 장치 검색, 속성 읽기·쓰기, COV 변경 구독과 알람 처리를 구현하며, 클라이언트와 서버를 모두 갖추고 IoT 플랫폼 드라이버로 사용할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN 네트워크 및 애플리케이션 서버 풀스택: 순수 C#으로 구현하여 Semtech 게이트웨이에 연결하고 OTAA/ABP 네트워크 가입, Class A/C 다운링크 스케줄링과 데이터 영속화를 처리합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 경량 IoT 플랫폼과 에지 게이트웨이: 사우스바운드는 NewLife.IoT 드라이버로 장치 데이터를 수집하고, 노스바운드는 HTTP/MQTT로 데이터를 보고하고 제어 명령을 내려보냅니다. 사용자 지정 플랫폼의 스캐폴드로 활용할 수 있습니다. | — |
| **차량 텔레매틱스** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 차량 위치 추적과 모니터링 전 과정: 2011/2013/2019 세 버전 프로토콜과 70개 이상의 메시지 본문을 지원하며, TCP 게이트웨이, 웹 관리와 데이터 소비 서비스를 함께 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 교통부 표준 플랫폼 간 연동 프로토콜: 상위·하위 운송 감독 플랫폼을 위한 클라이언트와 서버를 제공하고 링크 암호화를 지원하며, 2011/2013/2019 세 버전의 업무 메시지를 모두 지원합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 차량용 비디오 프로토콜: RTP를 파싱해 FLV/fMP4로 리먹싱하며, TCP/UDP 접속, HTTP/WebSocket 라이브 스트리밍과 녹화 영상 재생을 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **도메인 컴포넌트** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | .NET용 오픈소스 오피스 문서 라이브러리: 외부 의존성 없이 Excel, Word, PPT, PDF 등 여러 형식을 통합적으로 읽고 쓰며, AI 편집을 위한 구조 스냅샷과 앵커 패치를 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | .NET용 크로스 플랫폼 오디오 처리 라이브러리: 순수 관리형 구현을 우선해 인코딩·디코딩, DSP, 음성 전처리와 컨테이너 읽기·쓰기를 제공하며, 신호 체인을 자유롭게 조합할 수 있습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | IoT 모니터링과 실시간 스트리밍을 위한 .NET 비디오 라이브러리: 프레임 단위 API로 인코딩·디코딩, 컨테이너와 스트림 송출을 구성하며 ONVIF, GB/T 28181 등의 영상 환경을 지원합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 하나의 IMap 인터페이스로 바이두, 고덕, 텐센트, 톈디투 등 지도 서비스를 통합하며, 좌표 상호 변환과 다중 키 서킷 브레이커를 내장해 서비스 공급자를 바꿔도 업무 코드를 수정할 필요가 없습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | 서버용 IPv4 위치 정보 라이브러리: 오프라인에서는 메모리 매핑과 이진 검색으로 전체 테이블을 메모리에 올리지 않으며, 온라인 조회는 선택적으로 사용할 수 있고 캐시를 제공합니다. 데이터 파일은 자동으로 업데이트됩니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 근태, 근무 편성과 요금 계산을 위한 오프라인 중국 공휴일 라이브러리: 과거 연도의 공휴일과 대체 근무일을 내장하고 미래 연도도 계산할 수 있으며, 음력과 24절기도 제공합니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **도구 및 제품** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 개발자와 운영 담당자를 위한 크로스 플랫폼 오프라인 툴박스: 코드 생성, 네트워크 및 산업 장치 디버깅, 암호화·복호화, 정규식과 텍스트 처리 등 자주 쓰는 기능을 통합했습니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit 테스트 실행 순서 제어 라이브러리: 소스 코드 순서대로 실행할 수 있고 TestOrder 특성으로 우선순위를 지정할 수도 있어, 순서 의존성이 있는 테스트 케이스가 예상대로 실행됩니다. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | 프록시 서버 호스트: 하나의 프로세스에서 NAT 포트 포워딩, HTTP 정방향·역방향 프록시를 함께 호스팅하며, 시스템 서비스로 설치할 수 있고 구성 핫 리로드와 NativeAOT를 지원합니다. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | 바로 사용할 수 있는 자체 호스팅 Git 플랫폼: 공개·비공개 저장소와 팀·개인 두 수준의 권한을 지원하며, 코드 탐색, Blame 검토와 작업 감사를 내장했습니다. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 구버전 호스트에서 실행할 수 있는 .NET 런타임 설치 프로그램: 운영체제에 맞는 LTS/STS 버전을 자동으로 선택해 사용자 개입 없이 설치하며, 오래된 Windows와 Linux 환경을 지원합니다. | — |

> 배지는 각 프로젝트의 주요 NuGet 패키지를 기준으로 합니다. OPC는 UA와 DA 두 패키지를 나란히 표시하며, 그 밖의 테마 패키지, 확장 패키지와 위성 패키지는 해당 NuGet 페이지에서 확인하세요. 표에 나열되지 않은 다른 구성 요소(Office 확장, 각종 프로토콜 드라이버와 스킨 등)는 [NewLifeX 조직](https://github.com/NewLifeX)과 [newlifex.com](https://newlifex.com)에서 확인하세요.

## 뉴라이프 개발팀

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

뉴라이프 팀(NewLife)은 2002년에 설립되어 20여 년간 .NET, IoT, AI 기술 생태계에 집중하며 100개에 가까운 오픈소스 프로젝트를 주도해 왔습니다(생태계 지도에는 48개 핵심 프로젝트가 수록). "학문에는 선후가 없으며, 이룬 사람이 스승이다"라는 신조를 따릅니다.

오픈소스 프로젝트는 전력, 물류·택배, 의료·건강, 자동차 전자, 산업 제어, 교육, 크로스보더 전자상거래, 기업 관리, 인터넷, 빅데이터와 중국 정보기술 자립화 등 산업 분야에 활용되며, 이들 산업에 소프트웨어와 하드웨어가 결합된 통합 솔루션을 제공합니다.

오픈소스 컴포넌트는 NuGet에서 누적 <!--nuget-total:start-->6.97M<!--nuget-total:end-->회 다운로드되었습니다(생태계 전체 기준, 2026년 12월).

웹사이트: https://newlifex.com · 오픈소스 조직: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>위챗 공식 계정: 智能大石头(스캔하여 팔로우)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## 라이선스

이 프로젝트는 [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) 라이선스를 따릅니다 © 2002-2026 NewLife Team. 자유롭게 사용, 수정, 재배포할 수 있습니다.

> 이 프로젝트가 도움이 되었다면 Star를 눌러 주시고, 팀에 공유하거나 Issue/PR로 개선 제안을 남겨 주세요.
