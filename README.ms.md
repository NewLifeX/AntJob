# NewLife.AntJob - Penjadualan Semut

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md)
<!-- lang:end -->

**AntJob** ialah platform penjadualan tugas teragih dan data masa nyata yang dibina sepenuhnya dalam .NET: sebarang kerja besar dipecahkan kepada kepingan masa/data selari, dihantar kepada nod pekerja elastik, dicuba semula apabila gagal dan dimainkan semula untuk backfill, dengan konsol web untuk pemantauan langsung.

Sumber terbuka: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Demo langsung (persekitaran dihoskan): [http://ant.newlifex.com](http://ant.newlifex.com/)  
> ⚠️ Terjemahan ini mungkin ketinggalan zaman; [English README](README.md) ialah versi muktamad.

**Kandungan**: [Mula Pantas](#mula-pantas) · [Ciri-ciri Utama](#ciri-ciri-utama) · [Peta Ekosistem](#peta-ekosistem) · [Dokumentasi](#dokumentasi) · [Menyumbang](#menyumbang) · [Pasukan](#pasukan) · [Lesen](#lesen)

## Mula Pantas

### Pemasangan

```bash
dotnet add package NewLife.AntJob
```

### Templat (disyorkan)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Contoh minimum

Kod sumber berikut terletak dalam [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Cipta projek .NET Core 3.1+ dan rujuk AntJob daripada NuGet. Bina satu Scheduler dan konfigurasikan penyedia rangkaian.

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

Tambah pengendali kerja berjadual pertama:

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

Pengendali kerja mesti mewarisi `Handler` dan mengatasi `Execute` untuk melaksanakan logik perniagaan. Nilai Time dan Step yang ditetapkan dalam pembina hanya digunakan untuk pendaftaran pertama; perubahan kemudian dibuat dalam konsol.

Atau gunakan pengendali kerja berjadual tak segerak:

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

### Jalankan

Pada larian pertama, ia cuba menyambung secara automatik ke `tcp://127.0.0.1:9999` dan `tcp://ant.newlifex.com:9999` (aktif/standby), berdasarkan konfigurasi `AntSetting`. Jika `Server` dikonfigurasikan dengan alamat `http(s)://`, ia bertukar secara automatik ke saluran HTTP dan menerima pemberitahuan hiliran melalui WebSocket.

Contoh log:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Konsol web dan set semula

Sebarkan AntJob.Web (IIS / Kestrel / Docker) dan kemudian tukar tetapan Server klien supaya menunjuk ke alamat perkhidmatannya. AntServer berasingan tidak diperlukan:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Selepas klien log masuk, ia mewujudkan sambungan WebSocket `/AntJob/Notify` yang berkekalan melalui denyutan jantung HTTP untuk menerima pemberitahuan perubahan kerja dan ketibaan mesej; apabila WebSocket tidak tersedia, ia masih berfungsi mengikut selang pengundian. Sebaik sahaja kerja didayakan dalam konsol, pusat penjadualan menghiris tugas mengikut titik masa dan menghantarnya: anda boleh melihat butiran tugas, mencuba semula ralat dan set semula tugas secara kelompok untuk mengira semula sejarah. Jalankan beberapa Agent untuk penskalaan mendatar — mana-mana tugas tertentu dilaksanakan oleh tepat satu nod, dan kegagalan dicuba semula mengikut dasar.

### Penjadualan fail setempat sahaja

Apabila `NetworkJobProvider` tidak dikonfigurasikan, penyedia setempat lalai digunakan, yang sesuai untuk penyahpepijatan luar talian pada satu mesin.

### Docker (ilustrasi)

> Tiada imej rasmi disediakan lagi; anda boleh membungkusnya dalam organisasi anda:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Topologi penggunaan

| Topologi | Penerangan |
| --- | --- |
| Instans tunggal | Web + Server + JobApp pada mesin yang sama untuk pembangunan dan ujian |
| Ketersediaan tinggi dua pusat | Dua alamat pusat penjadualan dipisahkan dengan koma (aktif/standby), dengan pemindahan kegagalan klien automatik |
| Kluster berbilang pelaksanaan | Beberapa nod pelaksanaan, dikelompokkan mengikut perniagaan atau beban, bersambung ke pusat penjadualan bersatu |
| Hibrid | Dua pusat + berbilang nod pelaksanaan dalam pengeluaran; kluster berasingan untuk ujian/pementasan |

## Ciri-ciri Utama

AntJob menggunakan idea “semut mengangkut rumah” untuk memecahkan sebarang tugas besar kepada bahagian kecil yang boleh berjalan secara selari. Idea ini lahir di Lujiazui, Shanghai, semasa krisis kewangan 2008, sebagai tindak balas kepada keperluan mendesak institusi kewangan untuk analisis data berkos rendah dan berkecekapan tinggi. Sistem setanding termasuk XxlJob, Quartz, Hangfire, Airflow (dalam sesetengah senario) dan kluster skrip berjadual binaan sendiri; AntJob menekankan “pengirisan data/masa + cubaan semula + berbilang mod bersatu” dan integrasi tidak mengganggu dengan ekosistem .NET sedia ada perusahaan, disahkan oleh penjadualan berskala trilion dan puluhan bilion rekod pembersihan data.

<details>
<summary><b>Kes Penggunaan Tipikal</b> (4)</summary>

| Senario | Mengapa AntJob sesuai |
| --- | --- |
| Log / pesanan / transaksi / data peranti berskala besar | Pengekstrakan berterusan dan pengiraan masa nyata ke atas set data yang sentiasa membesar |
| Pengagregatan bergolek mengikut tetingkap masa | Tetingkap saat / minit / jam / hari / Cron tersuai dikira kepingan demi kepingan |
| Backfill dan pengiraan semula data | Julat sejarah boleh ditetapkan semula dan dimainkan semula tanpa menjejaskan tetingkap langsung |
| Pemprosesan kelompok berkonkurensi tinggi | Diagihkan merentas pusat data dengan bilangan nod elastik |

</details>

<details>
<summary><b>Keupayaan Teras</b> (11)</summary>

| Keupayaan | Apa yang anda peroleh |
| --- | --- |
| Berbilang mod penjadualan | Masa, tetingkap data, mesej, Cron, pernyataan SQL dan skrip dinamik C# |
| Pengirisan masa/data kerja | Turun ke butiran peringkat saat, dengan mengejar ketinggalan, backfill dan set semula kelompok |
| Penghantaran tugas yang boleh dipercayai | Cubaan semula tertunda automatik apabila gagal, bertoleransi terhadap kegagalan kebergantungan sementara |
| Kluster elastik | Nod pelaksanaan tanpa keadaan secara semula jadi yang boleh berkembang atau mengecil pada bila-bila masa |
| Protokol komunikasi | HTTP REST + pemberitahuan hiliran WebSocket (lalai disyorkan), serasi dengan RPC TCP NewLife.Remoting |
| Pemantauan visual | Konsol web untuk lengkung kerja masa nyata, status tugas dan nod dalam talian |
| Panel kerja | Pelarasan parameter dinamik serta statistik masa jalan daripada konsol |
| Penyedia boleh pasang | Pelaksanaan `IJobProvider` untuk sumber rangkaian, fail dan setempat tersuai |
| Kebergantungan ringan | Teras bergantung pada ekosistem NewLife sendiri (pengelogan, konfigurasi, penjejakan), mengurangkan kerumitan luaran |
| Merentas platform dan berbilang TFM | Daripada .NET Framework 4.5 hingga .NET 8/9 |
| Penamaan kuat dan keserasian jangka panjang | Memudahkan penggunaan persendirian perusahaan dan pembungkusan sekunder |

</details>

<details>
<summary><b>Mod Penjadualan</b> (5)</summary>

| Mod | Kes penggunaan, butiran dan medan utama |
| --- | --- |
| Masa / Cron | Tugas berkala umum pada butiran saat hingga Cron, dipacu oleh `Job.Time` / `Cron`; ungkapan Cron menggantikan selang tetap Start+Step |
| Data (tetingkap masa) | Memproses data yang baru ditambah mengikut kepingan masa (saat hingga tetingkap mana-mana), dipacu oleh Start / End; tetingkap yang hilang diisi secara automatik, ideal untuk pengiraan bergolek ke atas jadual jurnal dan log |
| Mesej | Mod dipacu mesej pasif dan masa nyata: `Body` mesej tolakan/baris gilir luaran menjadi tugas |
| SQL / dipacu data | Mengimbas jadual data dan menghirisnya mengikut kunci utama/masa (kelompok); komponen sambungan yang sering digunakan untuk backfill sejarah atau migrasi pukal |
| Skrip dinamik C# | Eksperimen pantas dan kemas kini panas untuk logik kecil; skrip dikompilkan dan dilaksanakan pada masa jalan, tertakluk kepada had kebenaran/sandbox |

</details>

<details>
<summary><b>Seni Bina dan Modul Teras</b> (9)</summary>

| Komponen | Tanggungjawab |
| --- | --- |
| AntJob.Server | Logik pelayan pusat penjadualan: metadata Job & Task, pengirisan, penugasan dan dasar cubaan semula |
| AntJob.Web | Platform pengurusan visual yang dibina di atas NewLife.Cube: pengasingan App berbilang penyewa, kebenaran, pemantauan |
| AntJob (pustaka) | SDK klien: abstraksi Scheduler dan Handler, komunikasi rangkaian, pembalut konteks |
| AntJob.Extensions | Jenis penjadualan lanjutan: SqlMessage, DataHandler, MessageHandler, CSharpHandler, dsb. |
| Samples | Projek contoh (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Enjin penjadualan teras yang mengurus kitaran hayat pengendali dan penghantaran tugas |
| Handler | Kelas asas untuk modul perniagaan; setiap modul melaksanakan `Execute` / `ExecuteAsync` |
| IJobProvider | Penyedia sumber tugas yang menyokong sumber rangkaian, setempat dan tersuai |
| JobContext | Persekitaran pelaksanaan dan keadaan satu tugas, termasuk statistik dan pembantu pengelogan |

</details>

<details>
<summary><b>Kebolehpercayaan dan Konsistensi</b> (6)</summary>

| Jaminan | Cara ia berfungsi |
| --- | --- |
| Penugasan tugas atomik | ID tugas tertentu diperoleh oleh tepat satu nod |
| Mesin keadaan | Sedia -> Memproses -> Selesai / Ralat / Dibatalkan |
| Cubaan semula automatik | Tugas yang gagal dicuba semula selepas kelewatan (1 minit secara lalai), sehingga N kali (boleh dikonfigurasi) |
| Mekanisme set semula | Set semula kelompok bagi julat sejarah untuk pengiraan semula (backfill / pembetulan) |
| Idempotensi | Logik perniagaan patut melaksanakan penulisan idempoten berdasarkan kunci utama/tetingkap masa |
| Denyutan jantung dan jadual dalam talian | Pengesanan masa nyata nod dalam/luar talian, menyokong penskalaan elastik |

</details>

<details>
<summary><b>Konfigurasi</b> (7)</summary>

| Tetapan | Maksud |
| --- | --- |
| `Server` | Alamat pusat penjadualan. `http(s)://` menggunakan saluran HTTP + WebSocket, `tcp://` menggunakan saluran serasi RPC, cth. `https://a.example.com,https://b.example.com` atau `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Bukti kelayakan pengasingan aplikasi, didaftarkan secara automatik atau diedarkan secara manual |
| `Debug` | Suis nyahpepijat yang mengeluarkan log lebih terperinci |
| `UseRegistry` | Sama ada hendak menyelesaikan alamat perkhidmatan melalui daftar Stardust (lalai true); set kepada false apabila menyambung terus melalui gerbang |
| `MessageIdlePeriod` | Tempoh permintaan melahu untuk kerja jenis mesej dalam saat (lalai 15); pemberitahuan mesej melalui saluran HTTP membangunkannya serta-merta |
| Pangkalan data | Sambungan pihak Web/Server mencipta jadual secara automatik melalui kejuruteraan songsang XCode |
| Integrasi Stardust | Keupayaan daftar, APM dan pusat konfigurasi pilihan untuk pihak Web/Server |

</details>

<details>
<summary><b>Mekanisme Sambungan</b> (6)</summary>

| Mekanisme | Cara menggunakan |
| --- | --- |
| Pengendali tersuai | Warisi `Handler`, atasi `Execute(JobContext ctx)` dan kembalikan bilangan item yang berjaya diproses |
| Penyedia sumber data tersuai | Laksanakan `IJobProvider` (contohnya Kafka / Redis Stream / REST) |
| Penjadualan mesej | `MessageHandler` menukar sebarang badan mesej menjadi tugas |
| SQL / dipacu data | `SqlMessage` + `DataHandler` mengimbas dan menghiris data |
| Skrip dinamik | `CSharpHandler` membolehkan percubaan dan kesilapan pantas melalui skrip (hadkan kebenaran dalam pengeluaran) |
| Pembungkusan berasaskan pemalam | Penamaan kuat dan sokongan berbilang TFM membolehkan pengendali berada dalam himpunan berasingan dan dipasang panas |

</details>

<details>
<summary><b>Prestasi dan Perancangan Kapasiti</b> (7)</summary>

| Perkara | Panduan |
| --- | --- |
| Jumlah kepingan setiap kerja | Sehingga puluhan bilion rekod sejarah tugas, bergantung pada kapasiti pangkalan data |
| Daya pemprosesan setiap nod | Bergantung pada logik perniagaan pengendali; overhed penjadualan rangka kerja adalah minimum (kawalan penjadualan dalam memori) |
| Tekanan GC | Kolam objek dan cache digunakan secara dalaman, memanfaatkan pengoptimuman NewLife.Core |
| Butiran kepingan | Kekalkan sederhana; kepingan terlalu halus meningkatkan overhed metadata penjadualan |
| Tekanan pangkalan data | Gunakan I/O kelompok atau caching untuk mengurangkan beban pangkalan data |
| Tetingkap pengiraan besar | Utamakan mod Data dengan gelung sub-tetingkap |
| Skala terbukti | Penghantaran besar-besaran SMS dana, 6 bilion baris dihiris daripada satu jadual, 12 juta pesanan ekspres sehari, puluhan bilion rekod pembersihan data dan penjadualan tahunan berskala trilion |

</details>

<details>
<summary><b>Konsep Teras</b> (5)</summary>

| Konsep | Maksud |
| --- | --- |
| Job | Konfigurasi kerja: masa/langkah/Cron/mod/had konkurensi, dsb. |
| Task | Unit pelaksanaan terkecil selepas kerja dijadikan contoh, dengan titik masa atau selang dan badan mesej |
| Handler | Pembawa logik perniagaan yang kitaran hayatnya diurus oleh Scheduler |
| JobContext | Konteks pelaksanaan satu tugas, termasuk Task, statistik dan pembantu pengelogan |
| IJobProvider | Penyedia sumber tugas (rangkaian/setempat/tersuai) |

</details>

<details>
<summary><b>Perbandingan dengan Penjadual Lain</b> (4)</summary>

| Sistem | Perbezaan AntJob |
| --- | --- |
| Quartz.NET | Pustaka penjadualan/Cron tulen; AntJob menambah pengirisan data/mesej, pengiraan semula dan penserpihan kluster yang mudah |
| Hangfire | Kerja latar belakang berterusan; AntJob memberi tumpuan kepada pengirisan masa/data berterusan dan bukannya baris gilir tugas sekali sahaja |
| XXL-JOB | Ekosistem Java; AntJob ialah .NET asli dengan berbilang mod bersatu dan skrip dinamik |
| Airflow | Orkestrasi DAG; AntJob lebih ringan dan menumpukan pemprosesan tetingkap berfrekuensi tinggi, serta boleh melengkapkan Airflow |

</details>

<details>
<summary><b>Soalan Lazim</b> (5)</summary>

| Soalan | Jawapan |
| --- | --- |
| Mengapa kerja dihentikan secara lalai selepas pendaftaran? | Untuk mengelakkan banyak permulaan sebelum parameter dikonfigurasikan; dayakannya secara manual dalam konsol Web |
| Bagaimana untuk mengira semula data sebulan? | Tukar masa mula dalam panel kerja, set semula julat masa yang ditentukan, atau pilih tugas secara kelompok dan set semula |
| Adakah tugas yang gagal menyekat tugas berikutnya? | Tidak; tugas yang gagal dicuba semula dengan kelewatan sementara tetingkap lain terus dijadualkan |
| Bolehkah saya menggunakan HTTP/WebSocket sahaja? | Ya. Tetapkan `Server` kepada alamat `http://` atau `https://` dan klien secara automatik menggunakan HTTP REST + pemberitahuan WebSocket tanpa AntServer berasingan; alamat `tcp://` mengekalkan saluran serasi RPC |
| Bagaimana untuk mengehadkan risiko skrip? | Lumpuhkan CSharpHandler yang tidak digunakan, atau asingkannya dalam proses berasingan dengan konfigurasi keistimewaan minimum |

</details>

<details>
<summary><b>Kemajuan Naik Taraf v4</b> (5)</summary>

| Perkara | Status |
| --- | --- |
| Akses HTTP | Selesai: AntWeb menyediakan perkhidmatan penjadualan, AntServer tidak diperlukan; pemberitahuan hiliran WebSocket disertakan dengan saluran HTTP |
| Penjadualan berjadual dipertingkat | Selesai: ungkapan Cron disokong, secara beransur-ansur menggantikan langkah Start+Step tetap |
| Tugas pra-jana | Dirancang: laksana tepat pada masa (peningkatan ketepatan, untuk dinilai) |
| Kelewatan tugas aktif | Selesai: minta kelewatan semasa pelaksanaan tanpa mengiranya sebagai kegagalan |
| Lebih banyak mod penjadualan | Dirancang: AntAgent biasa, menggabungkan penjadualan SQL / penjadualan C#, dengan mod pengekstrakan dan tolakan menyusul |

</details>

<details>
<summary><b>Peta Jalan Selepas v4</b> (4)</summary>

| Perkara | Penerangan |
| --- | --- |
| API kelewatan tugas aktif | Nilaikan kelewatan semasa pelaksanaan dan jalankan kemudian tanpa mengiranya sebagai ralat |
| Saluran amaran boleh pasang | E-mel / Webhook / WeCom dan saluran lain |
| Eksport metrik pemantauan | Eksport berbilang dimensi untuk Prometheus / OpenTelemetry |
| Lapisan DAG pilihan | Orkestrasi DAG / kebergantungan selepas teras stabil |

</details>

### Gambar rajah seni bina

Topologi komponen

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

Aplikasi kerja (melaksanakan IJob)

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

Seni bina induk/hamba pusat penjadualan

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

## Peta Ekosistem

NewLife ialah ekosistem berlapis yang terdiri daripada projek sumber terbuka berversi secara bebas. Peta di bawah dikongsi secara verbatim oleh setiap repositori NewLife; setiap projek memaut ke repositorinya dan pakej NuGet utamanya.

| Projek | Fungsi | Muat Turun |
| --- | --- | --- |
| **Asas** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Pengelogan, konfigurasi, cache, rangkaian, serialisasi, penjadualan dan penjejakan APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware data: jadual tunggal pada skala puluhan bilion, penserpihan automatik, pemisahan baca-tulis, 10+ pangkalan data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Pustaka rangkaian berprestasi tinggi: 1.77 juta pps / 14.5 Gbps pada satu mesin (TCP 1KB, 2026-10), 4 juta sambungan TCP jangka panjang. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikasi protokol dan rangka kerja RPC untuk aplikasi klien/pelayan dan peranti IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Memasang aplikasi .NET sebagai daemon OS: perkhidmatan Windows dan systemd Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Templat projek `dotnet new` untuk projek konsol, web, API, perkhidmatan, data dan IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data & Pemesejan** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klien Redis dengan kependaman mikrosaat, berjuta operasi/s dan baris gilir mesej terbina dalam. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Klien RocketMQ terurus sepenuhnya untuk Apache RocketMQ dan Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klien dan pelayan MQTT, termasuk kesambungan Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Pangkalan data hibrid dalam C#: terbenam atau berangkaian, relasional, siri masa, baris gilir mesej dan KV dalam satu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pemacu MySql dan lapisan pembantu yang dibina di atas timbunan data NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pemacu ADO.NET TDengine terurus sepenuhnya dengan pengangkutan REST, WebSocket dan RPC asli, tanpa kebergantungan asli. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pemacu ADO.NET Presto/Trino C# tulen tanpa kebergantungan pihak ketiga dan integrasi ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Teragih** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Rangka kerja platform pentadbir pantas: kebenaran, SSO, pelayan OAuth dan perancah CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Contoh bahagian hadapan terpisah untuk Cube: bahagian belakang WebAPI dengan Swagger serta klien React, Vue dan Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Platform perkhidmatan teragih: pengurusan nod, APM, pusat konfigurasi, pendaftaran dan pusat pelepasan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform penjadualan tugas teragih dan data masa nyata dengan penserpihan, cubaan semula dan backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & Penglihatan** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Klien bersatu untuk 46 penyedia LLM serta ChatAI, aplikasi sembang web sedia guna. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Asas pengimejan terurus sepenuhnya: model piksel, kontrak codec, lukisan dan metadata tanpa kebergantungan asli. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algoritma penglihatan: OCR, kod bar, pengesanan objek dan pengecaman wajah di atas NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Pembelajaran mesin jadual untuk .NET: tukar jadual pangkalan data dan helaian Excel menjadi model ramalan dan pengelasan yang boleh diguna pakai. | — |
| **Industri & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Pustaka piawai IoT yang mentakrifkan kontrak protokol dan abstraksi peranti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Pelaksanaan Modbus TCP/RTU/ASCII di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokol PLC Siemens di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokol PLC Omron di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokol PLC Mitsubishi Melsec di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Pemacu komunikasi PLC Schneider yang dibina di atas Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klien OPC untuk capaian data industri. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Timbunan protokol automasi bangunan BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokol luas kawasan berkuasa rendah LoRaWAN untuk kesambungan IoT jarak jauh. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Platform IoT sumber terbuka ringan dengan pengurusan gerbang dan peranti. | — |
| **Telematik Kenderaan** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokol kedudukan kenderaan JT/T 808: 70+ badan mesej, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokol platform-ke-platform JT/T 809 untuk pihak berkuasa pengangkutan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video dalam kenderaan JT/T 1078: penghuraian RTP, remux FLV/fMP4 dan penstriman langsung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponen Domain** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Satu pakej untuk Excel, Word, PPT, PDF dan 15+ format dokumen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Audio merentas platform: codec, I/O peranti, DSP, kontena dan penstriman. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, format kontena, pemprosesan bingkai dan penstriman. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Antara muka bersatu untuk Baidu, AMap, Tencent dan Tianditu dengan geokod dan penukaran koordinat. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokasi IPv4 dengan pangkalan data terpeta memori luar talian dan API dalam talian sebagai sandaran. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Pustaka pengenalpastian cuti China dan hari bekerja larasan dengan data tahunan terbina dalam dan sokongan perayaan lunar, sepenuhnya luar talian. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Alat & Produk** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Kotak alat pembangun: rangkaian, port bersiri, kripto, regex, Modbus dan MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Sambungan ujian unit: kelas asas ujian, ujian dipacu data dan pembantu suntikan kebergantungan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sistem pengurusan kod sumber Git yang dihoskan sendiri. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Memasang runtime .NET yang sepadan secara automatik apabila dilancarkan daripada hos lama. | — |

> Lencana menunjukkan pakej utama setiap projek; pakej tema, sambungan dan satelit disenaraikan pada halaman NuGet masing-masing. 30+ pakej yang tidak disenaraikan di sini (FTP, sambungan Office, pemacu protokol dan banyak lagi) tersedia di bawah [organisasi NewLifeX](https://github.com/NewLifeX) dan di [newlifex.com](https://newlifex.com).

## Dokumentasi

| Dokumen | Penerangan |
| --- | --- |
| [Keperluan](Doc/需求文档.md) | Visi, matlamat teras, keperluan fungsi bagi 7 modul utama dan senarai tertunda |
| [Senarai ciri](Doc/功能清单.md) | Penjejakan status tiga dimensi pelaksanaan/ujian/komen bagi 85 ciri (termasuk semakan pemisahan wajib) |
| [Seni bina](Doc/架构设计.md) | Seni bina berlapis, tanggungjawab komponen teras, gambar rajah jujukan proses utama, keputusan reka bentuk |
| [Penggunaan HTTP dan WebSocket](Doc/HTTP与WebSocket部署.md) | Konfigurasi gerbang, siaran Redis, langkah migrasi dan senarai semak penyelesaian masalah |
| [Penanda aras komponen teras](Doc/Benchmark/核心组件性能测试.md) | Data penanda aras dan nasihat penalaan untuk ungkapan masa, penggantian templat dan penghuraian serpihan SQL |

- Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Demo langsung: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Peraturan README berbilang bahasa: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Menyumbang

### Bina dan uji

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` membina, menjalankan ujian dan menyemak penyetempatan serta suis bahasa README
- Semakan README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` dan `pwsh -File check-readme-structure.ps1`
- Penanda aras: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Susun atur repositori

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

### Pelepasan

Tolak tag berawalan `v` (contohnya `v5.0.2026.1024`) untuk mencetuskan `.github/workflows/publish.yml`. Aliran kerja membungkus `AntJob`, `AntJob.Extensions` dan `AntJob.Web`, menerbitkannya ke NuGet.org dan GitHub Packages, dan mencipta GitHub Release yang notanya diambil daripada bahagian `ChangeLog.md` yang sepadan (aset termasuk nupkg dan snupkg). Larian manual hanya menerbitkan pakej dan tidak mencipta Release. Commit yang menyentuh `AntJob/` atau `AntJob.Extensions/` pada master juga menghasilkan pakej beta melalui `publish-beta.yml`.

### Maklum balas

- Sebelum menghantar, pastikan `dotnet build` dan ujian berkaitan lulus; ikut gaya kod repositori.
- Laporkan pepijat dan cadangan melalui [Issue](https://github.com/NewLifeX/AntJob/issues); Star dan PR dialu-alukan.

## Pasukan

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Ditubuhkan pada 2002, pasukan NewLife telah menghabiskan lebih dua dekad dalam ekosistem .NET dan IoT, menyelia hampir 100 projek sumber terbuka (44 daripadanya teras kepada peta ini), dan menyampaikan penyelesaian perisian serta perkakasan bersepadu untuk industri tenaga, logistik, penjagaan kesihatan, kawalan industri dan internet. Kami berpegang pada moto "ilmu tiada pangkat — penguasaan meraih penghormatan".

Komponen sumber terbuka telah dimuat turun <!--nuget-total:start-->6.48M<!--nuget-total:end--> kali daripada NuGet (seluruh ekosistem, setakat 2026-10).

Laman web: https://newlifex.com · Organisasi sumber terbuka: https://github.com/NewLifeX

<details>
<summary>Akaun Rasmi WeChat: 智能大石头 (imbas untuk mengikuti)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lesen

Projek ini dilesenkan di bawah [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. Anda boleh menggunakannya, mengubah suai dan mengedarkannya semula secara bebas.

> Jika projek ini membantu anda, dialu-alukan untuk memberi Star, berkongsi dengan pasukan anda atau memberikan cadangan penambahbaikan melalui Issue/PR.
