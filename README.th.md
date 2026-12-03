# NewLife.AntJob - การจัดตารางงานแบบมด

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->


**AntJob** คือแพลตฟอร์มจัดตารางงานและข้อมูลแบบเรียลไทม์ในระบบกระจายที่สร้างด้วย .NET ล้วน: งานขนาดใหญ่ใด ๆ จะถูกแบ่งเป็นสไลซ์เวลา/ข้อมูลที่ทำงานขนานกัน ส่งต่อไปยังโหนดผู้ปฏิบัติงานที่ยืดหยุ่นได้ ลองใหม่เมื่อล้มเหลว และเล่นซ้ำเพื่อเติมข้อมูลย้อนหลัง พร้อมคอนโซลเว็บสำหรับติดตามแบบสด

โอเพนซอร์ส: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
บทแนะนำ: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
เดโมสด (สภาพแวดล้อมที่โฮสต์ให้บริการ): [http://ant.newlifex.com](http://ant.newlifex.com/)  

> ⚠️ คำแปลนี้อาจล้าสมัย ฉบับที่ถือเป็นทางการคือ [README ภาษาอังกฤษ](README.md)

**สารบัญ**: [เริ่มต้นอย่างรวดเร็ว](#เริ่มต้นอย่างรวดเร็ว) · [คุณสมบัติหลัก](#คุณสมบัติหลัก) · [แผนผังระบบนิเวศ](#แผนผังระบบนิเวศ) · [เอกสาร](#เอกสาร) · [การมีส่วนร่วม](#การมีส่วนร่วม) · [ทีมงาน](#ทีมงาน) · [สัญญาอนุญาต](#สัญญาอนุญาต)

## เริ่มต้นอย่างรวดเร็ว

### การติดตั้ง

```bash
dotnet add package NewLife.AntJob
```

### เทมเพลต (แนะนำ)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### ตัวอย่างขั้นต่ำ

ซอร์สโค้ดต่อไปนี้อยู่ใน [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent) สร้างโปรเจ็กต์ .NET Core 3.1+ และอ้างอิง AntJob จาก NuGet จากนั้นสร้างอินสแตนซ์ของ Scheduler และกำหนดค่าผู้ให้บริการเครือข่าย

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

เพิ่มตัวจัดการงานตามกำหนดเวลาตัวแรก:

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

ตัวจัดการงานต้องสืบทอดจาก `Handler` และโอเวอร์ไรด์ `Execute` เพื่อทำงานลอจิกทางธุรกิจ ค่า Time และ Step ที่กำหนดในคอนสตรัคเตอร์ใช้สำหรับการลงทะเบียนครั้งแรกเท่านั้น การเปลี่ยนแปลงภายหลังทำจากคอนโซล

หรือใช้ตัวจัดการงานตามกำหนดเวลาแบบอะซิงโครนัส:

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

### การรัน

ในการรันครั้งแรก ไคลเอนต์จะพยายามเชื่อมต่อกับ `tcp://127.0.0.1:9999` และ `tcp://ant.newlifex.com:9999` (ทำงาน/สำรอง) ตามการกำหนดค่า `AntSetting` หากกำหนด `Server` เป็นที่อยู่ `http(s)://` ระบบจะสลับไปใช้ช่องทาง HTTP โดยอัตโนมัติ และรับการแจ้งเตือนขาลงผ่าน WebSocket

ตัวอย่างบันทึก:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### คอนโซลเว็บและการรีเซ็ต

ปรับใช้ AntJob.Web (IIS / Kestrel / Docker) แล้วเปลี่ยนค่าตั้ง `Server` ของไคลเอนต์ให้ชี้ไปยังที่อยู่บริการของระบบ ไม่จำเป็นต้องมี AntServer แยกต่างหาก:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

หลังจากไคลเอนต์ล็อกอิน จะสร้างการเชื่อมต่อ WebSocket อายุยาวที่ `/AntJob/Notify` ผ่าน HTTP heartbeat เพื่อรับการแจ้งเตือนการเปลี่ยนแปลงงานและข้อความที่เข้ามา; เมื่อ WebSocket ใช้งานไม่ได้ ระบบยังทำงานตามรอบการ polling ปกติ เมื่อเปิดใช้งานงานในคอนโซลแล้ว ศูนย์จัดตารางจะแบ่งงานตามจุดเวลาและกระจายออกไป: คุณสามารถดูรายละเอียดงาน ลองใหม่เมื่อเกิดข้อผิดพลาด และรีเซ็ตงานเป็นชุดเพื่อคำนวณข้อมูลย้อนหลังใหม่ รัน Agent หลายตัวเพื่อขยายระบบ — งานหนึ่ง ๆ ถูกดำเนินการโดยโหนดเดียวเท่านั้น และงานที่ล้มเหลวจะถูกลองใหม่ตามนโยบาย

### การจัดตารางจากไฟล์ภายในเครื่องเท่านั้น

เมื่อไม่ได้กำหนดค่า `NetworkJobProvider` ระบบจะใช้ Provider ภายในเครื่องเป็นค่าเริ่มต้น ซึ่งเหมาะสำหรับการดีบักแบบออฟไลน์บนเครื่องเดียว

### Docker (ตัวอย่าง)

> ยังไม่มีอิมเมจอย่างเป็นทางการ; คุณสามารถแพ็กเกจเองภายในองค์กรได้:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### โทโพโลยีการปรับใช้

| โทโพโลยี | คำอธิบาย |
| --- | --- |
| อินสแตนซ์เดียว | Web + Server + JobApp บนเครื่องเดียวกัน สำหรับการพัฒนาและทดสอบ |
| ศูนย์คู่พร้อมใช้งานสูง | ที่อยู่ศูนย์จัดตารางสองรายการคั่นด้วยจุลภาค (ทำงาน/สำรอง) พร้อมการสลับอัตโนมัติฝั่งไคลเอนต์ |
| คลัสเตอร์หลายโหนดปฏิบัติงาน | โหนดปฏิบัติงานหลายตัว แบ่งกลุ่มตามธุรกิจหรือภาระงาน เชื่อมต่อกับศูนย์จัดตารางเดียว |
| แบบผสม | ศูนย์คู่ + โหนดปฏิบัติงานหลายตัวในระบบจริง; แยกคลัสเตอร์สำหรับทดสอบ/พรีโปรดักชัน |

## คุณสมบัติหลัก

AntJob ใช้แนวคิด "มดขนบ้าน" แบ่งงานขนาดใหญ่ใด ๆ ออกเป็นชิ้นเล็ก ๆ ที่ทำงานขนานกันได้ แนวคิดนี้ถือกำเนิดที่ลู่เจียจุ้ย เซี่ยงไฮ้ ในช่วงวิกฤตการเงินปี 2008 เพื่อตอบสนองความต้องการเร่งด่วนของสถาบันการเงินด้านการวิเคราะห์ข้อมูลที่ต้นทุนต่ำแต่ประสิทธิภาพสูง ระบบที่เทียบเคียงได้ ได้แก่ XxlJob, Quartz, Hangfire, Airflow (ในบางสถานการณ์) และคลัสเตอร์สคริปต์ตั้งเวลาที่สร้างขึ้นเอง; AntJob เน้น "การแบ่งสไลซ์ข้อมูล/เวลา + การลองใหม่ + หลายโหมดที่เป็นหนึ่งเดียว" และการผสานกับระบบนิเวศ .NET ที่มีอยู่ขององค์กรโดยไม่รบกวนโค้ดเดิม พิสูจน์แล้วด้วยการจัดตารางระดับล้านล้านรายการและบันทึกการทำความสะอาดข้อมูลระดับหมื่นล้านรายการ

<details>
<summary><b>กรณีการใช้งานทั่วไป</b> (4)</summary>

| สถานการณ์ | ทำไม AntJob จึงเหมาะ |
| --- | --- |
| บันทึก/คำสั่งซื้อ/ธุรกรรม/ข้อมูลอุปกรณ์จำนวนมหาศาล | การดึงข้อมูลอย่างต่อเนื่องและการคำนวณแบบเรียลไทม์บนชุดข้อมูลที่เพิ่มขึ้นตลอดเวลา |
| การรวมข้อมูลแบบเลื่อนตามหน้าต่างเวลา | หน้าต่างระดับวินาที/นาที/ชั่วโมง/วัน/กำหนดเองด้วย Cron ถูกคำนวณทีละสไลซ์ |
| การเติมข้อมูลย้อนหลังและการคำนวณใหม่ | ช่วงเวลาย้อนหลังสามารถรีเซ็ตและเล่นซ้ำได้โดยไม่กระทบหน้าต่างที่กำลังทำงานอยู่ |
| การประมวลผลแบบแบตช์ที่มีคอนเคอเรนซีสูง | กระจายข้ามศูนย์ข้อมูลด้วยจำนวนโหนดที่ยืดหยุ่น |

</details>

<details>
<summary><b>ความสามารถหลัก</b> (11)</summary>

| ความสามารถ | สิ่งที่คุณได้รับ |
| --- | --- |
| โหมดการจัดตารางหลายแบบ | เวลา, หน้าต่างข้อมูล, ข้อความ, Cron, คำสั่ง SQL และสคริปต์ C# แบบไดนามิก |
| การแบ่งสไลซ์เวลา/ข้อมูลของงาน | ละเอียดถึงระดับวินาที พร้อมการตามทันช่วงที่พลาดไป, การเติมย้อนหลัง และการรีเซ็ตเป็นชุด |
| การส่งมอบงานที่เชื่อถือได้ | ลองใหม่แบบหน่วงเวลาอัตโนมัติเมื่อล้มเหลว ทนต่อความล้มเหลวชั่วคราวของระบบที่พึ่งพา |
| คลัสเตอร์แบบยืดหยุ่น | โหนดปฏิบัติงานที่ไม่มีสถานะโดยธรรมชาติ ขยายหรือลดได้ทุกเมื่อ |
| โปรโตคอลการสื่อสาร | HTTP REST + การแจ้งเตือนขาลงผ่าน WebSocket (ค่าเริ่มต้นที่แนะนำ) เข้ากันได้กับ NewLife.Remoting TCP RPC |
| การตรวจสอบด้วยภาพ | คอนโซลเว็บสำหรับกราฟงานแบบเรียลไทม์ สถานะงาน และโหนดออนไลน์ |
| แผงงาน (Job panel) | ปรับพารามิเตอร์แบบไดนามิกพร้อมสถิติขณะรันจากคอนโซล |
| ผู้ให้บริการแบบปลั๊กอิน | การอิมพลีเมนต์ `IJobProvider` สำหรับแหล่งงานแบบเครือข่าย ไฟล์ และแบบกำหนดเองภายในเครื่อง |
| การพึ่งพาน้อย | แกนหลักพึ่งระบบนิเวศของ NewLife เอง (logging, configuration, tracing) จึงลดความซับซ้อนจากภายนอก |
| ข้ามแพลตฟอร์มและหลาย TFM | ตั้งแต่ .NET Framework 4.5 ถึง .NET 8/9 |
| ชื่อแบบ strong name และความเข้ากันได้ระยะยาว | สะดวกสำหรับการปรับใช้ส่วนตัวในองค์กรและการแพ็กเกจต่อยอด |

</details>

<details>
<summary><b>โหมดการจัดตาราง</b> (5)</summary>

| โหมด | กรณีใช้งาน ความละเอียด และฟิลด์สำคัญ |
| --- | --- |
| เวลา / Cron | งานตามรอบทั่วไปที่ความละเอียดระดับวินาทีถึง Cron ขับเคลื่อนด้วย `Job.Time` / `Cron`; นิพจน์ Cron ใช้แทนช่วง Start+Step แบบคงที่ |
| ข้อมูล (หน้าต่างเวลา) | ประมวลผลข้อมูลที่เพิ่มใหม่ทีละสไลซ์เวลา (วินาทีถึงหน้าต่างใดก็ได้) ขับเคลื่อนด้วย Start / End; หน้าต่างที่ขาดหายจะถูกเติมอัตโนมัติ เหมาะกับการคำนวณแบบเลื่อนบนตาราง journal และ log |
| ข้อความ | โหมดขับเคลื่อนด้วยข้อความแบบพาสซีฟและเรียลไทม์: `Body` ของข้อความที่ถูกผลักเข้าหรือมาจากคิวภายนอกจะกลายเป็นงานหนึ่ง |
| SQL / ขับเคลื่อนด้วยข้อมูล | สแกนตารางข้อมูลและแบ่งสไลซ์ตามคีย์หลัก/เวลา (แบตช์); คอมโพเนนต์ส่วนขยายที่มักใช้สำหรับการเติมข้อมูลย้อนหลังหรือการย้ายข้อมูลจำนวนมาก |
| สคริปต์ C# แบบไดนามิก | ทดลองเร็วและอัปเดตทันทีสำหรับลอจิกเล็ก ๆ; สคริปต์ถูกคอมไพล์และรันขณะระบบทำงาน ภายใต้ข้อจำกัดด้านสิทธิ์/แซนด์บ็อกซ์ |

</details>

<details>
<summary><b>สถาปัตยกรรมและโมดูลหลัก</b> (9)</summary>

| คอมโพเนนต์ | หน้าที่รับผิดชอบ |
| --- | --- |
| AntJob.Server | ลอจิกเซิร์ฟเวอร์ของศูนย์จัดตาราง: เมทาดาทาของ Job & Task, การแบ่งสไลซ์, การมอบหมาย และนโยบายลองใหม่ |
| AntJob.Web | แพลตฟอร์มจัดการแบบภาพที่สร้างบน NewLife.Cube: การแยกแอปแบบหลายผู้เช่า, สิทธิ์, การตรวจสอบ |
| AntJob (ไลบรารี) | SDK ฝั่งไคลเอนต์: นามธรรมของ Scheduler และ Handler, การสื่อสารเครือข่าย, ตัวห่อบริบท |
| AntJob.Extensions | ประเภทการจัดตารางเพิ่มเติม: SqlMessage, DataHandler, MessageHandler, CSharpHandler ฯลฯ |
| Samples | โปรเจ็กต์ตัวอย่าง (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | เอนจินจัดตารางหลักที่จัดการวงจรชีวิตของ Handler และการกระจายงาน |
| Handler | คลาสฐานของโมดูลธุรกิจ; แต่ละโมดูลอิมพลีเมนต์ `Execute` / `ExecuteAsync` |
| IJobProvider | ผู้ให้บริการแหล่งงานที่รองรับทั้งแบบเครือข่าย ภายในเครื่อง และแหล่งกำหนดเอง |
| JobContext | สภาพแวดล้อมการทำงานและสถานะของงานหนึ่ง รวมถึงสถิติและตัวช่วยบันทึก |

</details>

<details>
<summary><b>ความน่าเชื่อถือและความสอดคล้อง</b> (6)</summary>

| การรับประกัน | กลไกการทำงาน |
| --- | --- |
| การมอบหมายงานแบบอะตอมมิก | ID ของงานหนึ่ง ๆ ถูกยึดโดยโหนดเดียวเท่านั้น |
| สเตตแมชชีน | พร้อม -> กำลังประมวลผล -> เสร็จสิ้น / ผิดพลาด / ยกเลิก |
| ลองใหม่อัตโนมัติ | งานที่ล้มเหลวจะถูกลองใหม่หลังหน่วงเวลา (ค่าเริ่มต้น 1 นาที) สูงสุด N ครั้ง (กำหนดได้) |
| กลไกรีเซ็ต | รีเซ็ตช่วงเวลาย้อนหลังเป็นชุดเพื่อคำนวณใหม่ (backfill / แก้ไข) |
| Idempotency | ลอจิกธุรกิจควรเขียนแบบ idempotent (ทำงานซ้ำได้ผลลัพธ์เดิม) โดยอิงคีย์หลัก/หน้าต่างเวลา |
| Heartbeat และตารางออนไลน์ | ตรวจจับโหนดออนไลน์/ออฟไลน์แบบเรียลไทม์ รองรับการขยายแบบยืดหยุ่น |

</details>

<details>
<summary><b>การกำหนดค่า</b> (7)</summary>

| ค่าตั้ง | ความหมาย |
| --- | --- |
| `Server` | ที่อยู่ของศูนย์จัดตาราง `http(s)://` ใช้ช่องทาง HTTP + WebSocket ส่วน `tcp://` ใช้ช่องทางที่เข้ากันได้กับ RPC เช่น `https://a.example.com,https://b.example.com` หรือ `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | ข้อมูลรับรองสำหรับแยกแอปพลิเคชัน ลงทะเบียนอัตโนมัติหรือแจกจ่ายด้วยมือ |
| `Debug` | สวิตช์ดีบักที่แสดงบันทึกละเอียดขึ้น |
| `UseRegistry` | จะแก้ไขที่อยู่บริการผ่าน registry ของ Stardust หรือไม่ (ค่าเริ่มต้น true); ตั้งเป็น false เมื่อเชื่อมต่อผ่านเกตเวย์โดยตรง |
| `MessageIdlePeriod` | รอบการร้องขอเมื่อว่างของงานประเภทข้อความ หน่วยเป็นวินาที (ค่าเริ่มต้น 15); การแจ้งเตือนข้อความผ่านช่องทาง HTTP จะปลุกให้ทำงานทันที |
| ฐานข้อมูล | การเชื่อมต่อฝั่ง Web/Server สร้างตารางอัตโนมัติผ่าน reverse engineering ของ XCode |
| การผสานกับ Stardust | ความสามารถ registry, APM และศูนย์การกำหนดค่าแบบเลือกได้สำหรับฝั่ง Web/Server |

</details>

<details>
<summary><b>กลไกส่วนขยาย</b> (6)</summary>

| กลไก | วิธีใช้ |
| --- | --- |
| ตัวจัดการงานกำหนดเอง | สืบทอด `Handler` โอเวอร์ไรด์ `Execute(JobContext ctx)` และคืนจำนวนรายการที่ประมวลผลสำเร็จ |
| ผู้ให้บริการแหล่งข้อมูลกำหนดเอง | อิมพลีเมนต์ `IJobProvider` (เช่น Kafka / Redis Stream / REST) |
| การจัดตารางจากข้อความ | `MessageHandler` เปลี่ยนเนื้อหาข้อความใด ๆ ให้เป็นงาน |
| SQL / ขับเคลื่อนด้วยข้อมูล | `SqlMessage` + `DataHandler` สแกนและแบ่งสไลซ์ข้อมูล |
| สคริปต์ไดนามิก | `CSharpHandler` ช่วยให้ทดลองผิดลองถูกได้เร็วผ่านสคริปต์ (ควรจำกัดสิทธิ์ในระบบจริง) |
| การแพ็กเกจแบบปลั๊กอิน | strong name และการรองรับหลาย TFM ทำให้ Handler อยู่ในแอสเซมบลีแยกและเสียบใช้งานได้ทันที |

</details>

<details>
<summary><b>ประสิทธิภาพและการวางแผนกำลังการผลิต</b> (7)</summary>

| หัวข้อ | แนวทาง |
| --- | --- |
| ปริมาณสไลซ์ต่อ Job | ประวัติงานสะสมได้ถึงระดับหมื่นล้านรายการ ขึ้นกับความจุของฐานข้อมูล |
| Throughput ต่อโหนด | ขึ้นกับลอจิกธุรกิจของ Handler; โอเวอร์เฮดการจัดตารางของเฟรมเวิร์กน้อยมาก (ควบคุมการจัดตารางในหน่วยความจำ) |
| แรงกดดันต่อ GC | ภายในใช้ object pool และแคช จึงได้ประโยชน์จากการปรับแต่งของ NewLife.Core |
| ความละเอียดของสไลซ์ | ควรรักษาระดับปานกลาง; สไลซ์ที่ละเอียดเกินไปจะเพิ่มโอเวอร์เฮดของเมทาดาทาการจัดตาราง |
| แรงกดดันต่อฐานข้อมูล | ใช้ I/O แบบแบตช์หรือแคชเพื่อลดภาระของฐานข้อมูล |
| หน้าต่างการคำนวณขนาดใหญ่ | ควรใช้โหมด Data พร้อมลูปช่วงย่อย |
| มาตราส่วนที่พิสูจน์แล้ว | การส่ง SMS จำนวนมากของกองทุน, การแบ่งสไลซ์ 6 พันล้านแถวจากตารางเดียว, 12 ล้านคำสั่งซื้อด่วนต่อวัน, บันทึกการทำความสะอาดข้อมูลระดับหมื่นล้าน และการจัดตารางระดับล้านล้านรายการต่อปี |

</details>

<details>
<summary><b>แนวคิดหลัก</b> (5)</summary>

| แนวคิด | ความหมาย |
| --- | --- |
| Job | การกำหนดค่างาน: เวลา/step/Cron/โหมด/ขีดจำกัดคอนเคอเรนซี ฯลฯ |
| Task | หน่วยปฏิบัติงานที่เล็กที่สุดหลังสร้างอินสแตนซ์ของ Job พร้อมจุดเวลาหรือช่วงเวลาและเนื้อหาข้อความ |
| Handler | ผู้ถือลอจิกธุรกิจที่วงจรชีวิตถูกจัดการโดย Scheduler |
| JobContext | บริบทการทำงานของงานหนึ่ง รวมถึง Task, สถิติ และตัวช่วยบันทึก |
| IJobProvider | ผู้ให้บริการแหล่งงาน (เครือข่าย/ภายในเครื่อง/กำหนดเอง) |

</details>

<details>
<summary><b>เปรียบเทียบกับระบบจัดตารางอื่น</b> (4)</summary>

| ระบบ | AntJob ต่างอย่างไร |
| --- | --- |
| Quartz.NET | ไลบรารีจัดตาราง/Cron ล้วน; AntJob เพิ่มการแบ่งสไลซ์ข้อมูล/ข้อความ การคำนวณใหม่ และการแบ่งชาร์ดคลัสเตอร์แบบง่าย |
| Hangfire | งานเบื้องหลังแบบเพอร์ซิสต์; AntJob เน้นการแบ่งสไลซ์เวลา/ข้อมูลอย่างต่อเนื่อง มากกว่าคิวงานแบบครั้งเดียว |
| XXL-JOB | ระบบนิเวศ Java; AntJob เป็น .NET โดยกำเนิด พร้อมหลายโหมดที่เป็นหนึ่งเดียวและสคริปต์ไดนามิก |
| Airflow | การประสานงานแบบ DAG; AntJob เบากว่าและเน้นการประมวลผลหน้าต่างความถี่สูง และสามารถเสริมกับ Airflow ได้ |

</details>

<details>
<summary><b>คำถามที่พบบ่อย</b> (5)</summary>

| คำถาม | คำตอบ |
| --- | --- |
| ทำไมงานจึงหยุดไว้เป็นค่าเริ่มต้นหลังลงทะเบียน? | เพื่อป้องกันการเริ่มทำงานจำนวนมากก่อนกำหนดพารามิเตอร์; เปิดใช้งานด้วยมือในคอนโซลเว็บ |
| จะคำนวณข้อมูลหนึ่งเดือนใหม่ได้อย่างไร? | เปลี่ยนเวลาเริ่มในแผงงาน, รีเซ็ตช่วงเวลาที่ระบุ หรือเลือกงานหลายรายการแล้วรีเซ็ต |
| งานที่ล้มเหลวจะบล็อกงานถัดไปหรือไม่? | ไม่; งานที่ล้มเหลวจะถูกลองใหม่แบบหน่วงเวลา ขณะที่หน้าต่างอื่นยังคงถูกจัดตารางต่อ |
| ใช้เฉพาะ HTTP/WebSocket ได้ไหม? | ได้ ตั้ง `Server` เป็นที่อยู่ `http://` หรือ `https://` แล้วไคลเอนต์จะใช้ HTTP REST + การแจ้งเตือนผ่าน WebSocket โดยอัตโนมัติ ไม่ต้องมี AntServer แยก; ที่อยู่ `tcp://` ยังใช้ช่องทางที่เข้ากันได้กับ RPC |
| จะจำกัดความเสี่ยงของสคริปต์อย่างไร? | ปิด CSharpHandler ที่ไม่ได้ใช้ หรือแยกไปยังโปรเซสแยกที่มีสิทธิ์น้อยที่สุด |

</details>

<details>
<summary><b>ความคืบหน้าการอัปเกรด v4</b> (5)</summary>

| หัวข้อ | สถานะ |
| --- | --- |
| การเข้าถึงผ่าน HTTP | เสร็จแล้ว: AntWeb ให้บริการจัดตาราง ไม่ต้องมี AntServer; การแจ้งเตือนขาลงผ่าน WebSocket มาพร้อมช่องทาง HTTP |
| การจัดตารางตามเวลาที่ปรับปรุงแล้ว | เสร็จแล้ว: รองรับนิพจน์ Cron และค่อย ๆ แทนที่การเดินหน้าแบบ Start+Step คงที่ |
| งานที่สร้างล่วงหน้า | วางแผนไว้: รันตรงเวลาพอดี (ปรับความแม่นยำ ยังต้องประเมิน) |
| การหน่วงงานระหว่างทำงาน | เสร็จแล้ว: ขอหน่วงเวลาได้ระหว่างทำงานโดยไม่นับเป็นความล้มเหลว |
| โหมดการจัดตารางเพิ่มเติม | วางแผนไว้: AntAgent แบบปกติ รวมการจัดตาราง SQL / C# และจะมีโหมดดึงและโหมดผลักตามมา |

</details>

<details>
<summary><b>โรดแมปหลัง v4</b> (4)</summary>

| หัวข้อ | คำอธิบาย |
| --- | --- |
| API หน่วงงานระหว่างทำงาน | ประเมินการหน่วงระหว่างทำงานและรันภายหลังโดยไม่นับเป็นข้อผิดพลาด |
| ช่องทางการแจ้งเตือนแบบปลั๊กอิน | อีเมล / Webhook / WeCom และช่องทางอื่น ๆ |
| การส่งออกเมตริกการตรวจสอบ | การส่งออกหลายมิติสำหรับ Prometheus / OpenTelemetry |
| เลเยอร์ DAG แบบเลือกได้ | การประสานงาน DAG / การพึ่งพากัน หลังแกนหลักเสถียรแล้ว |

</details>

### ไดอะแกรมสถาปัตยกรรม

โทโพโลยีของคอมโพเนนต์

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

แอปพลิเคชันงาน (อิมพลีเมนต์ IJob)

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

สถาปัตยกรรมหลัก/สำรองของศูนย์จัดตาราง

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

## แผนผังระบบนิเวศ

NewLife คือระบบนิเวศแบบหลายชั้นของโปรเจ็กต์โอเพนซอร์สที่แยกเวอร์ชันจากกัน แผนผังด้านล่างใช้ร่วมกันแบบคำต่อคำในทุกคลังของ NewLife; แต่ละโปรเจ็กต์ลิงก์ไปยังคลังของตนและแพ็กเกจ NuGet หลัก

| โปรเจ็กต์ | หน้าที่ | ดาวน์โหลด |
| --- | --- | --- |
| **รากฐาน** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | การบันทึก, การกำหนดค่า, แคช, เครือข่าย, การทำให้เป็นอนุกรม, การจัดตารางเวลา และ APM tracing | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | มิดเดิลแวร์ข้อมูล: ตารางเดี่ยวระดับหมื่นล้านแถว, sharding อัตโนมัติ, การแยกอ่าน/เขียน, ฐานข้อมูลกว่า 10 ตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | ไลบรารีเครือข่ายประสิทธิภาพสูง: 1.77M pps / 14.5 Gbps บนเครื่องเดียว (TCP 1KB, 2026-10), การเชื่อมต่อ TCP อายุยาว 4M รายการ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | การสื่อสารโปรโตคอลและกรอบ RPC สำหรับแอปพลิเคชันไคลเอนต์/เซิร์ฟเวอร์และอุปกรณ์ IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | ติดตั้งแอปพลิเคชัน .NET เป็นดีมอนของระบบปฏิบัติการ: บริการ Windows และ systemd บน Linux | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | เทมเพลตโปรเจ็กต์ `dotnet new` สำหรับโปรเจ็กต์คอนโซล, เว็บ, API, บริการ, ข้อมูล และ IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **ข้อมูลและข้อความ** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | ไคลเอนต์ Redis ที่มีความหน่วงระดับไมโครวินาที ล้านครั้งต่อวินาที และคิวข้อความในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | ไคลเอนต์ RocketMQ แบบ managed ล้วน สำหรับ Apache RocketMQ และ Alibaba Cloud Message Queue | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | ไคลเอนต์และเซิร์ฟเวอร์ MQTT รวมถึงการเชื่อมต่อ Alibaba Cloud IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | ฐานข้อมูลไฮบริดใน C#: แบบฝังตัวหรือแบบเครือข่าย, รีเลชันแนล, อนุกรมเวลา, คิวข้อความ และ KV ในตัวเดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | ไดรเวอร์ MySql และเลเยอร์ตัวช่วยที่สร้างบนสแตกข้อมูลของ NewLife | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | ไดรเวอร์ TDengine ADO.NET แบบ managed ล้วน พร้อมการขนส่ง REST, WebSocket และ RPC แบบเนทีฟ ไม่ต้องพึ่งไบนารีเนทีฟ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ไดรเวอร์ Presto/Trino ADO.NET แบบ C# ล้วน ไม่มีดีเพนเดนซีจากบุคคลที่สาม และผสานกับ ORM ของ XCode | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **เว็บและระบบกระจาย** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | กรอบแพลตฟอร์มผู้ดูแลระบบที่รวดเร็ว: สิทธิ์, SSO, เซิร์ฟเวอร์ OAuth และโครง CRUD | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | ตัวอย่างฟรอนต์เอนด์แบบแยกส่วนสำหรับ Cube: แบ็กเอนด์ WebAPI พร้อม Swagger และไคลเอนต์ React, Vue และ Blazor | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | แพลตฟอร์มบริการแบบกระจาย: การจัดการโหนด, APM, ศูนย์การกำหนดค่า, registry และศูนย์ Release | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | แพลตฟอร์มจัดงานแบบกระจายและการจัดตารางข้อมูลแบบเรียลไทม์ พร้อม sharding, retry และ backfill | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI และ Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | ไคลเอนต์แบบรวมศูนย์สำหรับผู้ให้บริการ LLM 46 ราย พร้อม ChatAI แอปแชทเว็บที่พร้อมใช้งาน | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | รากฐาน imaging แบบ managed ล้วน: โมเดลพิกเซล, สัญญา codec, การวาด และเมทาดาทา โดยไม่พึ่งไบนารีเนทีฟ | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | อัลกอริทึม Vision: OCR, บาร์โค้ด, การตรวจจับวัตถุ และการจดจำใบหน้า บนพื้นฐาน NewLife.Imaging | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | แมชชีนเลิร์นนิงแบบตารางสำหรับ .NET: เปลี่ยนตารางฐานข้อมูลและชีต Excel เป็นโมเดลพยากรณ์และจำแนกที่นำไปใช้ได้จริง | — |
| **อุตสาหกรรมและ IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | ไลบรารีมาตรฐาน IoT ที่กำหนดสัญญาโปรโตคอลและนามธรรมของอุปกรณ์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | การใช้งาน Modbus TCP/RTU/ASCII บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | โปรโตคอล PLC ของ Siemens บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | โปรโตคอล PLC ของ Omron บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | โปรโตคอล PLC Mitsubishi Melsec บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | ไดรเวอร์สื่อสาร PLC ของ Schneider ที่สร้างบน Modbus TCP | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | ไคลเอนต์ OPC สำหรับการเข้าถึงข้อมูลอุตสาหกรรม | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | สแตกโปรโตคอล BACnet สำหรับระบบอัตโนมัติในอาคาร | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | โปรโตคอล LoRaWAN กำลังส่งต่ำแบบเครือข่ายกว้าง สำหรับการเชื่อมต่อ IoT ระยะไกล | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | แพลตฟอร์ม IoT โอเพนซอร์สแบบเบา พร้อมการจัดการเกตเวย์และอุปกรณ์ | — |
| **โทรมาติกส์ยานพาหนะ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | โปรโตคอลระบุตำแหน่งยานพาหนะ JT/T 808: ข้อความกว่า 70 ชนิด, 2011/2013/2019 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | โปรโตคอลแพลตฟอร์มถึงแพลตฟอร์ม JT/T 809 สำหรับหน่วยงานขนส่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | วิดีโอในรถ JT/T 1078: การแยกวิเคราะห์ RTP, remux เป็น FLV/fMP4 และการสตรีมสด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **คอมโพเนนต์เฉพาะทาง** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | แพ็กเกจเดียวสำหรับ Excel, Word, PPT, PDF และรูปแบบเอกสารกว่า 15 แบบ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | เสียงข้ามแพลตฟอร์ม: codec, I/O อุปกรณ์, DSP, คอนเทนเนอร์ และสตรีมมิ่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | codec วิดีโอ, รูปแบบคอนเทนเนอร์, การประมวลผลเฟรม และสตรีมมิ่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | อินเทอร์เฟซแบบรวมศูนย์เหนือ Baidu, AMap, Tencent และ Tianditu พร้อม geocoding และการแปลงพิกัด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | การระบุตำแหน่ง IPv4 ด้วยฐานข้อมูลออฟไลน์แบบ memory-mapped และ API ออนไลน์เป็นตัวสำรอง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | ไลบรารีระบุวันหยุดจีนและวันทำการชดเชย พร้อมข้อมูลรายปีในตัวและรองรับเทศกาลจันทรคติ ทำงานแบบออฟไลน์ทั้งหมด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **เครื่องมือและผลิตภัณฑ์** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | กล่องเครื่องมือนักพัฒนา: เครือข่าย, พอร์ตอนุกรม, การเข้ารหัส, regex, Modbus และ MQTT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | ส่วนขยายการทดสอบหน่วย: คลาสฐานสำหรับทดสอบ, การทดสอบแบบขับด้วยข้อมูล และตัวช่วย dependency injection | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | ระบบจัดการซอร์สโค้ด Git ที่โฮสต์เอง | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | ติดตั้งรันไทม์ .NET ที่ตรงกันโดยอัตโนมัติเมื่อเปิดจากโฮสต์รุ่นเก่า | — |

> ป้ายแสดงแพ็กเกจหลักของแต่ละโปรเจ็กต์; แพ็กเกจธีม ส่วนขยาย และแพ็กเกจดาวเทียมแสดงอยู่ในหน้า NuGet ของแต่ละโปรเจ็กต์ แพ็กเกจกว่า 30 รายการที่ไม่ได้ระบุไว้ที่นี่ (FTP, ส่วนขยาย Office, ไดรเวอร์โปรโตคอล และอื่น ๆ) มีอยู่ใน[องค์กร NewLifeX](https://github.com/NewLifeX) และบน [newlifex.com](https://newlifex.com)

## เอกสาร

| เอกสาร | คำอธิบาย |
| --- | --- |
| [ข้อกำหนด](Doc/需求文档.md) | วิสัยทัศน์ เป้าหมายหลัก ข้อกำหนดเชิงฟังก์ชันของ 7 โมดูลหลัก และรายการที่เลื่อนออกไป |
| [รายการฟีเจอร์](Doc/功能清单.md) | การติดตามสถานะสามมิติ (การใช้งาน/การทดสอบ/คอมเมนต์) ของ 85 ฟีเจอร์ (รวมถึงการตรวจสอบการแยกที่บังคับ) |
| [สถาปัตยกรรม](Doc/架构设计.md) | สถาปัตยกรรมแบบหลายชั้น หน้าที่ของคอมโพเนนต์หลัก ไดอะแกรมลำดับของกระบวนการสำคัญ และการตัดสินใจเชิงออกแบบ |
| [การปรับใช้ HTTP และ WebSocket](Doc/HTTP与WebSocket部署.md) | การกำหนดค่าเกตเวย์ การกระจายผ่าน Redis ขั้นตอนการย้ายระบบ และเช็กลิสต์การแก้ปัญหา |
| [เบนช์มาร์กของคอมโพเนนต์หลัก](Doc/Benchmark/核心组件性能测试.md) | ข้อมูลเบนช์มาร์กและคำแนะนำการปรับแต่งสำหรับนิพจน์เวลา การแทนที่เทมเพลต และการแยกวิเคราะห์ SQL fragment |

- บทแนะนำ: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- เดโมสด: [http://ant.newlifex.com](http://ant.newlifex.com/)
- กฎสำหรับ README หลายภาษา: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## การมีส่วนร่วม

### การบิลด์และการทดสอบ

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` ทำการบิลด์ รันการทดสอบ และตรวจสอบการแปลรวมทั้งตัวสลับภาษาใน README
- การตรวจสอบ README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` และ `pwsh -File check-readme-structure.ps1`
- เบนช์มาร์ก: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### โครงสร้างคลัง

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

### การเผยแพร่

พุชแท็กที่ขึ้นต้นด้วย `v` (เช่น `v5.0.2026.1024`) เพื่อเรียกใช้ `.github/workflows/publish.yml` เวิร์กโฟลว์จะแพ็ก `AntJob`, `AntJob.Extensions` และ `AntJob.Web` เผยแพร่ไปยัง NuGet.org และ GitHub Packages และสร้าง GitHub Release ซึ่งบันทึกย่อดึงมาจากส่วนที่ตรงกันของ `ChangeLog.md` (แอสเซ็ตประกอบด้วย nupkg และ snupkg) การรันด้วยมือจะเผยแพร่เฉพาะแพ็กเกจและไม่สร้าง Release คอมมิตบน master ที่แตะ `AntJob/` หรือ `AntJob.Extensions/` จะสร้างแพ็กเกจเบตาผ่าน `publish-beta.yml` ด้วย

### ข้อเสนอแนะ

- ก่อนส่ง ให้แน่ใจว่า `dotnet build` และการทดสอบที่เกี่ยวข้องผ่าน; ปฏิบัติตามสไตล์โค้ดของคลัง
- รายงานบั๊กและข้อเสนอแนะผ่าน [Issue](https://github.com/NewLifeX/AntJob/issues); ยินดีรับ Star และ PR

## ทีมงาน

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

ทีม NewLife ก่อตั้งในปี 2002 และใช้เวลากว่าสองทศวรรษในระบบนิเวศ .NET และ IoT ดูแลโปรเจ็กต์โอเพนซอร์สเกือบ 100 โปรเจ็กต์ (44 โปรเจ็กต์เป็นแกนของแผนผังนี้) และส่งมอบโซลูชันซอฟต์แวร์และฮาร์ดแวร์แบบครบวงจรสำหรับอุตสาหกรรมพลังงาน โลจิสติกส์ การแพทย์ การควบคุมอุตสาหกรรม และอินเทอร์เน็ต เรายึดคติว่า "การเรียนรู้ไม่มีอาวุโส ผู้เชี่ยวชาญคือผู้ที่ได้รับความนับถือ"

คอมโพเนนต์โอเพนซอร์สถูกดาวน์โหลด <!--nuget-total:start-->6.48M<!--nuget-total:end--> ครั้งจาก NuGet (ทั้งระบบนิเวศ ณ 2026-10)

เว็บไซต์: https://newlifex.com · องค์กรโอเพนซอร์ส: https://github.com/NewLifeX

<details>
<summary>บัญชีทางการ WeChat: 智能大石头 (สแกนเพื่อติดตาม)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## สัญญาอนุญาต

โปรเจ็กต์นี้อยู่ภายใต้สัญญาอนุญาต [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team คุณสามารถใช้งาน ดัดแปลง และแจกจ่ายต่อได้อย่างอิสระ

> หากโปรเจ็กต์นี้เป็นประโยชน์กับคุณ ยินดีต้อนรับให้กด Star แชร์ให้ทีมของคุณ หรือเสนอข้อปรับปรุงผ่าน Issue/PR
