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

## Peta Ekosistem

Ekosistem NewLife disusun secara berlapis mengikut kebergantungan, dan setiap projek mempunyai versi serta kitaran pelepasan tersendiri. Peta di bawah dikongsi secara verbatim oleh setiap repositori NewLife; setiap projek dipautkan kepada repositori kod dan pakej NuGet yang sepadan.

| Projek | Fungsi | Muat Turun |
| --- | --- | --- |
| **Asas** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Pustaka teras asas ekosistem NewLife: menyediakan pengelogan, konfigurasi, cache, rangkaian, serialisasi, penjadualan dan penjejakan APM secara bersatu, dengan prestasi tinggi serta peruntukan memori yang rendah. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware data .NET berprestasi tinggi: menyokong jadual tunggal berskala puluhan bilion melalui cache berbilang peringkat, pecahan jadual dan pangkalan data automatik serta pertanyaan berjenis kuat, dan serasi dengan puluhan pangkalan data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Pustaka komunikasi rangkaian .NET berprestasi tinggi, menyokong TCP/UDP dan protokol SRMP; diukur pada satu mesin mencapai 1.77 juta pps dan 4 juta sambungan berterusan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Rangka kerja komunikasi jauh .NET yang bersatu: menggunakan SRMP, HTTP dan WebSocket untuk RPC, tolakan penstriman, penghantaran arahan peranti dan kemas kini automatik. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Rangka kerja perkhidmatan rentas platform untuk aplikasi .NET yang berjalan lama: memasang program sebagai perkhidmatan sistem dan menyediakan pengurusan mula dan henti, pemantauan, mula semula serta pemulihan kendiri secara bersatu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Set templat dotnet new untuk projek NewLife: merangkumi panel pentadbir, WebApi, lapisan data, tugas latar belakang, daemon sistem dan perkhidmatan rangkaian. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Storan Data & Pemesejan** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klien Redis .NET berprestasi tinggi: kependaman tahap mikrosaat, kolam sambungan dan baris gilir mesej terbina dalam, serta serasi dengan Redis Alibaba Cloud, Tencent Cloud dan Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Klien RocketMQ .NET terurus sepenuhnya: menyokong akses dua protokol Remoting dan gRPC, sifar kebergantungan pihak ketiga, serta serasi dengan Apache RocketMQ dan pelbagai perkhidmatan baris gilir mesej awan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Pelaksanaan protokol MQTT tanpa kebergantungan pihak ketiga: pakej yang sama menyediakan klien dan Broker, merangkumi versi 3.1 hingga 5.0, dengan kluster, jambatan dan enjin peraturan terbina dalam. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Pangkalan data hibrid C# tulen: beroperasi dalam mod terbenam atau berangkaian, dengan satu enjin menggabungkan pangkalan data relasional, siri masa, baris gilir mesej dan storan nilai kunci; menyalin folder sudah cukup untuk sandaran dan migrasi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pemacu ADO.NET MySQL C# tulen tanpa kebergantungan pihak ketiga: meningkatkan daya pemprosesan melalui penulisan kelompok berpaip dan async hujung ke hujung, serta menyokong XCode dan EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pemacu ADO.NET TDengine C# tulen: memilih REST, WebSocket atau RPC asli secara automatik berdasarkan alamat; dua yang pertama tidak memerlukan pustaka dinamik tempatan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pemacu ADO.NET C# tulen tanpa kebergantungan pihak ketiga: satu pakej serasi dengan PrestoDB dan Trino, mengutamakan keserasian dengan XCode serta menyokong EF Core/EF6 baca sahaja. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Teragih** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infrastruktur pembangunan pantas panel pentadbir .NET: hanya dengan mentakrifkan entiti, panel pentadbir dengan kebenaran pengguna dan API standard terus tersedia; SSO, pelayan OAuth dan keupayaan berbilang penyewa terbina dalam. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Kulit hadapan Vue 3 + Element Plus untuk Cube: selepas backend mentakrifkan pengawal dan metadata medan, halaman CRUD siap guna terus diperoleh; menyokong tindih ganti separa dan pemasangan mikro-frontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Kulit hadapan React 19 + Ant Design 6 untuk Cube: menjana senarai dan borang mengikut metadata medan backend; bersama NewLife.Cube, cukup dengan mengimport pakej untuk memperoleh panel pentadbir yang lengkap. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Menggabungkan pendaftaran dan penemuan, konfigurasi, pemantauan, pelepasan serta gerbang aplikasi teragih dalam satu platform; aplikasi hanya perlu menambah dua baris kod dan setiap nod memasang satu ejen untuk menyertainya. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform penjadualan tugas teragih dan pengiraan data masa nyata .NET tulen: memecahkan tugas besar kepada serpihan selari, mencuba semula secara automatik apabila gagal, dan pihak perniagaan hanya perlu menulis satu Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, Antara Muka & Penglihatan** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Pustaka asas AI sumber terbuka untuk .NET: menggunakan antara muka bersatu IChatClient untuk menyambung 47 pembekal perkhidmatan model, serta menyediakan panggilan fungsi, MCP, multimodal dan keupayaan berbilang agen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Sistem dialog Web standard sumber terbuka dan gerbang AI berasaskan NewLife.AI: menyediakan dialog berbilang model, pengurusan kemahiran dan penggunaan, serta boleh digunakan secara berasingan atau disematkan dalam ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Pustaka asas imej .NET terurus sepenuhnya: mampu melakukan pengekodan dan penyahkodan berbilang format, pemprosesan piksel serta pemaparan 2D tanpa komponen grafik sistem, dan menyokong NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Rangka kerja antara muka rentas platform untuk HMI kawalan industri, papan pemuka pemantauan dan pejabat dalam ekosistem inovasi teknologi domestik: menyediakan pokok antara muka, susun atur, gaya dan penghalaan input secara terurus sepenuhnya, dengan jambatan natif diutamakan dan lukisan kendiri sebagai sandaran. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Pustaka pemahaman visual untuk .NET: menukar piksel menjadi hasil teks, kod bar, objek dan wajah yang boleh dicari serta digunakan untuk membuat keputusan; enjin pengecaman boleh diganti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Pustaka pembelajaran mesin untuk data berjadual dan data aliran .NET: menggunakan empat langkah iaitu pengambilan data, latihan, penyimpanan dan ramalan untuk menjadikan jadual perniagaan sebagai model yang sedia untuk digunakan, serta menggunakan ONNX untuk menggunakan semula hasil latihan luaran. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Perindustrian & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Pustaka standard IoT: mentakrifkan antara muka pemacu, model objek dan kontrak pengangkutan yang bersatu, memisahkan platform IoT daripada pemacu perkakasan, serta menyediakan pemacu umum seperti port bersiri, TCP dan HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Pustaka protokol Modbus untuk industri: menyediakan kedua-dua hujung induk dan hamba, merangkumi 19 kod fungsi dan pengangkutan TCP/UDP/RTU/ASCII, serta menyokong pengumpulan kelompok dengan menggabungkan alamat berturutan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Pustaka protokol S7 Siemens: akses terurus sepenuhnya kepada siri S7-200 hingga S7-1500 dan lain-lain, menyokong baca tulis zon DB dan kawasan input/output, dengan simulator PLC terbina dalam serta boleh digunakan sebagai pemacu standard IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Pustaka protokol PLC Omron: menggunakan FINS/TCP, FINS/UDP dan HostLink untuk merangkumi model antara muka rangkaian dan port bersiri, dengan sifar kebergantungan pihak ketiga untuk baca tulis kawasan memori dan pemantauan peranti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Pustaka komunikasi PLC Mitsubishi: menggunakan FxLinks port bersiri serta bingkai Ethernet MC dan SLMP untuk merangkumi siri FX, Q, iQ-R dan lain-lain; terurus sepenuhnya dan tidak bergantung pada pustaka lesen komersial. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Pemacu komunikasi PLC Schneider: menghuraikan alamat asli seperti %MW, %M, %I dan %QW berdasarkan Modbus TCP, dengan baca tulis gaya tag dan penukaran jenis automatik yang menyembunyikan butiran protokol. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Pemacu protokol OPC UA dan OPC DA: menyatukan kedua-dua jenis pelayan OPC ke dalam antara muka baca tulis titik IoT, mengembalikan hasil dengan kod kualiti dan cap masa, untuk kawalan proses serta pengumpulan data pembuatan. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Timbunan protokol pengautomatan bangunan BACnet/IP: melaksanakan penemuan peranti, baca tulis sifat, langganan perubahan COV dan pengendalian penggera secara terurus sepenuhnya; menyediakan klien dan pelayan, serta boleh digunakan sebagai pemacu platform IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Timbunan penuh pelayan rangkaian dan aplikasi LoRaWAN: dilaksanakan dalam C# tulen, menyambung gerbang Semtech serta melengkapkan penyertaan rangkaian OTAA/ABP, penjadualan pautan bawah Class A/C dan penyimpanan data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Platform IoT ringan dan gerbang tepi: mengumpul data peranti di arah selatan menggunakan pemacu NewLife.IoT, melaporkan dan menghantar arahan kawalan di arah utara melalui HTTP/MQTT, serta boleh dijadikan perancah untuk platform tersuai. | — |
| **Telematik Kenderaan** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Rantaian penuh lokasi dan pemantauan kenderaan JT/T 808: merangkumi tiga versi protokol 2011/2013/2019 dan lebih 70 badan mesej, disertakan gerbang TCP, pengurusan Web dan perkhidmatan penggunaan data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokol interkoneksi platform standard JT/T 809: menyediakan klien dan pelayan untuk platform pengawalseliaan pengangkutan peringkat atasan dan bawahan, menyokong penyulitan pautan, serta merangkumi tiga versi mesej perniagaan 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protokol video dalam kenderaan JT/T 1078: menghuraikan RTP dan menukar pembungkusan kepada FLV/fMP4, menyediakan capaian TCP/UDP, siaran langsung dan main semula rakaman melalui HTTP/WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponen Domain** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Pustaka dokumen pejabat sumber terbuka untuk .NET: membaca dan menulis format Excel, Word, PPT dan PDF secara bersatu dengan sifar kebergantungan luaran, serta menyediakan snapshot struktur dan tampalan berlabuh untuk penyuntingan AI. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Pustaka pemprosesan audio rentas platform untuk .NET: mengutamakan pelaksanaan terurus sepenuhnya untuk pengekodan dan penyahkodan, DSP, prapemprosesan pertuturan serta baca tulis kontena, dengan rantaian isyarat yang boleh digabungkan secara bebas. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Pustaka video .NET untuk pemantauan IoT dan media penstriman masa nyata: menyusun pengekodan dan penyahkodan, kontena serta penghantaran strim melalui API peringkat bingkai, merangkumi senario video seperti ONVIF dan GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Menyatukan perkhidmatan geografi Baidu, AMap, Tencent, Tianditu dan lain-lain melalui satu set antara muka IMap, dengan penukaran koordinat dan pemutus litar berbilang kunci terbina dalam; pihak perniagaan boleh menukar pembekal tanpa mengubah kod. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Pustaka geolokasi IPv4 untuk pelayan: mod luar talian menggunakan carian binari memori terpeta untuk mengelakkan pemuatan keseluruhan jadual, mod dalam talian adalah pilihan dan disertai cache, fail data dikemas kini secara automatik. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Pustaka cuti China luar talian untuk kehadiran, jadual syif dan pengebilan: carta cuti dan hari bekerja ganti bagi tahun-tahun lepas terbina dalam, boleh mengunjur tahun hadapan, serta disertakan kalendar lunar dan 24 tempoh suria. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Alat & Produk** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Kotak alat luar talian rentas platform untuk pembangun dan operasi: mengintegrasikan penjanaan kod, penyahpepijatan rangkaian dan peranti industri, penyulitan serta penyahsulitan, regex dan pemprosesan teks, dan keupayaan biasa yang lain. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Pustaka kawalan susunan pelaksanaan ujian xUnit: menyokong pelaksanaan mengikut susunan kod sumber dan penetapan keutamaan melalui atribut TestOrder, supaya kes ujian yang mempunyai kebergantungan urutan berjalan seperti dijangka. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Hos pelayan proksi: menghoskan pemajuan port NAT serta proksi hadapan dan belakang HTTP secara serentak dalam satu proses; boleh dipasang sebagai perkhidmatan sistem, menyokong kemas kini panas konfigurasi dan NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Platform Git terhos sendiri sedia guna: menyokong repositori awam dan persendirian serta kebenaran dua peringkat iaitu pasukan dan individu, dengan pelayaran kod, semakan Blame dan audit operasi terbina dalam. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Pemasang runtime .NET yang boleh dilancarkan daripada hos versi lama: memilih versi LTS/STS secara automatik mengikut sistem dan memasangnya secara senyap, merangkumi Windows dan Linux yang lebih lama. | — |

> Lencana mengambil pakej NuGet utama setiap projek; OPC memaparkan pakej UA dan DA secara selari, manakala pakej tema, pakej sambungan dan pakej satelit lain boleh dilihat pada halaman NuGet masing-masing. Komponen lain yang tidak tersenarai dalam jadual (sambungan Office, pelbagai pemacu protokol, kulit dan sebagainya) boleh didapati di [organisasi NewLifeX](https://github.com/NewLifeX) dan [newlifex.com](https://newlifex.com).

## Pasukan

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Pasukan NewLife ditubuhkan pada 2002 dan telah lebih dua puluh tahun menumpukan perhatian kepada ekosistem teknologi .NET, IoT dan AI. Pasukan ini menerajui hampir 100 projek sumber terbuka (48 projek utama disenaraikan dalam peta ekosistem) serta menjadikan “ilmu tiada peringkat, yang menguasai menjadi guru” sebagai pegangan.

Projek sumber terbuka merangkumi industri seperti tenaga elektrik, logistik dan penghantaran, penjagaan kesihatan, elektronik automotif, kawalan industri, pendidikan, e-dagang rentas sempadan, pengurusan perusahaan, internet, data besar dan inovasi teknologi domestik, serta menyediakan penyelesaian bersepadu perkakasan dan perisian untuk industri-industri tersebut.

Komponen sumber terbuka telah dimuat turun secara kumulatif <!--nuget-total:start-->6.97M<!--nuget-total:end--> kali daripada NuGet (skop seluruh ekosistem, setakat 2026-12).

Laman web: https://newlifex.com · Organisasi sumber terbuka: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Akaun Rasmi WeChat: 智能大石头 (imbas untuk mengikuti)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lesen

Projek ini dilesenkan di bawah [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. Anda boleh menggunakannya, mengubah suai dan mengedarkannya semula secara bebas.

> Jika projek ini membantu anda, dialu-alukan untuk memberi Star, berkongsi dengan pasukan anda atau memberikan cadangan penambahbaikan melalui Issue/PR.
