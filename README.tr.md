# NewLife.AntJob - Karınca Zamanlama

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

**AntJob**, tamamen .NET ile geliştirilmiş dağıtık görev ve gerçek zamanlı veri zamanlama platformudur: her büyük iş paralel zaman/veri dilimlerine ayrılır, esnek çalışan düğümlere dağıtılır, hatalarda yeniden denenir ve geri doldurma için yeniden oynatılır; canlı izleme için bir web konsolu sunar.

Açık kaynak: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Öğretici: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Canlı demo (barındırılan ortam): [http://ant.newlifex.com](http://ant.newlifex.com/)  

> ⚠️ Bu çeviri eskiyebilir; geçerli olan [İngilizce README](README.md) sürümüdür.
**İçindekiler**: [Hızlı Başlangıç](#hızlı-başlangıç) · [Temel Özellikler](#temel-özellikler) · [Ekosistem Haritası](#ekosistem-haritası) · [Belgeler](#belgeler) · [Katkıda Bulunma](#katkıda-bulunma) · [Ekip](#ekip) · [Lisans](#lisans)

## Hızlı Başlangıç

### Kurulum

```bash
dotnet add package NewLife.AntJob
```

### Şablon (önerilen)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Minimal örnek

Aşağıdaki kaynak kod [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent) içinde bulunur. Bir .NET Core 3.1+ projesi oluşturun ve AntJob'a NuGet üzerinden başvurun. Bir Scheduler örneği oluşturun ve bir ağ sağlayıcısı yapılandırın.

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

İlk zamanlanmış iş işleyicisini ekleyin:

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

İş işleyicileri `Handler` sınıfından türetilmeli ve iş mantığını uygulamak için `Execute` metodunu geçersiz kılmalıdır. Oluşturucuda ayarlanan Time ve Step yalnızca ilk kayıt için kullanılır; sonraki değişiklikler konsoldan yapılır.

Veya eşzamansız bir zamanlanmış iş işleyicisi kullanın:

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

### Çalıştırma

İlk çalıştırmada, `AntSetting` yapılandırmasına göre otomatik olarak `tcp://127.0.0.1:9999` ve `tcp://ant.newlifex.com:9999` (aktif/standby) adreslerine bağlanmayı dener. `Server` bir `http(s)://` adresiyle yapılandırılmışsa otomatik olarak HTTP kanalına geçer ve aşağı yönlü bildirimleri WebSocket üzerinden alır.

Günlük örneği:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Web konsolu ve sıfırlama

AntJob.Web'i (IIS / Kestrel / Docker) dağıtın ve ardından istemcinin Server ayarını hizmet adresine işaret edecek şekilde değiştirin. Ayrı bir AntServer gerekmez:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

İstemci oturum açtıktan sonra, iş değişikliği ve ileti varış bildirimlerini almak için HTTP kalp atışları üzerinden uzun ömürlü bir `/AntJob/Notify` WebSocket bağlantısı kurar; WebSocket kullanılamadığında yoklama aralığıyla çalışmaya devam eder. Konsolda bir iş etkinleştirildiğinde, zamanlama merkezi görevleri zaman noktasına göre dilimler ve dağıtır: görev ayrıntılarını görüntüleyebilir, hataları yeniden deneyebilir ve geçmişi yeniden hesaplamak için görevleri toplu olarak sıfırlayabilirsiniz. Ölçeği büyütmek için birkaç Agent çalıştırın — belirli bir görev tam olarak bir düğüm tarafından yürütülür ve hatalar ilkeye göre yeniden denenir.

### Yalnızca yerel dosya zamanlama

`NetworkJobProvider` yapılandırılmadığında, tek makinede çevrimdışı hata ayıklama için uygun olan varsayılan yerel sağlayıcı kullanılır.

### Docker (örnek)

> Henüz resmi bir imaj sağlanmıyor; kuruluşunuz içinde bir tane paketleyebilirsiniz:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Dağıtım topolojileri

| Topoloji | Açıklama |
| --- | --- |
| Tek örnek | Geliştirme ve test için Web + Server + JobApp aynı makinede |
| Çift merkezli yüksek kullanılabilirlik | Virgülle ayrılmış iki zamanlama merkezi adresi (aktif/standby) ve istemci otomatik yük devretme |
| Çoklu yürütme kümesi | İş veya yüke göre gruplanmış, birleşik bir zamanlama merkezine bağlanan birkaç yürütme düğümü |
| Karma | Üretimde çift merkez + birden çok yürütme düğümü; test/ön üretim için ayrı kümeler |

## Temel Özellikler

AntJob, her büyük görevi paralel çalışabilen küçük parçalara bölmek için "karıncaların ev taşıması" fikrini kullanır. Fikir, 2008 finansal krizi sırasında Şanghay Lujiazui'de, finans kurumlarının düşük maliyetli ve yüksek verimli veri analizine yönelik acil ihtiyacına yanıt olarak doğdu. Benzer sistemler arasında XxlJob, Quartz, Hangfire, Airflow (bazı senaryolarda) ve kendi geliştirilmiş zamanlanmış betik kümeleri sayılabilir; AntJob "veri/zaman dilimleme + yeniden deneme + birleşik çoklu modlar" ile kurumsal .NET ekosistemine müdahalesiz entegrasyona vurgu yapar ve trilyon ölçeğinde zamanlama ile on milyarlarca veri temizleme kaydıyla doğrulanmıştır.

<details>
<summary><b>Tipik Kullanım Senaryoları</b> (4)</summary>

| Senaryo | AntJob neden uygun |
| --- | --- |
| Devasa günlükler / siparişler / işlemler / cihaz verileri | Sürekli büyüyen veri kümeleri üzerinde sürekli çıkarma ve gerçek zamanlı hesaplama |
| Zaman penceresine göre yuvarlanan toplama | Saniye / dakika / saat / gün / özel Cron pencereleri dilim dilim hesaplanır |
| Veri geri doldurma ve yeniden hesaplama | Geçmiş aralıklar, canlı pencereleri etkilemeden sıfırlanıp yeniden oynatılabilir |
| Yüksek eşzamanlı toplu işleme | Esnek düğüm sayısıyla veri merkezlerine dağıtılır |

</details>

<details>
<summary><b>Temel Yetenekler</b> (11)</summary>

| Yetenek | Size ne kazandırır |
| --- | --- |
| Çoklu zamanlama modları | Zaman, veri penceresi, ileti, Cron, SQL deyimleri ve C# dinamik betikleri |
| İş zamanı/veri dilimleme | Saniye düzeyine kadar ayrıntı; yetişme, geri doldurma ve toplu sıfırlama |
| Güvenilir görev teslimi | Hata durumunda otomatik gecikmeli yeniden deneme, geçici bağımlılık hatalarına tolerans |
| Esnek küme | Doğal olarak durumsuz yürütme düğümleri; her an ölçek büyütme veya küçültme |
| İletişim protokolleri | HTTP REST + WebSocket aşağı yönlü bildirimleri (önerilen varsayılan), NewLife.Remoting TCP RPC ile uyumlu |
| Görsel izleme | Gerçek zamanlı iş eğrileri, görev durumu ve çevrimiçi düğümler için web konsolu |
| İş paneli | Konsoldan dinamik parametre ayarı ve çalışma zamanı istatistikleri |
| Takılabilir sağlayıcılar | Ağ, dosya ve yerel özel kaynaklar için `IJobProvider` uygulamaları |
| Hafif bağımlılıklar | Çekirdek, NewLife'ın kendi ekosistemine (günlük kaydı, yapılandırma, izleme) dayanır ve dış karmaşıklığı azaltır |
| Platformlar arası ve çoklu TFM | .NET Framework 4.5'ten .NET 8/9'a |
| Güçlü adlandırma ve uzun vadeli uyumluluk | Kurumsal özel dağıtım ve ikincil paketleme için elverişli |

</details>

<details>
<summary><b>Zamanlama Modları</b> (5)</summary>

| Mod | Kullanım durumu, ayrıntı düzeyi ve temel alanlar |
| --- | --- |
| Zaman / Cron | Saniyeden Cron'a ayrıntı düzeyinde genel periyodik görevler; `Job.Time` / `Cron` ile yönetilir; Cron ifadeleri sabit Start+Step aralıklarının yerini alır |
| Veri (zaman penceresi) | Yeni eklenen verileri zaman dilimine göre işler (saniyeden herhangi bir pencereye), Start / End ile yönetilir; eksik pencereler otomatik doldurulur, günlük ve log tabloları üzerinde yuvarlanan hesaplama için idealdir |
| İleti | Pasif, gerçek zamanlı ileti odaklı mod: dışarıdan gönderilen/kuyruktaki bir iletinin `Body` kısmı bir göreve dönüşür |
| SQL / veri odaklı | Bir veri tablosunu tarar ve birincil anahtar/zamana göre dilimlere ayırır (toplu); tarihsel geri doldurma veya toplu taşıma için sık kullanılan bir uzantı bileşeni |
| C# dinamik betiği | Küçük mantık için hızlı denemeler ve sıcak güncellemeler; betik çalışma zamanında derlenip yürütülür, izin/sandbox sınırlarına tabidir |

</details>

<details>
<summary><b>Mimari ve Temel Modüller</b> (9)</summary>

| Bileşen | Sorumluluk |
| --- | --- |
| AntJob.Server | Zamanlama merkezi sunucu mantığı: Job ve Task meta verileri, dilimleme, atama ve yeniden deneme ilkesi |
| AntJob.Web | NewLife.Cube üzerine kurulu görsel yönetim platformu: çok kiracılı uygulama yalıtımı, izinler, izleme |
| AntJob (kitaplık) | İstemci SDK'sı: Scheduler ve Handler soyutlamaları, ağ iletişimi, bağlam sarmalayıcıları |
| AntJob.Extensions | Genişletilmiş zamanlama türleri: SqlMessage, DataHandler, MessageHandler, CSharpHandler vb. |
| Samples | Örnek projeler (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | İşleyici yaşam döngülerini ve görev dağıtımını yöneten çekirdek zamanlama motoru |
| Handler | İş modülleri için temel sınıf; her modül `Execute` / `ExecuteAsync` uygular |
| IJobProvider | Ağ, yerel ve özel kaynakları destekleyen görev kaynağı sağlayıcısı |
| JobContext | Bir görevin yürütme ortamı ve durumu; istatistikler ve günlük kaydı yardımcıları dahil |

</details>

<details>
<summary><b>Güvenilirlik ve Tutarlılık</b> (6)</summary>

| Garanti | Nasıl çalışır |
| --- | --- |
| Atomik görev ataması | Belirli bir görev kimliği tam olarak bir düğüm tarafından alınır |
| Durum makinesi | Ready -> Processing -> Completed / Error / Cancelled |
| Otomatik yeniden deneme | Başarısız görevler bir gecikmeden sonra (varsayılan 1 dakika) en fazla N kez (yapılandırılabilir) yeniden denenir |
| Sıfırlama mekanizması | Yeniden hesaplama için tarihsel bir aralığı toplu olarak sıfırlama (geri doldurma / düzeltme) |
| Idempotentlik | İş mantığı, birincil anahtarlar/zaman pencereleri temelinde idempotent yazmalar uygulamalıdır |
| Kalp atışı ve çevrimiçi tablosu | Düğümlerin çevrimiçi/çevrimdışı durumunun gerçek zamanlı tespiti, esnek ölçeklemeyi destekler |

</details>

<details>
<summary><b>Yapılandırma</b> (7)</summary>

| Ayar | Anlamı |
| --- | --- |
| `Server` | Zamanlama merkezi adres(ler)i. `http(s)://` HTTP + WebSocket kanalını, `tcp://` RPC uyumlu kanalı kullanır, ör. `https://a.example.com,https://b.example.com` veya `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Uygulama yalıtımı kimlik bilgileri; otomatik kaydedilir veya elle dağıtılır |
| `Debug` | Daha ayrıntılı günlük çıktısı üreten hata ayıklama anahtarı |
| `UseRegistry` | Hizmet adreslerinin Stardust kayıt defteri üzerinden çözümlenip çözümlenmeyeceği (varsayılan true); doğrudan bir ağ geçidi üzerinden bağlanırken false yapın |
| `MessageIdlePeriod` | İleti türündeki işler için boşta istek dönemi, saniye cinsinden (varsayılan 15); HTTP kanalından gelen bir ileti bildirimi onu hemen uyandırır |
| Veritabanı | Web/Server tarafı bağlantıları, XCode tersine mühendisliği ile tabloları otomatik oluşturur |
| Stardust entegrasyonu | Web/Server tarafı için isteğe bağlı kayıt defteri, APM ve yapılandırma merkezi yetenekleri |

</details>

<details>
<summary><b>Genişletme Mekanizmaları</b> (6)</summary>

| Mekanizma | Nasıl kullanılır |
| --- | --- |
| Özel işleyici | `Handler` sınıfından türetin, `Execute(JobContext ctx)` metodunu geçersiz kılın ve başarıyla işlenen öğe sayısını döndürün |
| Özel veri kaynağı sağlayıcısı | `IJobProvider` uygulayın (örneğin Kafka / Redis Stream / REST) |
| İleti zamanlama | `MessageHandler` rastgele bir ileti gövdesini görevlere dönüştürür |
| SQL / veri odaklı | `SqlMessage` + `DataHandler` verileri tarar ve dilimler |
| Dinamik betikler | `CSharpHandler` betikler aracılığıyla hızlı deneme yanılma sağlar (üretimde izinleri kısıtlayın) |
| Eklenti tabanlı paketleme | Güçlü adlandırma ve çoklu TFM desteği, işleyicilerin ayrı derlemelerde yaşamasına ve sıcak takılmasına olanak tanır |

</details>

<details>
<summary><b>Performans ve Kapasite Planlaması</b> (7)</summary>

| Madde | Öneri |
| --- | --- |
| İş başına dilim hacmi | Veritabanı kapasitesine bağlı olarak on milyarlarca görev geçmişi kaydına kadar |
| Düğüm başına verim | İşleyicinin iş mantığına bağlıdır; çerçevenin zamanlama yükü minimaldir (bellek içi zamanlama denetimi) |
| GC baskısı | Dahili olarak nesne havuzları ve önbellekler kullanılır; NewLife.Core iyileştirmelerinden yararlanılır |
| Dilim ayrıntı düzeyi | Ölçülü tutun; çok ince dilimler zamanlama meta verisi yükünü artırır |
| Veritabanı baskısı | Veritabanı yükünü azaltmak için toplu G/Ç veya önbellekleme kullanın |
| Büyük hesaplama pencereleri | Alt pencere döngüsüyle Veri modunu tercih edin |
| Kanıtlanmış ölçek | Fon SMS'lerinin toplu gönderimi, tek tablodan dilimlenen 6 milyar satır, günde 12 milyon kurye siparişi, on milyarlarca veri temizleme kaydı ve yıllık trilyon ölçeğinde zamanlama |

</details>

<details>
<summary><b>Temel Kavramlar</b> (5)</summary>

| Kavram | Anlamı |
| --- | --- |
| Job | İş yapılandırması: zaman/adım/Cron/mod/eşzamanlılık sınırı vb. |
| Task | Bir iş örneklendikten sonraki en küçük yürütme birimi; bir zaman noktası veya aralık ile ileti gövdesi içerir |
| Handler | İş mantığının taşıyıcısı; yaşam döngüsü Scheduler tarafından yönetilir |
| JobContext | Bir görevin yürütme bağlamı; Task, istatistikler ve günlük kaydı yardımcıları dahil |
| IJobProvider | Görev kaynağı sağlayıcısı (ağ/yerel/özel) |

</details>

<details>
<summary><b>Diğer Zamanlayıcılarla Karşılaştırma</b> (4)</summary>

| Sistem | AntJob'un farkı |
| --- | --- |
| Quartz.NET | Saf zamanlama/Cron kitaplığı; AntJob veri/ileti dilimleme, yeniden hesaplama ve basit küme parçalama ekler |
| Hangfire | Kalıcı arka plan işleri; AntJob tek seferlik bir görev kuyruğundan çok sürekli zaman/veri dilimlemeye odaklanır |
| XXL-JOB | Java ekosistemi; AntJob .NET'e özgüdür, birleşik çoklu modlar ve dinamik betikler sunar |
| Airflow | DAG orkestrasyonu; AntJob daha hafiftir ve yüksek frekanslı pencere işlemeye odaklanır, Airflow'u tamamlayabilir |

</details>

<details>
<summary><b>SSS</b> (5)</summary>

| Soru | Cevap |
| --- | --- |
| İşler neden kayıttan sonra varsayılan olarak durdurulmuş durumda? | Parametreler yapılandırılmadan önce çok sayıda başlatmayı önlemek için; bunları web konsolundan elle etkinleştirin |
| Bir aylık veriyi nasıl yeniden hesaplarım? | İş panelindeki başlangıç zamanını değiştirin, belirtilen zaman aralığını sıfırlayın veya görevleri toplu seçip sıfırlayın |
| Başarısız görevler sonraki görevleri engeller mi? | Hayır; başarısız görevler gecikmeyle yeniden denenirken diğer pencereler zamanlanmaya devam eder |
| Yalnızca HTTP/WebSocket kullanabilir miyim? | Evet. `Server` ayarını `http://` veya `https://` adresine getirin; istemci otomatik olarak HTTP REST + WebSocket bildirimlerini kullanır ve ayrı bir AntServer gerekmez; `tcp://` adresleri RPC uyumlu kanalı korur |
| Betik riskini nasıl sınırlarım? | Kullanılmayan CSharpHandler'ı devre dışı bırakın veya en az yetkiyle yapılandırılmış ayrı bir süreçte yalıtın |

</details>

<details>
<summary><b>v4 Yükseltme İlerlemesi</b> (5)</summary>

| Madde | Durum |
| --- | --- |
| HTTP erişimi | Tamamlandı: AntWeb zamanlama hizmetlerini sunar, AntServer gerekmez; WebSocket aşağı yönlü bildirimleri HTTP kanalıyla birlikte gelir |
| Gelişmiş zamanlanmış zamanlama | Tamamlandı: Cron ifadeleri destekleniyor ve sabit Start+Step adımlamasının yerini yavaş yavaş alıyor |
| Önceden oluşturulmuş görevler | Planlandı: tam zamanında yürütme (doğruluk iyileştirmesi, değerlendirilecek) |
| Aktif görev gecikmesi | Tamamlandı: yürütme sırasında gecikme isteyin, bu hata olarak sayılmasın |
| Daha fazla zamanlama modu | Planlandı: SQL zamanlama / C# zamanlama içeren standart AntAgent; ileride çıkarma ve gönderme modları eklenecek |

</details>

<details>
<summary><b>v4 Sonrası Yol Haritası</b> (4)</summary>

| Madde | Açıklama |
| --- | --- |
| Aktif görev gecikmesi API'si | Yürütme sırasında gecikmeyi değerlendirin ve hata sayılmadan daha sonra çalıştırın |
| Takılabilir uyarı kanalları | E-posta / Webhook / WeCom ve diğer kanallar |
| İzleme metriği dışa aktarımı | Prometheus / OpenTelemetry için çok boyutlu dışa aktarım |
| İsteğe bağlı DAG katmanı | Çekirdek kararlı hale geldikten sonra DAG / bağımlılık orkestrasyonu |

</details>

### Mimari diyagramlar

Bileşen topolojisi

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

İş uygulaması (IJob uygular)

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

Zamanlama merkezi ana/yedek mimarisi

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

## Belgeler

| Belge | Açıklama |
| --- | --- |
| [Gereksinimler](Doc/需求文档.md) | Vizyon, temel hedefler, 7 ana modülün işlevsel gereksinimleri ve ertelenenler listesi |
| [Özellik listesi](Doc/功能清单.md) | 85 özelliğin üç boyutlu uygulama/test/yorum durum takibi (zorunlu bölme denetimi dahil) |
| [Mimari](Doc/架构设计.md) | Katmanlı mimari, temel bileşen sorumlulukları, temel süreç sıra diyagramları, tasarım kararları |
| [HTTP ve WebSocket dağıtımı](Doc/HTTP与WebSocket部署.md) | Ağ geçidi yapılandırması, Redis yayını, geçiş adımları ve sorun giderme kontrol listesi |
| [Temel bileşen benchmark'ları](Doc/Benchmark/核心组件性能测试.md) | Zaman ifadeleri, şablon değiştirme ve SQL parça ayrıştırma için benchmark verileri ve ayar önerileri |

- Öğretici: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Canlı demo: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Çok dilli README kuralları: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Katkıda Bulunma

### Derleme ve test

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` derler, testleri çalıştırır ve yerelleştirme ile README dil değiştiriciyi denetler
- README denetimleri: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` ve `pwsh -File check-readme-structure.ps1`
- Benchmark'lar: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Depo düzeni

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

### Sürüm yayınlama

Bir `v` önekli etiket gönderin (örneğin `v5.0.2026.1024`) ve `.github/workflows/publish.yml` tetiklensin. İş akışı `AntJob`, `AntJob.Extensions` ve `AntJob.Web` paketlerini oluşturur, NuGet.org ve GitHub Packages'a yayımlar ve notları ilgili `ChangeLog.md` bölümünden alınan bir GitHub Release oluşturur (varlıklar nupkg ve snupkg içerir). Elle çalıştırma yalnızca paketleri yayımlar ve Release oluşturmaz. master üzerinde `AntJob/` veya `AntJob.Extensions/` dizinlerine dokunan commit'ler ayrıca `publish-beta.yml` aracılığıyla beta paketleri üretir.

### Geri bildirim

- Göndermeden önce `dotnet build` ve ilgili testlerin geçtiğinden emin olun; depo kod stiline uyun.
- Hataları ve önerileri [Issue](https://github.com/NewLifeX/AntJob/issues) üzerinden bildirin; Star ve PR'lar memnuniyetle karşılanır.

## Ekosistem Haritası

NewLife ekosistemi bağımlılıklara göre katmanlanır; her proje bağımsız sürümlenir ve bağımsız olarak yayımlanır. Aşağıdaki harita tüm NewLife depolarında birebir aynıdır; her proje kendi kod deposuna ve ilgili NuGet paketine bağlantı verir.

| Proje | Ne yapar | İndirmeler |
| --- | --- | --- |
| **Temel Altyapı** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife ekosisteminin temel çekirdek kitaplığı: günlük kaydı, yapılandırma, önbellek, ağ, serileştirme, zamanlama ve APM izlemeyi tek çatı altında sunar; yüksek performansı düşük bellek ayırmayla birleştirir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Yüksek performanslı .NET veri ara yazılımı: çok katmanlı önbellek, otomatik tablo ve veritabanı bölümleme ile tür güvenli sorgularla on milyarlarca satırlık tek tabloları destekler, onlarca veritabanıyla uyumludur. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Yüksek performanslı .NET ağ iletişim kitaplığı: TCP/UDP ve SRMP protokollerini destekler; tek makinede 1,77 milyon pps ve 4 milyon uzun ömürlü bağlantı ölçülmüştür. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Birleşik .NET uzak iletişim çerçevesi: SRMP, HTTP ve WebSocket üzerinden RPC, akışlı gönderim, cihaz komutu dağıtımı ve otomatik güncelleme sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Uzun süre çalışan .NET uygulamaları için platformlar arası hizmet çerçevesi: uygulamayı sistem hizmeti olarak kurar; başlatma/durdurma, izleme, yeniden başlatma ve kendi kendini onarmayı tek çatı altında sağlar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife projeleri için dotnet new şablonları: yönetim arka uçları, WebApi, veri katmanı, arka plan görevleri, sistem artalan süreçleri ve ağ hizmetlerini kapsar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Veri Depolama ve Mesajlaşma** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Yüksek performanslı .NET Redis istemcisi: mikrosaniye düzeyinde gecikme, yerleşik bağlantı havuzu ve ileti kuyrukları sunar; Alibaba Cloud, Tencent Cloud ve Huawei Cloud Redis ile uyumludur. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Tamamen yönetilen .NET RocketMQ istemcisi: Remoting ve gRPC olmak üzere iki protokolle bağlanır, üçüncü taraf bağımlılığı yoktur; Apache RocketMQ ve çeşitli bulut ileti kuyruklarıyla uyumludur. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Üçüncü taraf bağımlılığı olmayan MQTT protokolü uygulaması: aynı pakette istemci ve Broker sunar, 3.1'den 5.0'a kadar sürümleri kapsar; yerleşik kümeleme, köprüleme ve kural motoru içerir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Saf C# karma veritabanı: hem gömülü hem ağ üzerinden çalışır; tek motorda ilişkisel, zaman serisi, ileti kuyruğu ve anahtar-değer depolamayı birleştirir, klasörü kopyalayarak yedek alıp taşıyabilirsiniz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Saf C# ile yazılmış, üçüncü taraf bağımlılığı olmayan MySQL ADO.NET sürücüsü: pipeline tabanlı toplu yazma ve uçtan uca zaman uyumsuz işlemlerle verimi artırır; XCode ve EF desteği sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Saf C# TDengine ADO.NET sürücüsü: adrese göre REST, WebSocket veya yerel RPC'yi otomatik seçer; ilk ikisi için makinede yerel dinamik kitaplık gerekmez. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Saf C# ile yazılmış, üçüncü taraf bağımlılığı olmayan ADO.NET sürücüsü: tek paket PrestoDB ve Trino ile uyumludur; XCode ile öncelikli olarak uyumludur, salt okunur EF Core/EF6 desteği sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web ve Dağıtık** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | .NET için hızlı yönetim arka ucu geliştirme altyapısı: bir varlığı tanımladığınız anda kullanıcı izinleri ve standart API'lerle yönetim arka ucunuz hazır olur; SSO, OAuth sunucusu ve çok kiracılı yapı yerleşiktir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Cube için Vue 3 + Element Plus ön yüz teması: arka uçta denetleyici ve alan meta verilerini tanımladığınızda kullanılabilir CRUD sayfaları hemen oluşur; kısmi geçersiz kılmayı ve mikro ön yüz birleştirmeyi destekler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube için React 19 + Ant Design 6 ön yüz teması: arka uçtaki alan meta verilerine göre liste ve formlar üretir; NewLife.Cube ile birlikte paketi eklediğinizde eksiksiz bir yönetim arka ucu elde edersiniz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Dağıtık uygulamaların hizmet kaydı ve keşfi, yapılandırma, izleme, yayınlama ve ağ geçidi işlerini tek platformda toplar; uygulamaya iki satır kod eklemek, düğüme bir ajan kurmak yeterlidir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Saf .NET dağıtık görev zamanlama ve gerçek zamanlı veri hesaplama platformu: büyük görevleri paralel parçalara böler, hataları otomatik yeniden dener; sizin tek yapmanız gereken bir Handler yazmaktır. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **Yapay Zeka, Arayüz ve Görü** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | .NET için açık kaynak AI temel kitaplığı: birleşik IChatClient arabirimiyle 47 model sağlayıcısına bağlanır; işlev çağırma, MCP, çok modlu ve çok ajanlı yetenekler sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | NewLife.AI tabanlı açık kaynak standart web sohbet sistemi ve AI ağ geçidi: çok modelli sohbet, beceri ve kullanım yönetimi sunar; bağımsız olarak dağıtılabilir veya ASP.NET Core içine gömülebilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Tamamen yönetilen .NET görüntü temel kitaplığı: sistem grafik bileşenlerine ihtiyaç duymadan çok biçimli kodlama/kod çözme, piksel işleme ve 2D oluşturma yapar; NativeAOT desteği sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Endüstriyel kontrol HMI uygulamaları, izleme panelleri ve yerli bilişim ofis çözümleri için platformlar arası arayüz çerçevesi: arayüz ağacı, yerleşim, stil ve giriş yönlendirmesini tamamen yönetilen biçimde sunar; yerel köprülemeyi önceler, gerektiğinde kendi çizimine düşer. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | .NET için görüntü anlama kitaplığı: pikselleri aranabilir ve karar vermeye elverişli metin, barkod, nesne ve yüz sonuçlarına dönüştürür; tanıma motoru değiştirilebilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET için tablosal ve akış verileri üzerinde makine öğrenmesi kitaplığı: veri alma, eğitme, kaydetme ve tahmin olmak üzere dört adımda iş tablolarını dağıtılabilir modellere dönüştürür; ONNX ile dışarıda eğitilmiş modelleri yeniden kullanır. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Endüstriyel ve IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Nesnelerin İnterneti standart kitaplığı: birleşik sürücü arabirimlerini, cihaz modellerini ve aktarım sözleşmelerini tanımlar; IoT platformunu donanım sürücülerinden ayırır ve seri port, TCP, HTTP gibi ortak sürücüler sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Endüstriyel saha Modbus protokol kitaplığı: hem master hem slave tarafı hazırdır; 19 işlev kodunu ve TCP/UDP/RTU/ASCII aktarımlarını kapsar, ardışık adresleri birleştirip toplu okumayı destekler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens S7 protokol kitaplığı: S7-200'den S7-1500'e kadar serilere tamamen yönetilen erişim sağlar; DB ve giriş/çıkış alanlarında okuma-yazmayı destekler, yerleşik PLC emülatörü içerir ve standart IoT sürücüsü olarak kullanılabilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron PLC protokol kitaplığı: FINS/TCP, FINS/UDP ve HostLink ile ağ ve seri port modellerini kapsar; üçüncü taraf bağımlılığı olmadan bellek alanı okuma-yazma ve cihaz izleme sağlar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi PLC iletişim kitaplığı: seri FxLinks ile MC ve SLMP Ethernet çerçeveleri üzerinden FX, Q, iQ-R gibi serileri kapsar; tamamen yönetilen biçimde çalışır ve ticari lisanslı kitaplıklara ihtiyaç duymaz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Schneider PLC iletişim sürücüsü: Modbus TCP üzerinden %MW, %M, %I, %QW gibi yerel adresleri çözümler; etiket tabanlı okuma-yazma ve otomatik tür dönüşümüyle protokol ayrıntılarını gizler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA ve OPC DA protokol sürücüsü: iki tür OPC sunucusunu birleşik IoT nokta okuma-yazma arabirimine dönüştürür; kalite kodu ve zaman damgası içeren sonuçlar döndürür; süreç denetimi ve üretim verisi toplamaya yöneliktir. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP bina otomasyonu protokol yığını: cihaz keşfi, özellik okuma-yazma, COV değişiklik aboneliği ve alarm işlemeyi tamamen yönetilen biçimde uygular; hem istemci hem sunucu içerir ve IoT platformu sürücüsü olarak kullanılabilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN ağ ve uygulama sunucusu tam yığını: saf C# ile yazılmıştır; Semtech ağ geçitlerine bağlanır, OTAA/ABP katılımını, Class A/C aşağı yönlü zamanlamasını ve veri kalıcılığını üstlenir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Hafif bir nesnelerin İnterneti platformu ve uç ağ geçidi: güney yönünde, cihaz tarafında NewLife.IoT sürücüleriyle veri toplar; kuzey yönünde, üst katmana HTTP/MQTT üzerinden raporlar ve denetim komutları gönderir; kendi platformunuzu kurarken başlangıç iskeleti olarak kullanılabilir. | — |
| **Araç Telematiği** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 araç konumlandırma ve izleme için uçtan uca çözüm: 2011/2013/2019 sürümlerinin üçünü ve 70'ten fazla ileti gövdesini kapsar; TCP ağ geçidi, web yönetimi ve tüketici hizmetleriyle birlikte gelir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 standartlarına dayalı platformlar arası bağlantı protokolü: üst ve alt düzey ulaştırma denetim platformları için istemci ve sunucu sağlar; bağlantı şifrelemeyi destekler ve 2011/2013/2019 iş iletilerinin üç sürümünü kapsar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 araç içi video protokolü: RTP'yi çözümleyip FLV/fMP4'e yeniden sarar; TCP/UDP bağlantısı, HTTP/WebSocket canlı yayını ve kayıt oynatmayı sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Alan Bileşenleri** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | .NET için açık kaynak ofis belgesi kitaplığı: dış bağımlılık olmadan Excel, Word, PPT, PDF ve benzeri biçimleri tek çatı altında okur ve yazar; AI ile düzenleme için yapı anlık görüntüsü ve çapa tabanlı yamalar sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | .NET için platformlar arası ses işleme kitaplığı: kodlama/kod çözmeyi, DSP'yi, ses ön işlemeyi ve kapsayıcı okuma-yazmayı öncelikle tamamen yönetilen biçimde uygular; sinyal zinciri serbestçe birleştirilebilir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | IoT izleme ve gerçek zamanlı akış için .NET video kitaplığı: kodlama/kod çözmeyi, kapsayıcıları ve akış gönderimini çerçeve düzeyinde API'lerle düzenler; ONVIF, GB/T 28181 gibi video senaryolarını kapsar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Tek bir IMap arabirimiyle Baidu, AMap, Tencent ve Tianditu gibi coğrafi hizmetleri birleştirir; yerleşik koordinat dönüşümü ve çoklu anahtar için devre kesici sayesinde sağlayıcı değiştirmek için kod değiştirmeniz gerekmez. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Sunucular için IPv4 coğrafi konum kitaplığı: çevrimdışıyken bellek eşlemeli ikili aramayla tüm tabloyu yüklemekten kaçınır; çevrimiçi mod isteğe bağlıdır ve önbelleklidir, veri dosyası otomatik güncellenir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Personel devam takibi, vardiya planlama ve faturalama için çevrimdışı Çin tatil kitaplığı: yıllara göre tatil ve telafi iş günü düzenlemelerini yerleşik olarak içerir, gelecek yılları hesaplayabilir; ay takvimi ve yirmi dört güneş terimini de sunar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Araçlar ve Ürünler** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Geliştiriciler ve BT operasyon ekipleri için platformlar arası çevrimdışı araç kutusu: kod üretimi, ağ ve endüstriyel cihaz hata ayıklama, şifreleme ve şifre çözme, düzenli ifadeler ve metin işleme gibi günlük işlevleri bir araya getirir. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit test yürütme sırasını denetleme kitaplığı: kaynak kodu sırasına göre çalışmayı destekler; TestOrder özniteliğiyle öncelik de belirleyebilirsiniz, böylece birbirine bağımlı testler beklenen sırada çalışır. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Proxy sunucusu barındırıcısı: tek süreçte NAT bağlantı noktası yönlendirmesini, HTTP ileri ve ters proxy'lerini birlikte barındırır; sistem hizmeti olarak kurulabilir, yapılandırma sıcak yeniden yüklemesini ve NativeAOT desteğini sunar. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Kutudan çıktığı gibi kullanılabilen, kendi barındırılan Git platformu: genel ve özel depolar ile ekip ve kişi düzeyinde iki kademeli izinleri destekler; kod göz atma, Blame incelemesi ve işlem denetimi yerleşiktir. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Eski bir ana bilgisayar uygulamasından başlatılabilen .NET çalışma zamanı yükleyicisi: işletim sistemine göre LTS/STS sürümünü otomatik seçip sessizce kurar; eski Windows ve Linux sürümlerini kapsar. | — |

> Rozetler her projenin birincil NuGet paketini gösterir; OPC için UA ve DA olmak üzere iki paket yan yana sunulur. Diğer tema, uzantı ve uydu paketleri ilgili NuGet sayfalarında listelenir. Tabloda listelenmeyen diğer bileşenler (Office uzantıları, çeşitli protokol sürücüleri, temalar vb.) [NewLifeX kuruluşunda](https://github.com/NewLifeX) ve [newlifex.com](https://newlifex.com) adresinde bulunabilir.

## Ekip

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

NewLife ekibi 2002 yılında kuruldu; yirmi yılı aşkın süredir .NET, nesnelerin İnterneti ve yapay zeka teknoloji ekosistemine odaklanıyor. Yaklaşık yüz açık kaynak projeye öncülük ediyor (ekosistem haritasında 48 ana proje yer alıyor) ve “öğrenmenin kıdemi olmaz — ustalık saygı kazandırır” ilkesini benimsiyor.

Açık kaynak projeleri enerji, lojistik ve kargo, sağlık, otomotiv elektroniği, endüstriyel kontrol, eğitim, sınır ötesi e-ticaret, kurumsal yönetim, internet, büyük veri ve yerli bilgi teknolojisi gibi sektörleri kapsıyor; bu sektörlere yazılım ve donanımı bütünleştiren çözümler sunuyor.

Açık kaynak bileşenleri NuGet'ten toplam <!--nuget-total:start-->6.97M<!--nuget-total:end--> kez indirildi (tüm ekosistem genelinde, 2026-12 itibarıyla).

Web sitesi: https://newlifex.com · Açık kaynak kuruluşu: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat Resmi Hesabı: 智能大石头 (takip etmek için tarayın)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisans

Bu proje [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) lisansı altında lisanslanmıştır © 2002-2026 NewLife Team. Özgürce kullanabilir, değiştirebilir ve yeniden dağıtabilirsiniz.

> Bu proje size yardımcı oluyorsa, lütfen Star verin, ekibinizle paylaşın veya Issue/PR yoluyla iyileştirme önerileri sunun.
