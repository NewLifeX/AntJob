# NewLife.AntJob - Penjadwalan Semut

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ Terjemahan ini mungkin sudah usang; acuan resminya adalah [README bahasa Inggris](README.md).

**AntJob** adalah platform penjadwalan tugas terdistribusi dan data real-time yang dibangun sepenuhnya dengan .NET: tugas besar apa pun dipecah menjadi irisan waktu/data yang berjalan paralel, dikirim ke node eksekusi yang elastis, dicoba ulang saat gagal dan diputar ulang untuk backfill, dengan konsol web untuk pemantauan langsung.

Sumber terbuka: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Demo langsung (lingkungan terkelola): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**Daftar Isi**: [Mulai Cepat](#mulai-cepat) · [Fitur Utama](#fitur-utama) · [Peta Ekosistem](#peta-ekosistem) · [Dokumentasi](#dokumentasi) · [Berkontribusi](#berkontribusi) · [Tim](#tim) · [Lisensi](#lisensi)

## Mulai Cepat

### Instalasi

```bash
dotnet add package NewLife.AntJob
```

### Templat (disarankan)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Contoh minimal

Kode sumber berikut berada di [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Buat proyek .NET Core 3.1+ dan referensikan AntJob dari NuGet. Instansiasi Scheduler dan konfigurasikan penyedia jaringan.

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

Tambahkan handler tugas terjadwal pertama:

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

Handler tugas harus mewarisi `Handler` dan menimpa `Execute` untuk mengimplementasikan logika bisnis. Time dan Step yang diatur di konstruktor hanya dipakai saat registrasi pertama; perubahan selanjutnya dilakukan di konsol.

Atau gunakan handler tugas terjadwal asinkron:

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

### Menjalankan

Saat pertama dijalankan, klien otomatis mencoba terhubung ke `tcp://127.0.0.1:9999` dan `tcp://ant.newlifex.com:9999` (aktif/standby) berdasarkan konfigurasi `AntSetting`. Jika `Server` dikonfigurasi dengan alamat `http(s)://`, klien otomatis beralih ke kanal HTTP dan menerima notifikasi downstream melalui WebSocket.

Contoh log:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Konsol web dan reset

Terapkan AntJob.Web (IIS / Kestrel / Docker), lalu ubah pengaturan `Server` klien agar menunjuk ke alamat layanannya. AntServer terpisah tidak diperlukan:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Setelah masuk, klien membangun koneksi WebSocket `/AntJob/Notify` berumur panjang melalui heartbeat HTTP untuk menerima notifikasi perubahan tugas dan kedatangan pesan; bila WebSocket tidak tersedia, klien tetap berjalan pada interval polling. Begitu sebuah tugas diaktifkan di konsol, pusat penjadwalan mengiris tugas berdasarkan titik waktu dan mengirimkannya: Anda dapat melihat detail tugas, mencoba ulang kegagalan, dan mereset tugas secara massal untuk menghitung ulang riwayat. Jalankan beberapa Agent untuk menskalakan keluar — setiap tugas dieksekusi oleh tepat satu node, dan kegagalan dicoba ulang sesuai kebijakan.

### Penjadwalan berkas lokal saja

Jika `NetworkJobProvider` tidak dikonfigurasi, provider lokal default yang dipakai, cocok untuk debugging offline pada satu mesin.

### Docker (ilustratif)

> Belum ada image resmi; Anda dapat mengemasnya sendiri di dalam organisasi Anda:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Topologi penerapan

| Topologi | Deskripsi |
| --- | --- |
| Instans tunggal | Web + Server + JobApp pada mesin yang sama untuk pengembangan dan pengujian |
| Ketersediaan tinggi dua pusat | Dua alamat pusat penjadwalan yang dipisahkan koma (aktif/standby), dengan failover klien otomatis |
| Klaster multi-eksekusi | Beberapa node eksekusi, dikelompokkan berdasarkan bisnis atau beban, terhubung ke satu pusat penjadwalan terpadu |
| Hibrida | Dua pusat + beberapa node eksekusi di produksi; klaster terpisah untuk pengujian/staging |

## Fitur Utama

AntJob memakai gagasan "semut mengangkut rumah" untuk memecah tugas besar apa pun menjadi potongan kecil yang dapat berjalan paralel. Gagasan ini lahir di Lujiazui, Shanghai, pada krisis keuangan 2008, sebagai jawaban atas kebutuhan mendesak lembaga keuangan akan analisis data berbiaya rendah dan berefisiensi tinggi. Sistem pembanding mencakup XxlJob, Quartz, Hangfire, Airflow (pada sejumlah skenario) dan klaster skrip terjadwal yang dibangun sendiri; AntJob menekankan "irisan data/waktu + retry + banyak mode terpadu" serta integrasi non-intrusif dengan ekosistem .NET yang sudah ada di perusahaan, terbukti oleh penjadwalan berskala triliunan dan catatan pembersihan data puluhan miliar.

<details>
<summary><b>Kasus Penggunaan Umum</b> (4)</summary>

| Skenario | Mengapa AntJob cocok |
| --- | --- |
| Log / pesanan / transaksi / data perangkat dalam jumlah masif | Ekstraksi berkelanjutan dan komputasi real-time atas kumpulan data yang terus tumbuh |
| Agregasi bergulir per jendela waktu | Jendela detik / menit / jam / hari / Cron kustom dihitung irisan demi irisan |
| Backfill dan penghitungan ulang data | Rentang historis dapat direset dan diputar ulang tanpa memengaruhi jendela yang sedang berjalan |
| Pemrosesan batch dengan konkurensi tinggi | Terdistribusi di beberapa pusat data dengan jumlah node yang elastis |

</details>

<details>
<summary><b>Kemampuan Inti</b> (11)</summary>

| Kemampuan | Manfaat yang diberikan |
| --- | --- |
| Berbagai mode penjadwalan | Waktu, jendela data, pesan, Cron, pernyataan SQL, dan skrip dinamis C# |
| Pengirisan waktu/data tugas | Hingga granularitas detik, dengan catch-up, backfill, dan reset massal |
| Pengiriman tugas yang andal | Retry tertunda otomatis saat gagal, toleran terhadap kegagalan dependensi sementara |
| Klaster elastis | Node eksekusi tanpa status (stateless) yang dapat diperbesar atau diperkecil kapan saja |
| Protokol komunikasi | HTTP REST + notifikasi downstream WebSocket (default yang disarankan), kompatibel dengan TCP RPC NewLife.Remoting |
| Pemantauan visual | Konsol web untuk kurva tugas real-time, status tugas, dan node online |
| Panel tugas | Penyesuaian parameter dinamis plus statistik runtime dari konsol |
| Provider yang dapat dipasang | Implementasi `IJobProvider` untuk sumber jaringan, berkas, dan lokal kustom |
| Dependensi ringan | Inti bergantung pada ekosistem NewLife sendiri (logging, konfigurasi, tracing), sehingga mengurangi kompleksitas eksternal |
| Lintas platform dan multi-TFM | Dari .NET Framework 4.5 hingga .NET 8/9 |
| Strong naming dan kompatibilitas jangka panjang | Memudahkan penerapan privat perusahaan dan pengemasan sekunder |

</details>

<details>
<summary><b>Mode Penjadwalan</b> (5)</summary>

| Mode | Kasus penggunaan, granularitas, dan bidang kunci |
| --- | --- |
| Waktu / Cron | Tugas periodik umum pada granularitas detik hingga Cron, dikendalikan oleh `Job.Time` / `Cron`; ekspresi Cron menggantikan interval Start+Step tetap |
| Data (jendela waktu) | Memproses data yang baru ditambahkan per irisan waktu (detik hingga jendela apa pun), dikendalikan oleh Start / End; jendela yang terlewat diisi otomatis, ideal untuk komputasi bergulir atas tabel jurnal dan log |
| Pesan | Mode pasif yang digerakkan pesan real-time: `Body` pesan push/antrean eksternal menjadi sebuah tugas |
| SQL / digerakkan data | Memindai tabel data dan mengirisnya berdasarkan kunci primer/waktu (batch); komponen ekstensi yang sering dipakai untuk backfill historis atau migrasi massal |
| Skrip dinamis C# | Eksperimen cepat dan hot update untuk logika kecil; skrip dikompilasi dan dijalankan saat runtime, tunduk pada batas izin/sandbox |

</details>

<details>
<summary><b>Arsitektur dan Modul Inti</b> (9)</summary>

| Komponen | Tanggung jawab |
| --- | --- |
| AntJob.Server | Logika server pusat penjadwalan: metadata Job & Task, pengirisan, penugasan, dan kebijakan retry |
| AntJob.Web | Platform manajemen visual berbasis NewLife.Cube: isolasi App multi-tenant, izin, pemantauan |
| AntJob (pustaka) | SDK klien: abstraksi Scheduler dan Handler, komunikasi jaringan, pembungkus konteks |
| AntJob.Extensions | Tipe penjadwalan tambahan: SqlMessage, DataHandler, MessageHandler, CSharpHandler, dll. |
| Samples | Proyek contoh (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Mesin penjadwalan inti yang mengelola siklus hidup handler dan pengiriman tugas |
| Handler | Kelas dasar modul bisnis; setiap modul mengimplementasikan `Execute` / `ExecuteAsync` |
| IJobProvider | Penyedia sumber tugas yang mendukung sumber jaringan, lokal, dan kustom |
| JobContext | Lingkungan eksekusi dan status satu tugas, termasuk statistik dan pembantu logging |

</details>

<details>
<summary><b>Keandalan dan Konsistensi</b> (6)</summary>

| Jaminan | Cara kerjanya |
| --- | --- |
| Penugasan tugas atomik | ID tugas tertentu diambil oleh tepat satu node |
| Mesin status | Ready -> Processing -> Completed / Error / Cancelled |
| Retry otomatis | Tugas yang gagal dicoba ulang setelah penundaan (default 1 menit), hingga N kali (dapat dikonfigurasi) |
| Mekanisme reset | Mereset rentang historis secara massal untuk dihitung ulang (backfill / koreksi) |
| Idempotensi | Logika bisnis sebaiknya menerapkan penulisan idempoten berdasarkan kunci primer/jendela waktu |
| Heartbeat dan tabel online | Deteksi real-time node online/offline, mendukung penskalaan elastis |

</details>

<details>
<summary><b>Konfigurasi</b> (7)</summary>

| Pengaturan | Arti |
| --- | --- |
| `Server` | Alamat pusat penjadwalan. `http(s)://` memakai kanal HTTP + WebSocket, `tcp://` memakai kanal kompatibel RPC, mis. `https://a.example.com,https://b.example.com` atau `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Kredensial isolasi aplikasi, terdaftar otomatis atau dibagikan secara manual |
| `Debug` | Sakelar debug yang menampilkan log lebih rinci |
| `UseRegistry` | Apakah alamat layanan diselesaikan melalui registry Stardust (default true); setel ke false bila terhubung langsung melalui gateway |
| `MessageIdlePeriod` | Periode permintaan idle untuk tugas bertipe pesan dalam detik (default 15); notifikasi pesan kanal HTTP membangunkannya segera |
| Basis data | Koneksi sisi Web/Server membuat tabel secara otomatis melalui reverse engineering XCode |
| Integrasi Stardust | Kemampuan opsional registry, APM, dan pusat konfigurasi untuk sisi Web/Server |

</details>

<details>
<summary><b>Mekanisme Ekstensi</b> (6)</summary>

| Mekanisme | Cara memakainya |
| --- | --- |
| Handler kustom | Warisi `Handler`, timpa `Execute(JobContext ctx)` dan kembalikan jumlah item yang berhasil diproses |
| Provider sumber data kustom | Implementasikan `IJobProvider` (misalnya Kafka / Redis Stream / REST) |
| Penjadwalan pesan | `MessageHandler` mengubah isi pesan apa pun menjadi tugas |
| SQL / digerakkan data | `SqlMessage` + `DataHandler` memindai dan mengiris data |
| Skrip dinamis | `CSharpHandler` memungkinkan percobaan cepat melalui skrip (batasi izin di produksi) |
| Pengemasan berbasis plugin | Strong naming dan dukungan multi-TFM memungkinkan handler berada di assembly terpisah dan dipasang panas |

</details>

<details>
<summary><b>Performa dan Perencanaan Kapasitas</b> (7)</summary>

| Item | Panduan |
| --- | --- |
| Volume irisan per tugas | Hingga puluhan miliar catatan riwayat tugas, bergantung pada kapasitas basis data |
| Throughput per node | Bergantung pada logika bisnis handler; overhead penjadwalan kerangka minimal (kendali penjadwalan di memori) |
| Tekanan GC | Pool objek dan cache dipakai secara internal, memanfaatkan optimasi NewLife.Core |
| Granularitas irisan | Jaga agar moderat; irisan yang terlalu halus menambah overhead metadata penjadwalan |
| Tekanan basis data | Gunakan I/O batch atau caching untuk mengurangi beban basis data |
| Jendela komputasi besar | Utamakan mode Data dengan perulangan sub-jendela |
| Skala yang terbukti | Pengiriman massal SMS produk dana, 6 miliar baris diiris dari satu tabel, 12 juta pesanan ekspres per hari, puluhan miliar catatan pembersihan data, dan penjadwalan tahunan berskala triliunan |

</details>

<details>
<summary><b>Konsep Inti</b> (5)</summary>

| Konsep | Arti |
| --- | --- |
| Job | Konfigurasi tugas: waktu/step/Cron/mode/batas konkurensi, dll. |
| Task | Unit eksekusi terkecil setelah tugas diinstansiasi, dengan titik waktu atau interval dan isi pesan |
| Handler | Pembawa logika bisnis yang siklus hidupnya dikelola Scheduler |
| JobContext | Konteks eksekusi satu tugas, termasuk Task, statistik, dan pembantu logging |
| IJobProvider | Penyedia sumber tugas (jaringan/lokal/kustom) |

</details>

<details>
<summary><b>Perbandingan dengan Penjadwal Lain</b> (4)</summary>

| Sistem | Perbedaan AntJob |
| --- | --- |
| Quartz.NET | Pustaka penjadwalan/Cron murni; AntJob menambahkan pengirisan data/pesan, penghitungan ulang, dan sharding klaster sederhana |
| Hangfire | Tugas latar belakang persisten; AntJob berfokus pada pengirisan waktu/data berkelanjutan, bukan antrean tugas sekali jalan |
| XXL-JOB | Ekosistem Java; AntJob asli .NET dengan banyak mode terpadu dan skrip dinamis |
| Airflow | Orkestrasi DAG; AntJob lebih ringan dan berfokus pada pemrosesan jendela frekuensi tinggi, serta dapat melengkapi Airflow |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Pertanyaan | Jawaban |
| --- | --- |
| Mengapa tugas berhenti secara default setelah registrasi? | Untuk mencegah banyak tugas dimulai sebelum parameternya dikonfigurasi; aktifkan secara manual di konsol web |
| Bagaimana cara menghitung ulang data satu bulan? | Ubah waktu mulai di panel tugas, reset rentang waktu yang ditentukan, atau pilih tugas secara massal lalu reset |
| Apakah tugas yang gagal memblokir tugas berikutnya? | Tidak; tugas yang gagal dicoba ulang dengan penundaan sementara jendela lain terus dijadwalkan |
| Bisakah saya hanya memakai HTTP/WebSocket? | Ya. Setel `Server` ke alamat `http://` atau `https://` dan klien otomatis memakai HTTP REST + notifikasi WebSocket tanpa AntServer terpisah; alamat `tcp://` tetap memakai kanal kompatibel RPC |
| Bagaimana membatasi risiko skrip? | Nonaktifkan CSharpHandler yang tidak dipakai, atau isolasi di proses terpisah dengan konfigurasi hak akses minimum |

</details>

<details>
<summary><b>Progres Peningkatan v4</b> (5)</summary>

| Item | Status |
| --- | --- |
| Akses HTTP | Selesai: AntWeb menyediakan layanan penjadwalan, tanpa perlu AntServer; notifikasi downstream WebSocket sudah termasuk di kanal HTTP |
| Peningkatan penjadwalan terjadwal | Selesai: ekspresi Cron didukung, secara bertahap menggantikan langkah Start+Step tetap |
| Tugas yang dibuat sebelumnya | Direncanakan: eksekusi tepat waktu (peningkatan akurasi, masih akan dievaluasi) |
| Penundaan tugas aktif | Selesai: meminta penundaan selama eksekusi tanpa dihitung sebagai kegagalan |
| Mode penjadwalan lebih banyak | Direncanakan: AntAgent reguler yang mencakup penjadwalan SQL / C#, menyusul mode ekstraksi dan push |

</details>

<details>
<summary><b>Peta Jalan Setelah v4</b> (4)</summary>

| Item | Deskripsi |
| --- | --- |
| API penundaan tugas aktif | Evaluasi penundaan selama eksekusi dan jalankan lebih lambat tanpa dihitung sebagai kesalahan |
| Kanal peringatan yang dapat dipasang | Email / Webhook / WeCom dan kanal lainnya |
| Ekspor metrik pemantauan | Ekspor multidimensi untuk Prometheus / OpenTelemetry |
| Lapisan DAG opsional | Orkestrasi DAG / dependensi setelah inti stabil |

</details>

### Diagram arsitektur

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

Aplikasi tugas (mengimplementasikan IJob)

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

Arsitektur master/slave pusat penjadwalan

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

| Dokumen | Deskripsi |
| --- | --- |
| [Kebutuhan](Doc/需求文档.md) | Visi, tujuan inti, kebutuhan fungsional dari 7 modul utama, dan daftar yang ditunda |
| [Daftar fitur](Doc/功能清单.md) | Pelacakan status tiga dimensi (implementasi/pengujian/komentar) untuk 85 fitur (termasuk pemeriksaan pemisahan wajib) |
| [Arsitektur](Doc/架构设计.md) | Arsitektur berlapis, tanggung jawab komponen inti, diagram urutan proses kunci, keputusan desain |
| [Penerapan HTTP dan WebSocket](Doc/HTTP与WebSocket部署.md) | Konfigurasi gateway, siaran Redis, langkah migrasi, dan daftar periksa pemecahan masalah |
| [Benchmark komponen inti](Doc/Benchmark/核心组件性能测试.md) | Data benchmark dan saran penyetelan untuk ekspresi waktu, penggantian templat, dan parsing fragmen SQL |

- Tutorial: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Demo langsung: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Aturan README multibahasa: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Berkontribusi

### Build dan pengujian

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` membangun, menjalankan pengujian, dan memeriksa lokalisasi serta pengalih bahasa README
- Pemeriksaan README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` dan `pwsh -File check-readme-structure.ps1`
- Benchmark: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Struktur repositori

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

### Rilis

Push tag berawalan `v` (misalnya `v5.0.2026.1024`) untuk memicu `.github/workflows/publish.yml`. Alur kerja tersebut mengemas `AntJob`, `AntJob.Extensions`, dan `AntJob.Web`, menerbitkannya ke NuGet.org dan GitHub Packages, serta membuat GitHub Release yang catatannya diambil dari bagian `ChangeLog.md` yang sesuai (aset mencakup nupkg dan snupkg). Menjalankan secara manual hanya menerbitkan paket dan tidak membuat Release. Commit yang menyentuh `AntJob/` atau `AntJob.Extensions/` di master juga menghasilkan paket beta melalui `publish-beta.yml`.

### Umpan balik

- Sebelum mengirimkan, pastikan `dotnet build` dan pengujian terkait lulus; ikuti gaya kode repositori.
- Laporkan bug dan saran melalui [Issue](https://github.com/NewLifeX/AntJob/issues); Star dan PR sangat diterima.

## Peta Ekosistem

Ekosistem NewLife disusun berlapis berdasarkan dependensi; setiap proyek memiliki versi dan jadwal rilis yang independen. Peta di bawah ini sama persis di semua repositori NewLife; setiap proyek menautkan ke repositori kode dan paket NuGet yang sesuai.

| Proyek | Fungsinya | Unduhan |
| --- | --- | --- |
| **Fondasi** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Pustaka inti fondasi ekosistem NewLife: menyatukan logging, konfigurasi, caching, jaringan, serialisasi, penjadwalan, dan tracing APM, dengan performa tinggi serta alokasi rendah. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware data .NET berperforma tinggi: mendukung tabel tunggal berskala puluhan miliar baris melalui cache bertingkat, sharding tabel dan basis data otomatis, serta kueri bertipe kuat; kompatibel dengan puluhan basis data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Pustaka komunikasi jaringan .NET berperforma tinggi yang mendukung protokol TCP/UDP dan SRMP, dengan hasil pengukuran pada satu mesin sebesar 1,77 juta pps dan 4 juta koneksi berumur panjang. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Kerangka komunikasi jarak jauh .NET yang terpadu: menangani RPC, push streaming, pengiriman perintah perangkat, dan pembaruan otomatis melalui SRMP, HTTP, dan WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Kerangka layanan lintas platform untuk aplikasi .NET yang berjalan lama: memasang program sebagai layanan sistem serta menyediakan operasi mulai dan berhenti, pemantauan, restart, dan pemulihan mandiri secara terpadu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Kumpulan templat dotnet new untuk proyek NewLife: mencakup panel admin, WebApi, lapisan data, tugas latar belakang, daemon sistem, dan layanan jaringan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Penyimpanan Data & Pesan** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klien Redis .NET berperforma tinggi: latensi mikrodetik, connection pool dan antrean pesan bawaan, serta mendukung Redis di Alibaba Cloud, Tencent Cloud, dan Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Klien RocketMQ .NET yang sepenuhnya managed: mendukung akses melalui protokol Remoting dan gRPC, tanpa dependensi pihak ketiga, serta kompatibel dengan Apache RocketMQ dan berbagai layanan antrean pesan cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implementasi protokol MQTT tanpa dependensi pihak ketiga: satu paket menyediakan klien dan broker, mencakup versi 3.1 hingga 5.0, dengan klaster, bridge, dan mesin aturan bawaan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Basis data hibrida berbasis C# murni: berjalan dalam mode tertanam atau jaringan, dengan satu mesin yang menyatukan penyimpanan relasional, deret waktu, antrean pesan, dan key-value; backup serta migrasi cukup dengan menyalin folder. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Driver MySQL ADO.NET berbasis C# murni tanpa dependensi pihak ketiga: meningkatkan throughput melalui penulisan batch berpipeline dan asinkron menyeluruh, serta mendukung XCode dan EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Driver TDengine ADO.NET berbasis C# murni: memilih REST, WebSocket, atau RPC native secara otomatis berdasarkan alamat; dua protokol pertama tidak memerlukan pustaka dinamis lokal. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Driver ADO.NET berbasis C# murni tanpa dependensi pihak ketiga: satu paket kompatibel dengan PrestoDB dan Trino, mengutamakan XCode, serta mendukung EF Core/EF6 mode baca-saja. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Terdistribusi** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infrastruktur dasar pengembangan panel admin cepat untuk .NET: cukup mendefinisikan entitas untuk memperoleh panel admin dengan izin pengguna dan API standar, lengkap dengan SSO, server OAuth, dan kemampuan multi-tenant bawaan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Skin front-end Cube berbasis Vue 3 + Element Plus: setelah backend mendefinisikan controller dan metadata bidang, halaman CRUD siap pakai langsung tersedia; mendukung override parsial dan perakitan micro-frontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Skin front-end Cube berbasis React 19 + Ant Design 6: menghasilkan daftar dan formulir dari metadata bidang backend; cukup mereferensikan paket bersama NewLife.Cube untuk mendapatkan panel admin lengkap. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Menyatukan registrasi dan penemuan layanan, konfigurasi, pemantauan, rilis, dan gateway aplikasi terdistribusi dalam satu platform; aplikasi cukup menambahkan dua baris kode dan memasang satu agen di setiap node untuk terhubung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform penjadwalan tugas terdistribusi dan komputasi data real-time berbasis .NET murni: memecah tugas besar menjadi shard paralel, otomatis mencoba ulang saat gagal, dan bisnis cukup menulis satu Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, Antarmuka & Visi** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Pustaka dasar AI sumber terbuka untuk .NET: terhubung ke 47 penyedia layanan model melalui antarmuka IChatClient yang terpadu, serta menyediakan pemanggilan fungsi, MCP, multimodal, dan kemampuan multi-agen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Sistem percakapan Web standar sumber terbuka dan gateway AI yang dibangun di atas NewLife.AI: menyediakan percakapan multimodel, pengelolaan skill dan penggunaan, serta dapat diterapkan secara mandiri atau disematkan ke ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Pustaka dasar pencitraan .NET yang sepenuhnya managed: dapat melakukan encode/decode berbagai format, pemrosesan piksel, dan rendering 2D tanpa komponen grafis sistem, serta mendukung NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Kerangka antarmuka lintas platform untuk HMI kontrol industri, panel pemantauan, dan perkantoran berbasis inovasi teknologi informasi domestik: menyediakan pohon antarmuka, tata letak, gaya, dan perutean input dalam implementasi managed sepenuhnya, mengutamakan jembatan native dan menggunakan penggambaran sendiri sebagai cadangan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Pustaka pemahaman visual untuk .NET: mengubah piksel menjadi hasil teks, kode batang, objek, dan wajah yang dapat dicari serta dijadikan dasar keputusan, dengan mesin pengenalan yang dapat diganti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Pustaka pembelajaran mesin untuk data tabular dan data streaming di .NET: mengubah tabel bisnis menjadi model siap diterapkan melalui empat langkah, yaitu ambil data, latih, simpan, dan prediksi, serta menggunakan kembali hasil pelatihan eksternal melalui ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industri & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Pustaka standar IoT: mendefinisikan antarmuka driver, model perangkat, dan kontrak transport yang terpadu, memisahkan platform IoT dari driver perangkat keras, serta menyediakan driver umum seperti serial, TCP, dan HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Pustaka protokol Modbus untuk lapangan industri: menyediakan sisi master dan slave, mencakup 19 kode fungsi dan transport TCP/UDP/RTU/ASCII, serta mendukung akuisisi batch dengan menggabungkan alamat berurutan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Pustaka protokol Siemens S7: mengakses seri S7-200 hingga S7-1500 dan lainnya secara sepenuhnya managed, mendukung baca/tulis DB dan area input/output, dengan simulator PLC bawaan, serta dapat digunakan sebagai driver standar IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Pustaka protokol PLC Omron: mendukung FINS/TCP, FINS/UDP, dan HostLink untuk model jaringan maupun serial; tanpa dependensi pihak ketiga, menyediakan baca/tulis area memori dan pemantauan perangkat. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Pustaka komunikasi PLC Mitsubishi: menggunakan FxLinks serial serta frame Ethernet MC dan SLMP untuk mencakup seri FX, Q, iQ-R, dan lainnya; sepenuhnya managed dan tidak bergantung pada pustaka berlisensi komersial. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Driver komunikasi PLC Schneider: berbasis Modbus TCP, mengurai alamat native seperti %MW, %M, %I, dan %QW; baca/tulis bergaya tag dan konversi tipe otomatis menyembunyikan detail protokol. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Driver protokol OPC UA dan OPC DA: menyatukan kedua jenis server OPC ke dalam antarmuka baca/tulis tag IoT yang terpadu, mengembalikan hasil dengan kode kualitas dan stempel waktu untuk kontrol proses dan akuisisi data manufaktur. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Tumpukan protokol otomasi gedung BACnet/IP: implementasi sepenuhnya managed untuk penemuan perangkat, baca/tulis properti, langganan perubahan COV, dan penanganan alarm; tersedia klien dan server serta dapat digunakan sebagai driver platform IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Tumpukan lengkap server jaringan dan aplikasi LoRaWAN: diimplementasikan dalam C# murni, terhubung ke gateway Semtech, serta menangani join jaringan OTAA/ABP, penjadwalan downlink Class A/C, dan persistensi data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Platform IoT ringan dan gateway edge: sisi southbound mengumpulkan data perangkat melalui driver NewLife.IoT, sedangkan sisi northbound melaporkan data dan mengirimkan kontrol melalui HTTP/MQTT; dapat dijadikan kerangka untuk platform kustom. | — |
| **Telematika Kendaraan** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Rantai lengkap penentuan posisi dan pemantauan kendaraan JT/T 808: mencakup protokol versi 2011/2013/2019 dan 70+ badan pesan, dilengkapi gateway TCP, manajemen Web, serta layanan konsumsi data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokol interkoneksi platform standar JT/T 809: menyediakan klien dan server untuk platform pengawasan transportasi tingkat atas dan bawah, mendukung enkripsi tautan, serta mencakup pesan bisnis versi 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protokol video dalam kendaraan JT/T 1078: mengurai RTP dan melakukan remuxing ke FLV/fMP4, menyediakan akses TCP/UDP, siaran langsung HTTP/WebSocket, dan pemutaran ulang rekaman. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponen Domain** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Pustaka dokumen kantor sumber terbuka untuk .NET: membaca dan menulis format Excel, Word, PPT, PDF, dan lainnya secara terpadu tanpa dependensi eksternal, serta menyediakan snapshot struktur dan patch anchor untuk penyuntingan oleh AI. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Pustaka pemrosesan audio lintas platform untuk .NET: mengutamakan implementasi sepenuhnya managed untuk codec, DSP, pemrosesan awal suara, serta baca/tulis kontainer, dengan rantai sinyal yang dapat dikombinasikan secara bebas. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Pustaka video .NET untuk pemantauan IoT dan media streaming real-time: menyusun codec, kontainer, dan pengiriman stream melalui API tingkat frame, mencakup skenario video seperti ONVIF dan GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Menyatukan layanan geografis seperti Baidu, AMap, Tencent, dan Tianditu melalui satu antarmuka IMap, dengan konversi koordinat timbal balik dan pemutus sirkuit multi-key bawaan; bisnis dapat berganti vendor tanpa mengubah kode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Pustaka geolokasi IPv4 untuk sisi server: mode offline menggunakan pencarian biner atas data memory-mapped agar seluruh tabel tidak perlu dimuat, mode online tersedia sebagai opsi dengan cache, dan berkas data diperbarui secara otomatis. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Pustaka hari libur Tiongkok offline untuk absensi, penjadwalan kerja, dan perhitungan biaya: memuat jadwal libur dan hari kerja pengganti untuk berbagai tahun, dapat digunakan untuk memperkirakan tahun-tahun mendatang, serta dilengkapi kalender lunar dan 24 solar terms. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Perkakas & Produk** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Kotak perangkat lintas platform offline untuk pengembang dan operasi: mengintegrasikan pembuatan kode, debugging jaringan dan perangkat industri, enkripsi/dekripsi, regex, pemrosesan teks, dan kemampuan umum lainnya. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Pustaka pengendali urutan eksekusi pengujian xUnit: mendukung eksekusi sesuai urutan kode sumber atau penentuan prioritas melalui atribut TestOrder, sehingga kasus uji yang memiliki ketergantungan urutan berjalan sesuai harapan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host server proxy: satu proses menghosting penerusan port NAT serta proxy HTTP maju dan balik secara bersamaan; dapat dipasang sebagai layanan sistem, mendukung hot reload konfigurasi dan NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Platform Git yang dihosting sendiri dan siap pakai: mendukung repositori publik dan privat dengan izin dua tingkat untuk tim dan perorangan, serta dilengkapi penelusuran kode, peninjauan Blame, dan audit operasi bawaan. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Penginstal runtime .NET yang dapat dijalankan dari host versi lama: memilih versi LTS/STS secara otomatis sesuai sistem dan memasangnya secara senyap, mencakup Windows dan Linux versi lama. | — |

> Lencana menampilkan paket NuGet utama setiap proyek; OPC menampilkan paket UA dan DA secara berdampingan, sedangkan paket tema, ekstensi, dan satelit lainnya tersedia di halaman NuGet masing-masing. Komponen lain yang tidak tercantum dalam tabel (ekstensi Office, berbagai driver protokol, skin, dan lainnya) tersedia di [Organisasi NewLifeX](https://github.com/NewLifeX) dan [newlifex.com](https://newlifex.com).

## Tim

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Tim NewLife didirikan pada tahun 2002 dan selama lebih dari dua dekade berfokus pada ekosistem teknologi .NET, IoT, dan AI. Tim ini memimpin hampir 100 proyek sumber terbuka (peta ekosistem mencakup 48 proyek utama) dan menjunjung semboyan "belajar tidak mengenal senioritas — penguasaan yang mendatangkan rasa hormat".

Proyek sumber terbuka mencakup sektor ketenagalistrikan, logistik dan pengiriman ekspres, kesehatan, elektronik otomotif, kontrol industri, pendidikan, e-commerce lintas negara, manajemen perusahaan, internet, data besar, dan inovasi teknologi informasi domestik, serta menyediakan solusi terpadu perangkat lunak dan perangkat keras bagi sektor-sektor tersebut.

Komponen sumber terbuka telah diunduh <!--nuget-total:start-->6.97M<!--nuget-total:end--> kali dari NuGet (seluruh ekosistem, per 2026-12).

Situs web: https://newlifex.com · Organisasi sumber terbuka: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Akun Resmi WeChat: 智能大石头 (pindai untuk mengikuti)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisensi

Proyek ini dilisensikan di bawah [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. Anda bebas menggunakan, memodifikasi, dan mendistribusikannya kembali.

> Jika proyek ini bermanfaat bagi Anda, silakan beri Star, bagikan kepada tim Anda, atau sampaikan saran perbaikan melalui Issue/PR.
