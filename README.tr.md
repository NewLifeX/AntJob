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

## Ekosistem Haritası

NewLife, bağımsız olarak sürümlenen açık kaynak projelerden oluşan katmanlı bir ekosistemdir. Aşağıdaki harita her NewLife deposunda birebir paylaşılır; her proje kendi deposuna ve birincil NuGet paketine bağlantı verir.

| Proje | Ne yapar | İndirmeler |
| --- | --- | --- |
| **Temel** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Günlük kaydı, yapılandırma, önbellek, ağ, serileştirme, zamanlama ve APM izleme. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Veri ara yazılımı: on milyarlar ölçeğinde tek tablolar, otomatik parçalama, okuma-yazma ayrımı, 10'dan fazla veritabanı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Yüksek performanslı ağ kitaplığı: tek makinede 1,77M pps / 14,5 Gbps (TCP 1KB, 2026-10), 4M uzun ömürlü TCP bağlantısı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | İstemci/sunucu uygulamaları ve IoT cihazları için protokol iletişimi ve RPC çerçevesi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | .NET uygulamalarını işletim sistemi artalan süreçleri olarak yükler: Windows hizmetleri ve Linux systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Konsol, web, API, hizmet, veri ve IoT projeleri için `dotnet new` proje şablonları. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Veri ve Mesajlaşma** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Mikrosaniye gecikmeli, saniyede milyonlarca işlem ve yerleşik ileti kuyrukları sunan Redis istemcisi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Apache RocketMQ ve Alibaba Cloud Message Queue için tamamen yönetilen RocketMQ istemcisi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Alibaba Cloud IoT bağlantısı dahil MQTT istemcisi ve sunucusu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | C# ile karma veritabanı: gömülü veya ağ üzerinden, ilişkisel, zaman serisi, ileti kuyruğu ve KV bir arada. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | NewLife veri yığını üzerine kurulu MySql sürücüsü ve yardımcı katmanı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | REST, WebSocket ve yerel RPC aktarımları sunan, yerel bağımlılığı olmayan tamamen yönetilen TDengine ADO.NET sürücüsü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Üçüncü taraf bağımlılığı olmayan saf C# Presto/Trino ADO.NET sürücüsü ve XCode ORM entegrasyonu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web ve Dağıtık** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Hızlı yönetim platformu çerçevesi: izinler, SSO, OAuth sunucusu ve CRUD iskeleti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube için ayrıştırılmış ön uç örneği: Swagger'lı WebAPI arka ucu ile React, Vue ve Blazor istemcileri. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Dağıtık hizmet platformu: düğüm yönetimi, APM, yapılandırma merkezi, kayıt defteri ve sürüm merkezi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Parçalama, yeniden deneme ve geri doldurma ile dağıtık görev ve gerçek zamanlı veri zamanlama platformu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **Yapay Zeka ve Görü** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 46 LLM sağlayıcısı için birleşik istemci ve kullanıma hazır bir web sohbet uygulaması olan ChatAI. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Tamamen yönetilen görüntüleme temeli: piksel modeli, kodek sözleşmeleri, çizim ve meta veriler, sıfır yerel bağımlılıkla. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Görü algoritmaları: NewLife.Imaging üzerinde OCR, barkodlar, nesne algılama ve yüz tanıma. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET için tablosal makine öğrenmesi: veritabanı tablolarını ve Excel sayfalarını dağıtılabilir tahmin ve sınıflandırma modellerine dönüştürün. | — |
| **Endüstriyel ve IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Protokol sözleşmelerini ve cihaz soyutlamalarını tanımlayan IoT standart kitaplığı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | NewLife.IoT üzerinde Modbus TCP/RTU/ASCII uygulaması. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | NewLife.IoT üzerinde Siemens PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | NewLife.IoT üzerinde Omron PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | NewLife.IoT üzerinde Mitsubishi Melsec PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Modbus TCP üzerine kurulu Schneider PLC iletişim sürücüsü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Endüstriyel veri erişimi için OPC istemcisi. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet bina otomasyonu protokol yığını. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Uzun menzilli IoT bağlantısı için LoRaWAN düşük güçlü geniş alan protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Ağ geçidi ve cihaz yönetimi sunan hafif açık kaynak IoT platformu. | — |
| **Araç Telematiği** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 araç konumlandırma protokolü: 70'ten fazla ileti gövdesi, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Ulaştırma yetkilileri için JT/T 809 platformlar arası protokol. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 araç içi video: RTP ayrıştırma, FLV/fMP4 yeniden çoğullama ve canlı akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Alan Bileşenleri** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Excel, Word, PPT, PDF ve 15'ten fazla belge biçimi için tek paket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformlar arası ses: kodekler, aygıt G/Ç, DSP, kapsayıcılar ve akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Video kodekleri, kapsayıcı biçimleri, çerçeve işleme ve akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Geokodlama ve koordinat dönüşümü ile Baidu, AMap, Tencent ve Tianditu üzerinde birleşik arabirim. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Çevrimdışı bellek eşlemeli veritabanı ve çevrimiçi API yedeği ile IPv4 coğrafi konumlandırma. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Yerleşik yıllık veriler ve ay festivali desteğiyle tamamen çevrimdışı çalışan Çin tatilleri ve telafi iş günleri tanımlama kitaplığı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Araçlar ve Ürünler** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Geliştirici araç kutusu: ağ, seri bağlantı noktası, şifreleme, regex, Modbus ve MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Birim testi uzantıları: test temel sınıfları, veri odaklı testler ve bağımlılık enjeksiyonu yardımcıları. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Kendi barındırılan Git kaynak kodu yönetim sistemi. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Daha eski bir ana bilgisayardan başlatıldığında eşleşen .NET çalışma zamanını otomatik olarak yükler. | — |

> Rozetler her projenin birincil paketini gösterir; tema, uzantı ve uydu paketleri ilgili NuGet sayfalarında listelenir. Burada listelenmeyen 30'dan fazla paket (FTP, Office uzantıları, protokol sürücüleri ve daha fazlası) [NewLifeX kuruluşunda](https://github.com/NewLifeX) ve [newlifex.com](https://newlifex.com) adresinde mevcuttur.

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

## Ekip

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

2002 yılında kurulan NewLife ekibi, yirmi yılı aşkın süredir .NET ve IoT ekosistemi üzerinde çalışıyor, yaklaşık 100 açık kaynak projeyi (bunlardan 44'ü bu haritanın çekirdeğindedir) sürdürüyor ve enerji, lojistik, sağlık, endüstriyel kontrol ile internet sektörlerine yazılım ve donanım entegre çözümler sunuyor. “Öğrenmenin kıdemi olmaz — ustalık saygı kazandırır” sözüyle yaşıyoruz.

Açık kaynak bileşenleri NuGet'ten <!--nuget-total:start-->6.48M<!--nuget-total:end--> kez indirildi (ekosistem genelinde, 2026-10 itibarıyla).

Web sitesi: https://newlifex.com · Açık kaynak kuruluşu: https://github.com/NewLifeX

<details>
<summary>WeChat Resmi Hesabı: 智能大石头 (takip etmek için tarayın)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisans

Bu proje [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) lisansı altında lisanslanmıştır © 2002-2026 NewLife Team. Özgürce kullanabilir, değiştirebilir ve yeniden dağıtabilirsiniz.

> Bu proje size yardımcı oluyorsa, lütfen Star verin, ekibinizle paylaşın veya Issue/PR yoluyla iyileştirme önerileri sunun.
