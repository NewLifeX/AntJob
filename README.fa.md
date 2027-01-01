# NewLife.AntJob - زمان‌بندی مورچه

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ ممکن است این ترجمه از نسخه اصلی عقب‌تر باشد؛ نسخه معتبر [English README](README.md) است.

**AntJob** یک پلتفرم زمان‌بندی کارهای توزیع‌شده و داده‌های بلادرنگ است که کاملاً با .NET ساخته شده است: هر کار بزرگ به برش‌های موازی زمانی/داده تقسیم می‌شود، به گره‌های اجرایی کشسان فرستاده می‌شود، در صورت خطا دوباره تلاش می‌شود و برای پرکردن عقب‌افتادگی بازپخش می‌شود، و یک کنسول وب برای پایش زنده دارد.

متن‌باز: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
آموزش: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
نسخه نمایشی زنده (محیط میزبانی‌شده): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**محتوا**: [شروع سریع](#شروع-سریع) · [ویژگی‌های اصلی](#ویژگیهای-اصلی) · [نقشه زیست‌بوم](#نقشه-زیستبوم) · [مستندات](#مستندات) · [مشارکت](#مشارکت) · [تیم](#تیم) · [مجوز](#مجوز)

## شروع سریع

### نصب

```bash
dotnet add package NewLife.AntJob
```

### قالب (توصیه‌شده)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### نمونه حداقلی

کد منبع زیر در [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent) قرار دارد. یک پروژه .NET Core 3.1+ بسازید و AntJob را از NuGet ارجاع دهید. یک Scheduler نمونه‌سازی کنید و یک ارائه‌دهنده شبکه پیکربندی کنید.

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

نخستین گرداننده کار زمان‌بندی‌شده را اضافه کنید:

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

گرداننده‌های کار باید از `Handler` ارث‌بری کنند و `Execute` را برای پیاده‌سازی منطق کسب‌وکار بازنویسی کنند. مقادیر Time و Step که در سازنده تنظیم می‌شوند فقط برای نخستین ثبت استفاده می‌شوند؛ تغییرات بعدی در کنسول انجام می‌شود.

یا از یک گرداننده کار زمان‌بندی‌شده ناهمگام استفاده کنید:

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

### اجرا

در نخستین اجرا، بر پایه پیکربندی `AntSetting` به‌طور خودکار تلاش می‌کند به `tcp://127.0.0.1:9999` و `tcp://ant.newlifex.com:9999` (فعال/آماده‌به‌کار) متصل شود. اگر `Server` با نشانی `http(s)://` پیکربندی شده باشد، به‌طور خودکار به کانال HTTP سوئیچ می‌کند و اعلان‌های پایین‌دستی را از طریق WebSocket دریافت می‌کند.

نمونه لاگ:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### کنسول وب و بازنشانی

AntJob.Web را مستقر کنید (IIS / Kestrel / Docker) و سپس تنظیم Server کلاینت را به نشانی سرویس آن تغییر دهید. نیازی به AntServer جداگانه نیست:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

پس از ورود کلاینت، از طریق ضربان‌های HTTP یک اتصال WebSocket دیرپا به `/AntJob/Notify` برقرار می‌کند تا اعلان‌های تغییر کار و رسیدن پیام را دریافت کند؛ وقتی WebSocket در دسترس نباشد، همچنان با بازه نظرسنجی کار می‌کند. به‌محض فعال‌شدن یک کار در کنسول، مرکز زمان‌بندی وظایف را بر حسب نقطه زمانی برش می‌دهد و توزیع می‌کند: می‌توانید جزئیات وظیفه را ببینید، خطاها را دوباره اجرا کنید و وظایف را به‌صورت دسته‌ای بازنشانی کنید تا تاریخچه دوباره محاسبه شود. چند Agent اجرا کنید تا مقیاس افقی بگیرید — هر وظیفه دقیقاً توسط یک گره اجرا می‌شود و خطاها طبق سیاست دوباره تلاش می‌شوند.

### فقط زمان‌بندی فایل محلی

وقتی `NetworkJobProvider` پیکربندی نشده باشد، ارائه‌دهنده محلی پیش‌فرض استفاده می‌شود که برای اشکال‌زدایی آفلاین روی یک ماشین مناسب است.

### Docker (نمونه)

> هنوز تصویر رسمی ارائه نشده است؛ می‌توانید یکی را در سازمان خود بسته‌بندی کنید:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### توپولوژی‌های استقرار

| توپولوژی | توضیح |
| --- | --- |
| تک‌نمونه | Web + Server + JobApp روی یک ماشین برای توسعه و آزمون |
| دسترس‌پذیری بالا با دو مرکز | دو نشانی مرکز زمان‌بندی جداشده با کاما (فعال/آماده‌به‌کار) همراه با جابه‌جایی خودکار کلاینت |
| خوشه چنداجرایی | چند گره اجرایی، گروه‌بندی‌شده بر حسب کسب‌وکار یا بار، متصل به یک مرکز زمان‌بندی یکپارچه |
| ترکیبی | دو مرکز + چند گره اجرایی در محیط تولید؛ خوشه‌های جداگانه برای آزمون/استیجینگ |

## ویژگی‌های اصلی

AntJob با ایده «مورچه‌هایی که خانه را جابه‌جا می‌کنند» هر کار بزرگ را به قطعه‌های کوچک قابل اجرای موازی تقسیم می‌کند. این ایده در سال 2008 در لوجیازوی شانگهای و در بحران مالی، در پاسخ به نیاز فوری مؤسسات مالی به تحلیل داده کم‌هزینه و پربازده زاده شد. سامانه‌های قابل مقایسه شامل XxlJob، Quartz، Hangfire، Airflow (در برخی سناریوها) و خوشه‌های اسکریپت زمان‌بندی‌شده خودساخته است؛ AntJob بر «برش داده/زمان + تلاش مجدد + چند حالت یکپارچه» و یکپارچگی غیرنفوذی با زیست‌بوم .NET موجود سازمان تأکید دارد و با زمان‌بندی در مقیاس تریلیون و ده‌ها میلیارد رکورد پاک‌سازی داده اعتبارسنجی شده است.

<details>
<summary><b>کاربردهای معمول</b> (4)</summary>

| سناریو | چرا AntJob مناسب است |
| --- | --- |
| لاگ / سفارش / تراکنش / داده دستگاه در حجم انبوه | استخراج پیوسته و محاسبه بلادرنگ روی مجموعه‌داده‌های پیوسته رشدیابنده |
| تجمیع غلتان بر حسب پنجره زمانی | پنجره‌های ثانیه / دقیقه / ساعت / روز / Cron سفارشی برش‌به‌برش محاسبه می‌شوند |
| پرکردن عقب‌افتادگی داده و محاسبه دوباره | بازه‌های تاریخی می‌توانند بدون تأثیر بر پنجره‌های زنده بازنشانی و بازپخش شوند |
| پردازش دسته‌ای با هم‌روندی بالا | توزیع‌شده در مراکز داده با تعداد کشسان گره‌ها |

</details>

<details>
<summary><b>توانمندی‌های هسته</b> (11)</summary>

| توانمندی | چه چیزی به شما می‌دهد |
| --- | --- |
| چند حالت زمان‌بندی | زمان، پنجره داده، پیام، Cron، دستورهای SQL و اسکریپت‌های پویای C# |
| برش زمان/داده کار | تا ریزدانگی ثانیه، همراه با جبران عقب‌افتادگی، پرکردن و بازنشانی دسته‌ای |
| تحویل مطمئن وظیفه | تلاش مجدد خودکار با تأخیر در صورت خطا، با تحمل خطاهای موقت وابستگی |
| خوشه کشسان | گره‌های اجرایی طبیعتاً بی‌حالت که هر زمان افقی یا عمودی مقیاس می‌شوند |
| پروتکل‌های ارتباطی | HTTP REST + اعلان‌های پایین‌دستی WebSocket (پیش‌فرض توصیه‌شده)، سازگار با NewLife.Remoting TCP RPC |
| پایش بصری | کنسول وب برای نمودارهای بلادرنگ کار، وضعیت وظیفه و گره‌های آنلاین |
| پنل کار | تنظیم پویای پارامترها به‌همراه آمار زمان اجرا از کنسول |
| ارائه‌دهنده‌های قابل اتصال | پیاده‌سازی‌های `IJobProvider` برای منابع شبکه، فایل و سفارشی محلی |
| وابستگی‌های سبک | هسته به زیست‌بوم خود NewLife (لاگ، پیکربندی، ردیابی) تکیه دارد و پیچیدگی بیرونی را کم می‌کند |
| چندپلتفرمی و چند TFM | از .NET Framework 4.5 تا .NET 8/9 |
| نام‌گذاری قوی و سازگاری بلندمدت | مناسب استقرار خصوصی سازمانی و بسته‌بندی ثانویه |

</details>

<details>
<summary><b>حالت‌های زمان‌بندی</b> (5)</summary>

| حالت | کاربرد، ریزدانگی و فیلدهای کلیدی |
| --- | --- |
| زمان / Cron | وظایف دوره‌ای عمومی با ریزدانگی ثانیه تا Cron، اداره‌شده توسط `Job.Time` / `Cron`؛ عبارت‌های Cron بازه‌های ثابت Start+Step را جایگزین می‌کنند |
| داده (پنجره زمانی) | داده‌های تازه‌اضافه‌شده را برش‌به‌برش زمانی پردازش می‌کند (از ثانیه تا هر پنجره)، اداره‌شده توسط Start / End؛ پنجره‌های ازدست‌رفته خودکار پر می‌شوند، ایده‌آل برای محاسبه غلتان روی جدول‌های ژورنال و لاگ |
| پیام | حالت غیرفعال و بلادرنگ پیام‌محور: `Body` یک پیام پوش یا صف بیرونی به یک وظیفه تبدیل می‌شود |
| SQL / داده‌محور | یک جدول داده را پیمایش و بر حسب کلید اصلی/زمان برش می‌دهد (دسته‌ای)؛ مؤلفه‌ای افزونه که غالباً برای پرکردن عقب‌افتادگی تاریخی یا مهاجرت انبوه استفاده می‌شود |
| اسکریپت پویا C# | آزمایش سریع و به‌روزرسانی داغ برای منطق کوچک؛ اسکریپت در زمان اجرا کامپایل و اجرا می‌شود، با محدودیت‌های مجوز/سندباکس |

</details>

<details>
<summary><b>معماری و ماژول‌های هسته</b> (9)</summary>

| مؤلفه | مسئولیت |
| --- | --- |
| AntJob.Server | منطق سرور مرکز زمان‌بندی: فراداده Job و Task، برش، تخصیص و سیاست تلاش مجدد |
| AntJob.Web | پلتفرم مدیریت بصری ساخته‌شده روی NewLife.Cube: جداسازی App چندمستأجری، مجوزها، پایش |
| AntJob (کتابخانه) | SDK کلاینت: انتزاع‌های Scheduler و Handler، ارتباط شبکه، پوشش‌های زمینه |
| AntJob.Extensions | انواع زمان‌بندی افزونه: SqlMessage، DataHandler، MessageHandler، CSharpHandler و غیره |
| Samples | پروژه‌های نمونه (HisAgent، HisData، HisWeb، HelloWork) |
| Scheduler | موتور زمان‌بندی هسته که چرخه عمر گرداننده‌ها و توزیع وظیفه را مدیریت می‌کند |
| Handler | کلاس پایه ماژول‌های کسب‌وکار؛ هر ماژول `Execute` / `ExecuteAsync` را پیاده‌سازی می‌کند |
| IJobProvider | ارائه‌دهنده منبع وظیفه با پشتیبانی از منابع شبکه، محلی و سفارشی |
| JobContext | محیط اجرا و وضعیت یک وظیفه، شامل آمار و کمک‌تابع‌های لاگ |

</details>

<details>
<summary><b>اطمینان و سازگاری</b> (6)</summary>

| تضمین | نحوه کار |
| --- | --- |
| تخصیص اتمی وظیفه | یک شناسه وظیفه مشخص دقیقاً توسط یک گره گرفته می‌شود |
| ماشین حالت | Ready -> Processing -> Completed / Error / Cancelled |
| تلاش مجدد خودکار | وظایف ناموفق پس از تأخیر (پیش‌فرض 1 دقیقه) تا N بار (قابل پیکربندی) دوباره تلاش می‌شوند |
| سازوکار بازنشانی | بازنشانی دسته‌ای یک بازه تاریخی برای محاسبه دوباره (پرکردن / اصلاح) |
| خودتوانی | منطق کسب‌وکار باید نوشتن خودتوان (idempotent) بر پایه کلید اصلی/پنجره زمانی پیاده کند |
| ضربان قلب و جدول آنلاین | تشخیص بلادرنگ آنلاین/آفلاین بودن گره، با پشتیبانی از مقیاس‌پذیری کشسان |

</details>

<details>
<summary><b>پیکربندی</b> (7)</summary>

| تنظیم | معنا |
| --- | --- |
| `Server` | نشانی(های) مرکز زمان‌بندی. `http(s)://` از کانال HTTP + WebSocket، `tcp://` از کانال سازگار با RPC استفاده می‌کند، مثلاً `https://a.example.com,https://b.example.com` یا `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | اعتبارنامه‌های جداسازی برنامه، خودکار ثبت یا دستی توزیع می‌شوند |
| `Debug` | کلید اشکال‌زدایی که لاگ‌های ریزتر تولید می‌کند |
| `UseRegistry` | آیا نشانی‌های سرویس از طریق رجیستری Stardust حل شوند (پیش‌فرض true)؛ وقتی اتصال مستقیماً از طریق گیت‌وی است آن را false کنید |
| `MessageIdlePeriod` | بازه درخواست بیکار برای کارهای نوع پیام به ثانیه (پیش‌فرض 15)؛ اعلان پیام از کانال HTTP آن را فوراً بیدار می‌کند |
| پایگاه داده | اتصال‌های سمت Web/Server جدول‌ها را به‌طور خودکار از طریق مهندسی معکوس XCode می‌سازند |
| یکپارچگی با Stardust | قابلیت‌های اختیاری رجیستری، APM و مرکز پیکربندی برای سمت Web/Server |

</details>

<details>
<summary><b>سازوکارهای افزونه</b> (6)</summary>

| سازوکار | نحوه استفاده |
| --- | --- |
| گرداننده سفارشی | از `Handler` ارث‌بری کنید، `Execute(JobContext ctx)` را بازنویسی کنید و تعداد آیتم‌های پردازش‌شده موفق را برگردانید |
| ارائه‌دهنده منبع داده سفارشی | `IJobProvider` را پیاده‌سازی کنید (مثلاً Kafka / Redis Stream / REST) |
| زمان‌بندی پیام | `MessageHandler` بدنه پیام دلخواه را به وظایف تبدیل می‌کند |
| SQL / داده‌محور | `SqlMessage` + `DataHandler` داده را پیمایش و برش می‌دهند |
| اسکریپت‌های پویا | `CSharpHandler` آزمایش و خطای سریع را از طریق اسکریپت ممکن می‌کند (در محیط تولید مجوزها را محدود کنید) |
| بسته‌بندی افزونه‌ای | نام‌گذاری قوی و پشتیبانی چند TFM اجازه می‌دهد گرداننده‌ها در اسمبلی‌های جدا باشند و به‌صورت داغ متصل شوند |

</details>

<details>
<summary><b>کارایی و برنامه‌ریزی ظرفیت</b> (7)</summary>

| مورد | راهنما |
| --- | --- |
| حجم برش هر کار | تا ده‌ها میلیارد رکورد تاریخچه وظیفه، بسته به ظرفیت پایگاه داده |
| توان عبوری هر گره | به منطق کسب‌وکار گرداننده بستگی دارد؛ سربار زمان‌بندی چارچوب حداقلی است (کنترل زمان‌بندی در حافظه) |
| فشار GC | در داخل از مخزن‌های شیء و حافظه‌های نهان استفاده می‌شود و بهینه‌سازی‌های NewLife.Core به کار می‌آید |
| ریزدانگی برش | آن را متعادل نگه دارید؛ برش‌های بیش از حد ریز سربار فراداده زمان‌بندی را افزایش می‌دهند |
| فشار پایگاه داده | برای کاهش بار پایگاه داده از ورودی/خروجی دسته‌ای یا حافظه نهان استفاده کنید |
| پنجره‌های محاسباتی بزرگ | حالت Data با حلقه زیرپنجره را ترجیح دهید |
| مقیاس اثبات‌شده | ارسال انبوه پیامک صندوق، 6 میلیارد ردیف برش‌خورده از یک جدول، 12 میلیون سفارش اکسپرس در روز، ده‌ها میلیارد رکورد پاک‌سازی داده و زمان‌بندی سالانه در مقیاس تریلیون |

</details>

<details>
<summary><b>مفاهیم هسته</b> (5)</summary>

| مفهوم | معنا |
| --- | --- |
| Job | پیکربندی کار: زمان/گام/Cron/حالت/حد هم‌روندی و غیره |
| Task | کوچک‌ترین واحد اجرا پس از نمونه‌سازی کار، با یک نقطه زمانی یا بازه و بدنه پیام |
| Handler | حامل منطق کسب‌وکار که چرخه عمرش توسط Scheduler مدیریت می‌شود |
| JobContext | زمینه اجرای یک وظیفه، شامل Task، آمار و کمک‌تابع‌های لاگ |
| IJobProvider | ارائه‌دهنده منبع وظیفه (شبکه/محلی/سفارشی) |

</details>

<details>
<summary><b>مقایسه با سایر زمان‌بندها</b> (4)</summary>

| سامانه | تفاوت AntJob |
| --- | --- |
| Quartz.NET | کتابخانه صرفاً زمان‌بندی/Cron؛ AntJob برش داده/پیام، محاسبه دوباره و شاردینگ ساده خوشه را اضافه می‌کند |
| Hangfire | کارهای پس‌زمینه ماندگار؛ AntJob بر برش پیوسته زمان/داده تمرکز دارد نه صف وظیفه یک‌باره |
| XXL-JOB | زیست‌بوم Java؛ AntJob بومی .NET با چند حالت یکپارچه و اسکریپت‌نویسی پویاست |
| Airflow | ارکستراسیون DAG؛ AntJob سبک‌تر است و بر پردازش پنجره‌های پرتکرار تمرکز دارد و می‌تواند مکمل Airflow باشد |

</details>

<details>
<summary><b>پرسش‌های متداول</b> (5)</summary>

| پرسش | پاسخ |
| --- | --- |
| چرا کارها پس از ثبت به‌طور پیش‌فرض متوقف‌اند؟ | برای جلوگیری از شروع انبوه پیش از پیکربندی پارامترها؛ آن‌ها را به‌صورت دستی در کنسول وب فعال کنید |
| چگونه یک ماه داده را دوباره محاسبه کنم؟ | زمان شروع را در پنل کار تغییر دهید، بازه زمانی مشخص را بازنشانی کنید، یا وظایف را دسته‌جمعی انتخاب و بازنشانی کنید |
| آیا وظایف ناموفق وظایف بعدی را مسدود می‌کنند؟ | خیر؛ وظایف ناموفق با تأخیر دوباره تلاش می‌شوند و پنجره‌های دیگر همچنان زمان‌بندی می‌شوند |
| آیا می‌توانم فقط از HTTP/WebSocket استفاده کنم؟ | بله. `Server` را روی نشانی `http://` یا `https://` تنظیم کنید تا کلاینت به‌طور خودکار از HTTP REST + اعلان‌های WebSocket بدون AntServer جداگانه استفاده کند؛ نشانی‌های `tcp://` کانال سازگار با RPC را حفظ می‌کنند |
| چگونه ریسک اسکریپت را محدود کنم؟ | CSharpHandler بلااستفاده را غیرفعال کنید، یا آن را با پیکربندی کمترین امتیاز در فرایندی جدا ایزوله کنید |

</details>

<details>
<summary><b>پیشرفت ارتقا به v4</b> (5)</summary>

| مورد | وضعیت |
| --- | --- |
| دسترسی HTTP | انجام شد: AntWeb سرویس‌های زمان‌بندی را ارائه می‌دهد و AntServer لازم نیست؛ اعلان‌های پایین‌دستی WebSocket همراه کانال HTTP ارائه می‌شوند |
| زمان‌بندی بهبودیافته | انجام شد: عبارت‌های Cron پشتیبانی می‌شوند و به‌تدریج گام‌برداری ثابت Start+Step را جایگزین می‌کنند |
| وظایف پیش‌تولیدشده | برنامه‌ریزی‌شده: اجرا دقیقاً سر وقت (بهبود دقت، در دست ارزیابی) |
| تأخیر فعال وظیفه | انجام شد: درخواست تأخیر در حین اجرا بدون اینکه خطا شمرده شود |
| حالت‌های زمان‌بندی بیشتر | برنامه‌ریزی‌شده: AntAgent معمول با دربرداشتن زمان‌بندی SQL / زمان‌بندی C#، و پس از آن حالت‌های استخراج و پوش (push) |

</details>

<details>
<summary><b>نقشه راه پس از v4</b> (4)</summary>

| مورد | توضیح |
| --- | --- |
| API تأخیر فعال وظیفه | ارزیابی تأخیر در حین اجرا و اجرای بعدی بدون شمردن آن به‌عنوان خطا |
| کانال‌های هشدار قابل اتصال | ایمیل / Webhook / WeCom و کانال‌های دیگر |
| خروجی سنجه‌های پایش | خروجی چندبعدی برای Prometheus / OpenTelemetry |
| لایه DAG اختیاری | ارکستراسیون DAG / وابستگی پس از پایدارشدن هسته |

</details>

### نمودارهای معماری

توپولوژی مؤلفه‌ها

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

برنامه کار (IJob را پیاده‌سازی می‌کند)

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

معماری اصلی/پیرو مرکز زمان‌بندی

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

## مستندات

| سند | توضیح |
| --- | --- |
| [الزامات](Doc/需求文档.md) | چشم‌انداز، اهداف اصلی، الزامات کارکردی 7 ماژول اصلی و فهرست موارد به‌تعویق‌افتاده |
| [فهرست ویژگی‌ها](Doc/功能清单.md) | ردیابی سه‌بعدی وضعیت پیاده‌سازی/آزمون/توضیح برای 85 ویژگی (شامل بررسی اجباری تفکیک) |
| [معماری](Doc/架构设计.md) | معماری لایه‌ای، مسئولیت‌های مؤلفه‌های هسته، نمودارهای توالی فرایندهای کلیدی، تصمیم‌های طراحی |
| [استقرار HTTP و WebSocket](Doc/HTTP与WebSocket部署.md) | پیکربندی گیت‌وی، پخش همگانی Redis، گام‌های مهاجرت و چک‌لیست عیب‌یابی |
| [بنچمارک مؤلفه‌های هسته](Doc/Benchmark/核心组件性能测试.md) | داده‌های بنچمارک و توصیه‌های تنظیم برای عبارت‌های زمانی، جایگزینی قالب و تجزیه قطعه SQL |

- آموزش: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- نسخه نمایشی زنده: [http://ant.newlifex.com](http://ant.newlifex.com/)
- قواعد README چندزبانه: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## مشارکت

### ساخت و آزمون

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` مخزن را می‌سازد، آزمون‌ها را اجرا می‌کند و بومی‌سازی و کلید تغییر زبان README را بررسی می‌کند
- بررسی‌های README: `pwsh -File sync-readme-languages.ps1 -Check`، `pwsh -File sync-readme-package.ps1 -Check` و `pwsh -File check-readme-structure.ps1`
- بنچمارک‌ها: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### ساختار مخزن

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

### انتشار

یک برچسب با پیشوند `v` را به مخزن بفرستید (مثلاً `v5.0.2026.1024`) تا `.github/workflows/publish.yml` فعال شود. این گردش کار `AntJob`، `AntJob.Extensions` و `AntJob.Web` را بسته‌بندی می‌کند، آن‌ها را در NuGet.org و GitHub Packages منتشر می‌کند و یک GitHub Release می‌سازد که یادداشت‌هایش از بخش متناظر `ChangeLog.md` گرفته می‌شود (دارایی‌ها شامل nupkg و snupkg هستند). اجرای دستی فقط بسته‌ها را منتشر می‌کند و Release نمی‌سازد. کامیت‌هایی روی شاخه master که مسیرهای `AntJob/` یا `AntJob.Extensions/` را لمس می‌کنند نیز از طریق `publish-beta.yml` بسته‌های بتا تولید می‌کنند.

### بازخورد

- پیش از ارسال، مطمئن شوید `dotnet build` و آزمون‌های مرتبط موفق می‌شوند؛ سبک کد مخزن را رعایت کنید.
- خطاها و پیشنهادها را از طریق [Issue](https://github.com/NewLifeX/AntJob/issues) گزارش دهید؛ Star و PR پذیرفته می‌شوند.

## نقشه زیست‌بوم

زیست‌بوم NewLife بر پایه وابستگی‌ها لایه‌بندی شده است و هر پروژه نسخه و چرخه انتشار مستقل خود را دارد. نقشه زیر در همه مخزن‌های NewLife عیناً یکسان است؛ هر پروژه به مخزن کد و بسته NuGet متناظر خود پیوند دارد.

| پروژه | کارکرد | دانلودها |
| --- | --- | --- |
| **پایه** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | کتابخانه هسته پایه زیست‌بوم NewLife: ثبت لاگ، پیکربندی، حافظه نهان، شبکه، سریال‌سازی، زمان‌بندی و ردیابی APM را یکپارچه ارائه می‌دهد و کارایی بالا را با تخصیص حافظه کم همراه می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | میان‌افزار داده .NET با کارایی بالا: با حافظه نهان چندسطحی، شاردینگ و تفکیک خودکار جدول‌ها و پایگاه‌های داده و پرس‌وجوی نوع‌قوی، جدول‌های منفرد در مقیاس ده‌ها میلیارد ردیف را پشتیبانی می‌کند و با ده‌ها پایگاه داده سازگار است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | کتابخانه ارتباط شبکه .NET با کارایی بالا: از پروتکل‌های TCP/UDP و SRMP پشتیبانی می‌کند و در آزمون روی یک ماشین به 1.77 میلیون pps و 4 میلیون اتصال دیرپا رسیده است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | چارچوب یکپارچه ارتباط از راه دور .NET: فراخوانی RPC، ارسال جریانی، ارسال دستور به دستگاه‌ها و به‌روزرسانی خودکار را روی SRMP، HTTP و WebSocket ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | چارچوب سرویس چندپلتفرمی برای برنامه‌های دیرپای .NET: برنامه را به‌عنوان سرویس سیستم نصب می‌کند و راه‌اندازی، توقف، پایش، راه‌اندازی مجدد و خودترمیمی را یکپارچه فراهم می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | مجموعه قالب‌های dotnet new برای پروژه‌های NewLife: پنل مدیریت، WebApi، لایه داده، کارهای پس‌زمینه، سرویس نگهبان سیستم و سرویس‌های شبکه را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **داده و پیام‌رسانی** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | کلاینت Redis برای .NET با کارایی بالا: تأخیر در حد میکروثانیه، مخزن اتصال و صف پیام داخلی، سازگار با Redis در Alibaba Cloud، Tencent Cloud و Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | کلاینت کاملاً مدیریت‌شده RocketMQ برای .NET: اتصال با دو پروتکل Remoting و gRPC، بدون هیچ وابستگی شخص ثالث، سازگار با Apache RocketMQ و صف‌های پیام چند سرویس ابری. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | پیاده‌سازی پروتکل MQTT بدون هیچ وابستگی شخص ثالث: کلاینت و Broker هر دو در یک بسته، پوشش نسخه‌های 3.1 تا 5.0، همراه با خوشه‌بندی، پل و موتور قواعد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | پایگاه داده هیبریدی تماماً C#: در دو حالت نهفته و شبکه‌ای کار می‌کند و یک موتور، پایگاه داده رابطه‌ای، سری‌زمانی، صف پیام و ذخیره‌سازی کلید-مقدار را یکجا دارد؛ برای پشتیبان‌گیری و انتقال کافی است پوشه را کپی کنید. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | درایور ADO.NET برای MySQL، تماماً C# و بدون وابستگی شخص ثالث: با نوشتن دسته‌ای خط‌لوله‌ای و ناهمگامی در کل مسیر، توان عبوری را بالا می‌برد و از XCode و EF پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | درایور ADO.NET TDengine تماماً C#: بر اساس آدرس، خودکار میان REST، WebSocket یا RPC بومی انتخاب می‌کند؛ دو گزینه نخست به کتابخانه پویا روی ماشین نیاز ندارند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | درایور ADO.NET تماماً C# و بدون وابستگی شخص ثالث: یک بسته برای PrestoDB و Trino، با اولویت سازگاری با XCode و پشتیبانی فقط‌خواندنی از EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **وب و توزیع‌شده** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | زیرساخت توسعه سریع پنل مدیریت برای .NET: با تعریف هر موجودیت، پنل مدیریتی با مجوزهای کاربر و API استاندارد به‌دست می‌آید؛ SSO، سرور OAuth و چندمستأجری به‌صورت داخلی فراهم است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | پوسته فرانت‌اند Cube با Vue 3 + Element Plus: پس از تعریف کنترلر و فراداده فیلدها در بک‌اند، صفحه‌های CRUD آماده به‌دست می‌آید؛ امکان بازنویسی موضعی و سوار کردن روی ریزفرانت‌اند وجود دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | پوسته فرانت‌اند Cube با React 19 + Ant Design 6: بر پایه فراداده فیلدهای بک‌اند فهرست‌ها و فرم‌ها را تولید می‌کند؛ با NewLife.Cube و افزودن بسته‌ها، پنل مدیریت کامل فراهم می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | ثبت و کشف سرویس، پیکربندی، پایش، انتشار و دروازه برنامه‌های توزیع‌شده را در یک پلتفرم گرد می‌آورد؛ برای اتصال، برنامه دو خط کد اضافه می‌کند و هر گره یک عامل نصب می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | پلتفرم زمان‌بندی کارهای توزیع‌شده و محاسبه داده بلادرنگ تماماً .NET: کارهای بزرگ را به بخش‌های موازی تقسیم می‌کند و در صورت خطا خودکار تلاش مجدد می‌کند؛ کسب‌وکار فقط یک Handler می‌نویسد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **هوش مصنوعی، رابط کاربری و بینایی** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | کتابخانه پایه هوش مصنوعی متن‌باز برای .NET: با رابط یکپارچه IChatClient به 47 ارائه‌دهنده سرویس مدل وصل می‌شود و فراخوانی تابع، MCP، چندوجهی و چندعاملی را فراهم می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | سیستم گفتگوی وب استاندارد و دروازه هوش مصنوعی متن‌باز بر پایه NewLife.AI: گفتگو با چند مدل، مدیریت مهارت‌ها و مصرف را فراهم می‌کند و می‌توان آن را مستقل مستقر کرد یا در ASP.NET Core جاسازی کرد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | کتابخانه پایه تصویرپردازی .NET با کد کاملاً مدیریت‌شده: بدون نیاز به مؤلفه‌های گرافیکی سیستم، کدگذاری و رمزگشایی چندقالبی، پردازش پیکسل و رندر دوبعدی را انجام می‌دهد و از NativeAOT پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | چارچوب رابط کاربری چندپلتفرمی برای HMI صنعتی، پنل‌های پایش و محیط‌های اداری بومی‌سازی‌شده: درخت رابط کاربری، چیدمان، سبک و مسیریابی ورودی را کاملاً مدیریت‌شده فراهم می‌کند؛ پل بومی در اولویت است و رسم سفارشی نقش پشتیبان را دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | کتابخانه درک بینایی برای .NET: پیکسل‌ها را به نتایج متن، بارکد، شیء و چهره تبدیل می‌کند که قابل جستجو و تصمیم‌گیری هستند؛ موتور تشخیص قابل جایگزینی است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | کتابخانه یادگیری ماشین برای داده‌های جدولی و جریانی در .NET: با چهار گام دریافت داده، آموزش، ذخیره و پیش‌بینی، جدول‌های کسب‌وکار را به مدل‌های قابل استقرار تبدیل می‌کند و با ONNX از خروجی آموزش بیرونی بهره می‌گیرد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **صنعتی و IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | کتابخانه استاندارد اینترنت اشیا: رابط یکپارچه درایور، مدل شیء و قرارداد انتقال را تعریف می‌کند تا پلتفرم IoT از درایورهای سخت‌افزاری جدا شود؛ درایورهای عمومی پورت سریال، TCP و HTTP را نیز ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | کتابخانه پروتکل Modbus برای محیط صنعتی: هر دو سمت اصلی و پیرو را دارد، 19 کد عملکرد و انتقال‌های TCP/UDP/RTU/ASCII را پوشش می‌دهد و جمع‌آوری دسته‌ای با ادغام آدرس‌های پیوسته را پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | کتابخانه پروتکل S7 زیمنس: دسترسی کاملاً مدیریت‌شده به خانواده‌های S7-200 تا S7-1500، خواندن و نوشتن نواحی DB و ورودی/خروجی، شبیه‌ساز PLC داخلی و قابلیت استفاده به‌عنوان درایور استاندارد IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | کتابخانه پروتکل PLC Omron: با FINS/TCP، FINS/UDP و HostLink مدل‌های شبکه‌ای و سریالی را پوشش می‌دهد و بدون وابستگی شخص ثالث، خواندن و نوشتن نواحی حافظه و پایش دستگاه را ممکن می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | کتابخانه ارتباط PLC میتسوبیشی: با FxLinks سریالی و قاب‌های اترنت MC و SLMP خانواده‌های FX، Q و iQ-R را پوشش می‌دهد؛ کاملاً مدیریت‌شده است و به کتابخانه‌های دارای مجوز تجاری وابسته نیست. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | درایور ارتباط PLC اشنایدر: بر پایه Modbus TCP آدرس‌های بومی مانند %MW، %M، %I و %QW را تجزیه می‌کند و با خواندن و نوشتن برچسبی و تبدیل نوع خودکار، جزئیات پروتکل را پنهان می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | درایور پروتکل OPC UA و OPC DA: دو نوع سرور OPC را زیر یک رابط خواندن و نوشتن نقاط IoT یکپارچه می‌کند و نتیجه را با کد کیفیت و برچسب زمانی برمی‌گرداند؛ برای کنترل فرایند و جمع‌آوری داده تولیدی. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | پشته پروتکل اتوماسیون ساختمان BACnet/IP: کشف دستگاه، خواندن و نوشتن ویژگی‌ها، اشتراک تغییر COV و مدیریت هشدار را کاملاً مدیریت‌شده پیاده‌سازی می‌کند؛ هم کلاینت و هم سرور دارد و می‌تواند درایور پلتفرم IoT باشد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | پشته کامل سرور شبکه و برنامه LoRaWAN: پیاده‌سازی تماماً C#، اتصال به گیت‌وی‌های Semtech، ثبت شبکه OTAA/ABP، زمان‌بندی ارسال پایین‌رو Class A/C و ذخیره‌سازی داده‌ها. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | پلتفرم سبک اینترنت اشیا و دروازه لبه: در سمت جنوبی با درایورهای NewLife.IoT داده دستگاه‌ها را جمع می‌کند و در سمت شمالی با HTTP/MQTT گزارش می‌دهد و فرمان می‌فرستد؛ می‌تواند اسکلت پلتفرم سفارشی باشد. | — |
| **تله‌ماتیک خودرو** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | زنجیره کامل موقعیت‌یابی و پایش خودرو JT/T 808: پوشش سه نسخه 2011/2013/2019 و بیش از 70 بدنه پیام، همراه با دروازه TCP، مدیریت وب و سرویس مصرف. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | پروتکل اتصال پلتفرم‌های نظارتی JT/T 809: کلاینت و سرور پلتفرم‌های حمل‌ونقل سطح بالا و پایین را فراهم می‌کند، رمزگذاری پیوند را پشتیبانی می‌کند و پیام‌های سه نسخه 2011/2013/2019 را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | پروتکل ویدیوی درون‌خودرو JT/T 1078: RTP را تجزیه و به FLV/fMP4 بازبسته‌بندی می‌کند؛ اتصال TCP/UDP، پخش زنده HTTP/WebSocket و پخش دوباره ضبط‌ها را ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مؤلفه‌های دامنه** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | کتابخانه متن‌باز اسناد اداری برای .NET: خواندن و نوشتن یکپارچه قالب‌های Excel، Word، PPT و PDF بدون هیچ وابستگی بیرونی، همراه با عکس فوری ساختاری و وصله‌های لنگر برای ویرایش با هوش مصنوعی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | کتابخانه پردازش صدا چندپلتفرمی برای .NET: کدگذاری و رمزگشایی، DSP، پیش‌پردازش گفتار و خواندن و نوشتن ظرف‌ها را با اولویت کد مدیریت‌شده پیاده می‌کند؛ زنجیره سیگنال آزادانه ترکیب می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | کتابخانه ویدیویی .NET برای پایش اینترنت اشیا و پخش جریانی بلادرنگ: با API در سطح فریم، کدگذاری و رمزگشایی، ظرف‌ها و پخش جریانی را سازمان می‌دهد و سناریوهای ONVIF و GB/T 28181 را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | با یک رابط IMap سرویس‌های جغرافیایی Baidu، AMap، Tencent و Tianditu را یکپارچه می‌کند؛ تبدیل مختصات و قطع‌کن مدار برای چند کلید داخلی است و تغییر ارائه‌دهنده در کسب‌وکار نیازی به تغییر کد ندارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | کتابخانه مکان‌یابی IPv4 برای سمت سرور: در حالت آفلاین با جستجوی دودویی روی نگاشت حافظه از بارگذاری کل جدول پرهیز می‌کند، در حالت آنلاین اختیاری است و حافظه نهان دارد و فایل داده خودکار به‌روزرسانی می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | کتابخانه آفلاین تعطیلات چین برای حضور و غیاب، برنامه‌ریزی شیفت و محاسبه هزینه: تعطیلات و جابه‌جایی روزهای کاری سال‌های گذشته را در خود دارد، سال‌های آینده را محاسبه می‌کند و تقویم قمری و 24 دوره خورشیدی را همراه دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ابزارها و محصولات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | جعبه‌ابزار آفلاین چندپلتفرمی برای توسعه‌دهندگان و مدیران سیستم: تولید کد، اشکال‌زدایی شبکه و دستگاه‌های صنعتی، رمزگذاری و رمزگشایی، عبارت باقاعده و پردازش متن را یکجا دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | کتابخانه کنترل ترتیب اجرای آزمون xUnit: اجرا به ترتیب کد منبع را پشتیبانی می‌کند و با ویژگی TestOrder می‌توان اولویت تعیین کرد تا آزمون‌های وابسته به ترتیب همان‌گونه که انتظار می‌رود اجرا شوند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | میزبان سرور پروکسی: در یک فرایند هم‌زمان NAT پرت‌فورواردینگ و پروکسی HTTP مستقیم و معکوس را میزبانی می‌کند، می‌تواند سرویس سیستم شود و به‌روزرسانی گرم پیکربندی و NativeAOT را پشتیبانی می‌کند. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | پلتفرم Git خودمیزبان آماده به کار: مخزن‌های عمومی و خصوصی و مجوزهای دو سطحی تیم و فرد را پشتیبانی می‌کند و مرور کد، بازبینی Blame و ممیزی عملیات را در خود دارد. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | نصب‌کننده زمان اجرای .NET که می‌تواند از میزبان‌های نسخه قدیمی آغاز شود: بر اساس سیستم نسخه LTS/STS را خودکار انتخاب و بی‌صدا نصب می‌کند و Windows و Linux قدیمی را پوشش می‌دهد. | — |

> نشان‌ها بسته اصلی NuGet هر پروژه را نشان می‌دهند؛ برای OPC هر دو بسته UA و DA در کنار هم آمده است. سایر بسته‌های موضوعی، بسته‌های افزونه و ماهواره‌ای در صفحه NuGet مربوط به هر پروژه فهرست شده‌اند. دیگر مؤلفه‌هایی که در جدول نیامده‌اند (افزونه‌های Office، درایورهای پروتکل، پوسته‌ها و غیره) در [سازمان NewLifeX](https://github.com/NewLifeX) و [newlifex.com](https://newlifex.com) در دسترس هستند.

## تیم

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تیم NewLife در سال 2002 بنیان‌گذاری شد و بیش از دو دهه را در زیست‌بوم فناوری .NET، اینترنت اشیا و هوش مصنوعی گذرانده است؛ نزدیک به 100 پروژه متن‌باز را رهبری می‌کند (نقشه زیست‌بوم 48 پروژه اصلی را در بر دارد) و شعار آن این است: «دانش ارشدیت نمی‌شناسد — تسلط، احترام می‌آورد».

پروژه‌های متن‌باز این تیم صنایع برق، لجستیک و پست، بهداشت و درمان، الکترونیک خودرو، کنترل صنعتی، آموزش، تجارت الکترونیک فرامرزی، مدیریت سازمانی، اینترنت، داده‌های کلان و فناوری اطلاعات بومی چین را پوشش می‌دهند و برای این صنایع راه‌حل‌های یکپارچه نرم‌افزاری و سخت‌افزاری ارائه می‌دهند.

مؤلفه‌های متن‌باز تا 2026-12 در مجموع <!--nuget-total:start-->6.97M<!--nuget-total:end--> بار از NuGet دانلود شده‌اند (به‌حساب کل زیست‌بوم).

وب‌سایت: https://newlifex.com · سازمان متن‌باز: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>حساب رسمی WeChat: 智能大石头 (برای دنبال‌کردن اسکن کنید)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## مجوز

این پروژه تحت مجوز [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) منتشر شده است © 2002-2026 NewLife Team. می‌توانید آزادانه از آن استفاده کنید، آن را تغییر دهید و بازتوزیع کنید.

> اگر این پروژه برای شما مفید است، خوشحال می‌شویم آن را Star کنید، با تیمتان به اشتراک بگذارید یا پیشنهادهای بهبود را از طریق Issue/PR ارسال کنید.
