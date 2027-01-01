# NewLife.AntJob - جدولة Ant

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->


**AntJob** منصة موزّعة لجدولة المهام والبيانات في الزمن الحقيقي، مبنية بـ .NET خالصًا: تُقسَّم أي مهمة كبيرة إلى شرائح زمنية/بيانات متوازية، وتُوزَّع على عُقد تنفيذ مرنة، وتُعاد المحاولة عند الفشل وتُعاد المعالجة للتعبئة، مع وحدة تحكم ويب للمراقبة الحيّة.

المصدر المفتوح: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
البرنامج التعليمي: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
عرض حيّ (بيئة استضافة): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**المحتويات**: [البدء السريع](#البدء-السريع) · [الميزات الرئيسية](#الميزات-الرئيسية) · [خريطة المنظومة](#خريطة-المنظومة) · [التوثيق](#التوثيق) · [المساهمة](#المساهمة) · [الفريق](#الفريق) · [الترخيص](#الترخيص)

## البدء السريع

### التثبيت

```bash
dotnet add package NewLife.AntJob
```

### القالب (موصى به)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### مثال بسيط

توجد الشيفرة التالية في [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). أنشئ مشروع .NET Core 3.1+ وأضف مرجعًا إلى AntJob من NuGet، ثم أنشئ كائن Scheduler وهيئ مزوّد شبكة.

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

أضف أول معالج مهمة مجدولة:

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

يجب أن ترث معالجات المهام من `Handler` وتعيد تعريف `Execute` لتنفيذ منطق العمل. أما Time وStep المضبوطان في المُنشئ فيُستخدمان فقط عند التسجيل الأول، وتُجرى التعديلات اللاحقة من وحدة التحكم.

أو استخدم معالج مهمة مجدولة غير متزامن:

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

### التشغيل

عند التشغيل الأول يحاول الاتصال تلقائيًا بـ `tcp://127.0.0.1:9999` و`tcp://ant.newlifex.com:9999` (رئيسي/احتياطي)، وفق تهيئة `AntSetting`. وإذا كان `Server` مضبوطًا على عنوان `http(s)://` فسيتحوّل تلقائيًا إلى قناة HTTP ويتلقى إشعارات الخادم عبر WebSocket.

مثال على السجل:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### وحدة تحكم الويب وإعادة الضبط

انشر AntJob.Web (IIS / Kestrel / Docker) ثم غيّر إعداد Server لدى العميل ليشير إلى عنوان خدمته. لا حاجة إلى خادم AntServer منفصل:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

بعد تسجيل دخول العميل، ينشئ اتصال WebSocket طويل الأمد عبر المسار `/AntJob/Notify` من خلال نبضات HTTP لتلقّي إشعارات تغيّر المهام ووصول الرسائل؛ وعند تعذّر WebSocket يظل يعمل وفق فترة الاستطلاع. وبمجرد تفعيل مهمة في وحدة التحكم، يقطّع مركز الجدولة المهام حسب النقطة الزمنية ويوزّعها: يمكنك عرض تفاصيل المهام وإعادة محاولة الأخطاء وإعادة ضبط المهام دفعةً لإعادة حساب التاريخ. شغّل عدة عُقد Agent للتوسّع — فكل مهمة معيّنة تُنفَّذ على عقدة واحدة فقط، وتُعاد المحاولات وفق السياسة.

### الجدولة من الملفات المحلية فقط

عند عدم تهيئة `NetworkJobProvider` يُستخدم المزوّد المحلي الافتراضي، وهو مناسب للتصحيح دون اتصال على جهاز واحد.

### Docker (توضيحي)

> لم تُوفَّر صورة رسمية بعد؛ يمكنك تجهيز صورة داخل مؤسستك:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### طوبولوجيات النشر

| الطوبولوجيا | الوصف |
| --- | --- |
| مثيل واحد | Web + Server + تطبيق المهام على الجهاز نفسه للتطوير والاختبار |
| مركزان بتوافر عالٍ | عنوانا مركز جدولة مفصولان بفاصلة (رئيسي/احتياطي)، مع تحويل تلقائي من جانب العميل |
| مجموعة تنفيذ متعددة العُقد | عدة عُقد تنفيذ، مجمّعة حسب العمل أو الحمل، تتصل بمركز جدولة موحّد |
| هجين | مركزان + عدة عُقد تنفيذ في الإنتاج؛ ومجموعات منفصلة للاختبار والتهيئة |

## الميزات الرئيسية

يعتمد AntJob فكرة "النمل ينقل بيته" لتقسيم أي مهمة كبيرة إلى أجزاء صغيرة قابلة للتنفيذ على التوازي. وُلدت الفكرة في لوجيازوي بشنغهاي إبان الأزمة المالية عام 2008، استجابةً لحاجة المؤسسات المالية الملحّة إلى تحليل بيانات منخفض التكلفة وعالي الكفاءة. ومن الأنظمة المقاربة XxlJob وQuartz وHangfire وAirflow (في بعض السيناريوهات) وعناقيد السكربتات المجدولة المبنية ذاتيًا؛ ويشدّد AntJob على "تقطيع البيانات/الزمن + إعادة المحاولة + تعدّد الأنماط الموحّد" والتكامل غير التدخّلي مع منظومة .NET القائمة في المؤسسة، وقد تأكّد ذلك عبر جدولة بمقياس التريليونات وسجلات تنظيف بيانات بمقياس عشرات المليارات.

<details>
<summary><b>حالات الاستخدام النموذجية</b> (4)</summary>

| السيناريو | لماذا يناسب AntJob |
| --- | --- |
| سجلات / أوامر / معاملات / بيانات أجهزة ضخمة | استخراج مستمر وحوسبة فورية على مجموعات بيانات متنامية باستمرار |
| تجميع متدرّج حسب نافذة زمنية | تُحسب نوافذ الثانية / الدقيقة / الساعة / اليوم / Cron المخصّصة شريحةً بشريحة |
| تعبئة البيانات وإعادة الحساب | يمكن إعادة ضبط النطاقات التاريخية وإعادة تنفيذها دون التأثير على النوافذ الحيّة |
| معالجة دفعية عالية التزامن | موزّعة عبر مراكز البيانات بعدد مرن من العُقد |

</details>

<details>
<summary><b>القدرات الأساسية</b> (11)</summary>

| القدرة | ما تقدّمه لك |
| --- | --- |
| أنماط جدولة متعدّدة | الزمن، ونافذة البيانات، والرسائل، وCron، وعبارات SQL، وسكربتات C# الديناميكية |
| تقطيع زمن/بيانات المهمة | بدقّة تصل إلى الثانية، مع اللحاق والتعبئة وإعادة الضبط الدفعي |
| تسليم موثوق للمهام | إعادة محاولة تلقائية مؤجّلة عند الفشل، مع تحمّل الأعطال العابرة في التبعيات |
| مجموعة مرنة | عُقد تنفيذ بلا حالة بطبيعتها، تتوسّع أو تتقلّص في أي وقت |
| بروتوكولات الاتصال | HTTP REST + إشعارات WebSocket من الخادم (الافتراضي الموصى به)، ومتوافق مع NewLife.Remoting TCP RPC |
| مراقبة مرئية | وحدة تحكم ويب لمنحنيات المهام الفورية وحالة المهام والعُقد المتصلة |
| لوحة المهمة | تعديل المعاملات ديناميكيًا مع إحصاءات التشغيل من وحدة التحكم |
| مزوّدات قابلة للتوصيل | تنفيذات `IJobProvider` للمصادر الشبكية والملفات والمصادر المحلية المخصّصة |
| تبعيات خفيفة | تعتمد النواة على منظومة NewLife الخاصة (التسجيل والتهيئة والتتبّع)، ما يقلّل التعقيد الخارجي |
| عبر المنصات ومتعدّدة أطر العمل | من .NET Framework 4.5 حتى .NET 8/9 |
| تسمية قوية وتوافق طويل الأمد | مناسب للنشر الخاص في المؤسسات وإعادة التغليف |

</details>

<details>
<summary><b>أنماط الجدولة</b> (5)</summary>

| النمط | حالة الاستخدام والدقة والحقول الرئيسية |
| --- | --- |
| الزمن / Cron | المهام الدورية العامة بدقّة من الثانية حتى Cron، مدفوعة بـ `Job.Time` / `Cron`؛ وتستبدل تعبيرات Cron فواصل Start+Step الثابتة |
| البيانات (نافذة زمنية) | يعالج البيانات المضافة حديثًا حسب شريحة زمنية (من الثانية إلى أي نافذة)، مدفوعًا بـ Start / End؛ وتُملأ النوافذ الناقصة تلقائيًا، وهو مثالي للحوسبة المتدرّجة على جداول اليوميات والسجلات |
| الرسائل | نمط سلبي مدفوع بالرسائل في الزمن الحقيقي: يصبح `Body` للرسالة الواردة من دفع/طابور خارجي مهمةً |
| SQL / مدفوع بالبيانات | يمسح جدول بيانات ويقطعه حسب المفتاح الأساسي/الزمن (دفعات)؛ مكوّن إضافي يُستخدم كثيرًا للتعبئة التاريخية أو الترحيل الكبير |
| سكربت C# الديناميكي | تجارب سريعة وتحديثات فورية للمنطق الصغير؛ يُترجم السكربت ويُنفَّذ في وقت التشغيل، مع مراعاة حدود الصلاحيات/العزل |

</details>

<details>
<summary><b>البنية والوحدات الأساسية</b> (9)</summary>

| المكوّن | المسؤولية |
| --- | --- |
| AntJob.Server | منطق خادم مركز الجدولة: بيانات Job وTask الوصفية، والتقطيع، والإسناد، وسياسة إعادة المحاولة |
| AntJob.Web | منصة إدارة مرئية مبنية على NewLife.Cube: عزل التطبيقات متعددة المستأجرين، والصلاحيات، والمراقبة |
| AntJob (المكتبة) | SDK العميل: تجريدات Scheduler وHandler، والاتصال الشبكي، وأغلفة السياق |
| AntJob.Extensions | أنماط جدولة موسّعة: SqlMessage وDataHandler وMessageHandler وCSharpHandler وغيرها |
| Samples | مشاريع أمثلة (HisAgent وHisData وHisWeb وHelloWork) |
| Scheduler | محرّك الجدولة الأساسي الذي يدير دورات حياة المعالجات وإرسال المهام |
| Handler | الفئة الأساسية لوحدات العمل؛ وكل وحدة تنفّذ `Execute` / `ExecuteAsync` |
| IJobProvider | مزوّد مصدر المهام الذي يدعم المصادر الشبكية والمحلية والمخصّصة |
| JobContext | بيئة تنفيذ مهمة واحدة وحالتها، بما في ذلك الإحصاءات ومساعدات التسجيل |

</details>

<details>
<summary><b>الموثوقية والاتساق</b> (6)</summary>

| الضمان | كيف يعمل |
| --- | --- |
| إسناد ذرّي للمهمة | لا تُلتقط مهمة بمعرّف معيّن إلا من عقدة واحدة |
| آلة الحالة | جاهز -> قيد المعالجة -> مكتمل / خطأ / ملغى |
| إعادة محاولة تلقائية | تُعاد المهام الفاشلة بعد تأخير (دقيقة واحدة افتراضيًا)، حتى N محاولات (قابلة للتهيئة) |
| آلية إعادة الضبط | إعادة ضبط نطاق تاريخي دفعةً واحدة لإعادة الحساب (تعبئة / تصحيح) |
| اللاتكرارية | ينبغي أن ينفّذ منطق العمل كتابات غير متكرّرة بناءً على المفاتيح الأساسية/النوافذ الزمنية |
| نبضات القلب وجدول المتصلين | كشف فوري لاتصال العُقد وانقطاعها، بما يدعم التوسّع المرن |

</details>

<details>
<summary><b>التهيئة</b> (7)</summary>

| الإعداد | المعنى |
| --- | --- |
| `Server` | عنوان (عناوين) مركز الجدولة. يستخدم `http(s)://` قناة HTTP + WebSocket، ويستخدم `tcp://` القناة المتوافقة مع RPC، مثل `https://a.example.com,https://b.example.com` أو `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | بيانات اعتماد عزل التطبيق، تُسجَّل تلقائيًا أو تُوزَّع يدويًا |
| `Debug` | مفتاح تصحيح يُخرج سجلات أكثر تفصيلًا |
| `UseRegistry` | هل تُحلّ عناوين الخدمة عبر مركز تسجيل Stardust (الافتراضي true)؛ اضبطه على false عند الاتصال المباشر عبر بوابة |
| `MessageIdlePeriod` | دورة الطلب الخامل لمهام نوع الرسائل بالثواني (الافتراضي 15)؛ ويوقظه إشعار رسالة عبر قناة HTTP فورًا |
| قاعدة البيانات | تُنشئ اتصالات جانب Web/Server الجداول تلقائيًا عبر الهندسة العكسية في XCode |
| تكامل Stardust | قدرات اختيارية لمركز التسجيل وAPM ومركز الإعدادات لجانب Web/Server |

</details>

<details>
<summary><b>آليات التوسعة</b> (6)</summary>

| الآلية | كيفية الاستخدام |
| --- | --- |
| معالج مخصّص | ارث من `Handler` وأعد تعريف `Execute(JobContext ctx)` وأعِد عدد العناصر التي نجحت معالجتها |
| مزوّد مصدر بيانات مخصّص | نفّذ `IJobProvider` (مثل Kafka / Redis Stream / REST) |
| جدولة الرسائل | يحوّل `MessageHandler` أي جسم رسالة إلى مهام |
| SQL / مدفوع بالبيانات | يمسح `SqlMessage` + `DataHandler` البيانات ويقطّعانها |
| السكربتات الديناميكية | يتيح `CSharpHandler` تجربة سريعة عبر السكربتات (قيّد الصلاحيات في الإنتاج) |
| التغليف القائم على الإضافات | التسمية القوية ودعم أطر TFM المتعددة يتيحان وضع المعالجات في تجميعات منفصلة وتوصيلها الساخن |

</details>

<details>
<summary><b>الأداء وتخطيط السعة</b> (7)</summary>

| البند | الإرشاد |
| --- | --- |
| حجم الشرائح لكل مهمة | حتى عشرات المليارات من سجلات المهام التاريخية، حسب سعة قاعدة البيانات |
| إنتاجية العقدة | تعتمد على منطق عمل المعالج؛ وحمل الجدولة في الإطار ضئيل (تحكّم جدولة في الذاكرة) |
| ضغط جامع القمامة | تُستخدم تجمّعات الكائنات والذاكرة المؤقتة داخليًا، بالاعتماد على تحسينات NewLife.Core |
| دقة التقطيع | أبقِها معتدلة؛ فالشرائح الدقيقة جدًا تزيد الحمل الوصفي للجدولة |
| ضغط قاعدة البيانات | استخدم الإدخال/الإخراج الدفعي أو التخزين المؤقت لتقليل الحمل على قاعدة البيانات |
| نوافذ حساب كبيرة | فضّل نمط البيانات مع حلقة نوافذ فرعية |
| مقياس مُثبت | إرسال رسائل SMS جماعي في صناديق الاستثمار، و6 مليارات صف مقطّعة من جدول واحد، و12 مليون طلب شحن يوميًا، وسجلات تنظيف بيانات بمقياس عشرات المليارات، وجدولة سنوية بمقياس التريليونات |

</details>

<details>
<summary><b>المفاهيم الأساسية</b> (5)</summary>

| المفهوم | المعنى |
| --- | --- |
| Job | تهيئة المهمة: الزمن/الخطوة/Cron/النمط/حد التزامن، إلخ. |
| Task | أصغر وحدة تنفيذ بعد تجسيد المهمة، بنقطة زمنية أو فاصل زمني وجسم رسالة |
| Handler | حامل منطق العمل، وتُدار دورة حياته بواسطة Scheduler |
| JobContext | سياق تنفيذ مهمة واحدة، بما في ذلك Task والإحصاءات ومساعدات التسجيل |
| IJobProvider | مزوّد مصدر المهام (شبكة/محلي/مخصّص) |

</details>

<details>
<summary><b>المقارنة مع مجدولات أخرى</b> (4)</summary>

| النظام | ما يميّز AntJob عنه |
| --- | --- |
| Quartz.NET | مكتبة جدولة/Cron خالصة؛ ويضيف AntJob تقطيع البيانات/الرسائل وإعادة الحساب وتجزئة المجموعة البسيطة |
| Hangfire | مهام خلفية دائمة؛ ويركّز AntJob على التقطيع المستمر للزمن/البيانات بدلًا من طابور مهام لمرة واحدة |
| XXL-JOB | منظومة Java؛ وAntJob أصلي في .NET بأنماط متعددة موحّدة وسكربتات ديناميكية |
| Airflow | تنسيق DAG؛ وAntJob أخف ويتركّز على معالجة النوافذ عالية التكرار، ويمكن أن يكمّل Airflow |

</details>

<details>
<summary><b>الأسئلة الشائعة</b> (5)</summary>

| السؤال | الجواب |
| --- | --- |
| لماذا تُوقَف المهام افتراضيًا بعد التسجيل؟ | لمنع بدء عدد كبير منها قبل ضبط المعاملات؛ فعّلها يدويًا من وحدة تحكم الويب |
| كيف أعيد حساب بيانات شهر كامل؟ | غيّر وقت البداية في لوحة المهمة، أو أعد ضبط النطاق الزمني المحدّد، أو حدّد مهامًا دفعةً وأعد ضبطها |
| هل تعيق المهام الفاشلة المهام اللاحقة؟ | لا؛ تُعاد المهام الفاشلة بعد تأخير بينما تستمر جدولة النوافذ الأخرى |
| هل يمكنني استخدام HTTP/WebSocket فقط؟ | نعم. اضبط `Server` على عنوان `http://` أو `https://` ليستخدم العميل تلقائيًا HTTP REST + إشعارات WebSocket دون خادم AntServer منفصل؛ وعناوين `tcp://` تُبقي القناة المتوافقة مع RPC |
| كيف أحدّ من مخاطر السكربتات؟ | عطّل CSharpHandler غير المستخدم، أو اعزله في عملية منفصلة بتهيئة أقل صلاحية |

</details>

<details>
<summary><b>تقدّم الترقية إلى v4</b> (5)</summary>

| البند | الحالة |
| --- | --- |
| الوصول عبر HTTP | منجز: يوفّر AntWeb خدمات الجدولة دون حاجة إلى AntServer؛ وإشعارات WebSocket من الخادم تأتي مع قناة HTTP |
| الجدولة الزمنية المعزّزة | منجز: تُدعم تعبيرات Cron، لتحل تدريجيًا محل التدرّج الثابت Start+Step |
| مهام مُولَّدة مسبقًا | مخطّط: تنفيذ في الموعد بالضبط (تحسين الدقة، قيد التقييم) |
| تأخير المهمة النشطة | منجز: طلب تأخير أثناء التنفيذ دون احتسابه فشلًا |
| مزيد من أنماط الجدولة | مخطّط: AntAgent منتظم يدمج جدولة SQL / جدولة C#، مع نمطي الاستخراج والدفع لاحقًا |

</details>

<details>
<summary><b>خارطة الطريق بعد v4</b> (4)</summary>

| البند | الوصف |
| --- | --- |
| واجهة تأخير المهمة النشطة | تقييم تأخير أثناء التنفيذ والتنفيذ لاحقًا دون احتسابه خطأ |
| قنوات تنبيه قابلة للتوصيل | البريد الإلكتروني / Webhook / WeCom وغيرها من القنوات |
| تصدير مقاييس المراقبة | تصدير متعدد الأبعاد لـ Prometheus / OpenTelemetry |
| طبقة DAG اختيارية | تنسيق DAG / التبعيات بعد استقرار النواة |

</details>

### مخططات البنية

طوبولوجيا المكوّنات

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

تطبيق المهمة (ينفّذ IJob)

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

بنية مركز الجدولة (رئيسي/تابع)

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

## التوثيق

| المستند | الوصف |
| --- | --- |
| [متطلبات المشروع](Doc/需求文档.md) | الرؤية والأهداف الأساسية والمتطلبات الوظيفية للوحدات السبع الرئيسية وقائمة المؤجَّل |
| [قائمة الميزات](Doc/功能清单.md) | تتبّع ثلاثي الأبعاد (التنفيذ/الاختبار/التعليقات) لـ 85 ميزة (بما في ذلك فحص التقسيم الإلزامي) |
| [تصميم البنية](Doc/架构设计.md) | البنية الطبقية ومسؤوليات المكوّنات الأساسية ومخططات تتابع العمليات الرئيسية وقرارات التصميم |
| [نشر HTTP وWebSocket](Doc/HTTP与WebSocket部署.md) | تهيئة البوابة وبث Redis وخطوات الترحيل وقائمة فحص استكشاف الأخطاء |
| [قياس أداء المكوّنات الأساسية](Doc/Benchmark/核心组件性能测试.md) | بيانات القياس ونصائح الضبط لتعبيرات الزمن واستبدال القوالب وتحليل شظايا SQL |

- البرنامج التعليمي: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- العرض الحيّ: [http://ant.newlifex.com](http://ant.newlifex.com/)
- قواعد تعدد اللغات في README: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## المساهمة

### البناء والاختبار

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- التكامل المستمر: يبني `.github/workflows/test.yml` ويشغّل الاختبارات ويتحقق من الترجمة ومبدّل اللغة في README
- فحوص README: `pwsh -File sync-readme-languages.ps1 -Check`، `pwsh -File sync-readme-package.ps1 -Check` و`pwsh -File check-readme-structure.ps1`
- قياس الأداء: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### هيكل المستودع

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

### الإصدار

ادفع وسمًا يبدأ بـ `v` (مثل `v5.0.2026.1024`) لتشغيل `.github/workflows/publish.yml`. تُحزّم سير العمل `AntJob` و`AntJob.Extensions` و`AntJob.Web`، وتنشرها إلى NuGet.org وGitHub Packages، وتنشئ GitHub Release تُؤخذ ملاحظاته من قسم `ChangeLog.md` المطابق (وتشمل الأصول nupkg وsnupkg). أما التشغيل اليدوي فيكتفي بنشر الحزم ولا ينشئ Release. كما تنتج الالتزامات التي تمسّ `AntJob/` أو `AntJob.Extensions/` على master حزمًا تجريبية عبر `publish-beta.yml`.

### الملاحظات

- قبل الإرسال، تأكّد من نجاح `dotnet build` والاختبارات ذات الصلة؛ والتزم بأسلوب شيفرة المستودع.
- أبلغ عن الأخطاء والاقتراحات عبر [Issue](https://github.com/NewLifeX/AntJob/issues)؛ والنجوم وطلبات السحب موضع ترحيب.

## خريطة المنظومة

تُنظَّم منظومة NewLife في طبقات حسب التبعيات، ولكل مشروع إصداره المستقل ونشره المستقل. الخريطة أدناه متطابقة حرفيًا في جميع مستودعات NewLife؛ ويرتبط كل مشروع بمستودع الشيفرة وبحزمة NuGet المقابلة له.

| المشروع | الوظيفة | التنزيلات |
| --- | --- | --- |
| **الأساس** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | المكتبة الأساسية الجوهرية لمنظومة NewLife: توفّر بشكل موحّد التسجيل والتهيئة والتخزين المؤقت والشبكات والتسلسل والجدولة الزمنية وتتبّع APM، مع الجمع بين الأداء العالي وانخفاض تخصيص الذاكرة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | وسيط بيانات .NET عالي الأداء: يوفّر التخزين المؤقت متعدد المستويات والتقسيم التلقائي للجداول وقواعد البيانات والاستعلامات قوية الأنواع، فيدعم جداول مفردة بمستوى عشرات المليارات من الصفوف ويتوافق مع عشرات قواعد البيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | مكتبة اتصالات شبكية .NET عالية الأداء: تدعم TCP/UDP وبروتوكول SRMP، وسجّلت على جهاز واحد 1.77 مليون pps و4 ملايين اتصال طويل الأمد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | إطار اتصال عن بُعد موحّد لـ .NET: يحمل RPC والدفع المتدفّق وإرسال أوامر الأجهزة والتحديث التلقائي عبر SRMP وHTTP وWebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | إطار خدمات متعدّد المنصات لتطبيقات .NET طويلة التشغيل: يثبّت البرنامج خدمة نظام، ويوفّر بشكل موحّد التشغيل والإيقاف والمراقبة وإعادة التشغيل والتعافي الذاتي. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | مجموعة قوالب dotnet new لمشاريع NewLife: تغطي لوحة الإدارة وWebApi وطبقة البيانات والمهام الخلفية وحراسة النظام وخدمات الشبكة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **تخزين البيانات والرسائل** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | عميل Redis عالي الأداء لـ .NET: زمن استجابة بمستوى الميكروثانية، مع تجمّع اتصالات وقوائم رسائل مدمجين، ومتوافق مع Redis في Alibaba Cloud وTencent Cloud وHuawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | عميل RocketMQ مُدار بالكامل لـ .NET: يدعم الاتصال عبر Remoting وgRPC معًا، بلا اعتماديات خارجية، ومتوافق مع Apache RocketMQ وخدمات رسائل سحابية من مزوّدين متعددين. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | تنفيذ بروتوكول MQTT بلا اعتماديات خارجية: توفّر الحزمة نفسها العميل والوسيط Broker، وتغطي الإصدارات من 3.1 إلى 5.0، مع دعم العناقيد والتجسير ومحرّك قواعد مدمج. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | قاعدة بيانات هجينة بلغة C# خالصة: تعمل بوضعين مدمج وشبكي، ويدمج محرّك واحد العلائقية والسلاسل الزمنية وقوائم الرسائل ومخازن المفتاح-القيمة، ويكفي نسخ المجلد للنسخ الاحتياطي والترحيل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | برنامج تشغيل MySQL ADO.NET بلغة C# خالصة وبلا اعتماديات خارجية: يرفع الإنتاجية عبر الكتابة الدفعية بأسلوب خط الأنابيب والتنفيذ غير المتزامن الشامل، ويدعم XCode وEF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | برنامج تشغيل TDengine ADO.NET بلغة C# خالصة: يختار تلقائيًا وفق العنوان بين REST وWebSocket وRPC الأصلي، ولا يحتاج الأولان إلى مكتبات ديناميكية محلية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | برنامج تشغيل ADO.NET بلغة C# خالصة وبلا اعتماديات خارجية: حزمة واحدة تتوافق مع PrestoDB وTrino، مع أولوية لدعم XCode ودعم EF Core/EF6 للقراءة فقط. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web والأنظمة الموزّعة** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | بنية تحتية سريعة لتطوير لوحات الإدارة على .NET: يكفي تعريف الكيانات لتحصل على لوحة إدارة بصلاحيات المستخدمين وواجهات API قياسية، مع دعم مدمج لـ SSO وخادم OAuth وتعدّد المستأجرين. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | سمة واجهة أمامية لـ Cube مبنية على Vue 3 + Element Plus: يكفي تعريف المتحكّمات وبيانات الحقول الوصفية في الخلفية للحصول على صفحات CRUD جاهزة، مع دعم التجاوز الجزئي والتجميع بالواجهات المصغّرة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | سمة واجهة أمامية لـ Cube مبنية على React 19 + Ant Design 6: تولّد القوائم والنماذج وفق بيانات الحقول الوصفية من الخلفية، ومع NewLife.Cube يكفي إضافة الحزمة للحصول على لوحة إدارة متكاملة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | تجمع منصة واحدة تسجيل التطبيقات الموزّعة واكتشافها والتهيئة والمراقبة والنشر والبوابة؛ ويكفي التطبيق سطران من الشيفرة وتثبيت وكيل واحد على العقدة للانضمام. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | منصة توزيع المهام والحوسبة الفورية للبيانات بلغة .NET خالصة: تقسّم المهام الكبيرة إلى أجزاء متوازية وتعيد المحاولة تلقائيًا عند الفشل، ويكفي العمل كتابة Handler واحد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **الذكاء الاصطناعي والواجهات والرؤية** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | مكتبة ذكاء اصطناعي مفتوحة المصدر لـ .NET: تربط 47 مزوّد خدمة نماذج عبر واجهة IChatClient الموحّدة، وتوفّر استدعاء الدوال وMCP والقدرات متعدّدة الوسائط والمتعدّدة الوكلاء. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | نظام محادثة ويب قياسي مفتوح المصدر وبوابة AI مبنيان على NewLife.AI: يوفّران المحادثة متعدّدة النماذج وإدارة المهارات والاستخدام، ويمكن نشرهما مستقلين أو تضمينهما في ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | مكتبة صور .NET مُدارة بالكامل: تنجز الترميز وفك الترميز للصيغ المتعددة ومعالجة البكسلات والرسم ثنائي الأبعاد دون الحاجة إلى مكوّنات رسوميات النظام، وتدعم NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | إطار واجهات متعدّد المنصات للواجهات البشرية-الآلية HMI في التحكّم الصناعي ولوحات المراقبة ومكاتب الابتكار التقني المحلي: يوفّر بأسلوب مُدار بالكامل شجرة الواجهة والتخطيط والأنماط وتوجيه الإدخال، مع أولوية للجسر الأصلي والرسم الذاتي كبديل احتياطي. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | مكتبة فهم بصري لـ .NET: تحوّل البكسلات إلى نصوص وباركود وأجسام ووجوه قابلة للبحث واتخاذ القرار، مع محرّك تعرّف قابل للاستبدال. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | مكتبة تعلّم آلي لبيانات الجداول والبيانات المتدفّقة لـ .NET: تحوّل جداول العمل إلى نماذج قابلة للنشر عبر أربع خطوات هي جلب البيانات والتدريب والحفظ والتنبؤ، وتعيد استخدام نتائج التدريب الخارجية عبر ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **الصناعة وإنترنت الأشياء** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | مكتبة معايير لإنترنت الأشياء: تعرّف واجهة موحّدة لبرامج التشغيل ونموذج الأجهزة وعقود النقل، وتفصل منصات IoT عن برامج تشغيل العتاد، وتوفّر برامج تشغيل عامة للمنفذ التسلسلي وTCP وHTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | مكتبة بروتوكول Modbus للمواقع الصناعية: تجمع طرفي الرئيس والتابع، وتغطي 19 رمز وظيفة والنقل عبر TCP/UDP/RTU/ASCII، وتدعم الجمع الدفعي بدمج العناوين المتتالية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | مكتبة بروتوكول Siemens S7: تصل بأسلوب مُدار بالكامل إلى سلاسل S7-200 حتى S7-1500 وغيرها، وتدعم قراءة نطاقات DB ومناطق الإدخال/الإخراج وكتابتها، وتضمّ محاكي PLC مدمجًا ويمكن استخدامها برنامج تشغيل قياسيًا لـ IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | مكتبة بروتوكول PLC من Omron: تغطي طرازات الشبكة والمنفذ التسلسلي عبر FINS/TCP وFINS/UDP وHostLink، وتنجز قراءة مناطق التخزين وكتابتها ومراقبة الأجهزة بلا اعتماديات خارجية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | مكتبة اتصال PLC من Mitsubishi: تغطي سلاسل FX وQ وiQ-R وغيرها عبر FxLinks التسلسلي وإطارات MC وSLMP الإيثرنت، وهي مُدارة بالكامل ولا تعتمد على مكتبات ترخيص تجارية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | برنامج تشغيل اتصال PLC من Schneider: يحلّل العناوين الأصلية مثل %MW و%M و%I و%QW عبر Modbus TCP، ويخفي تفاصيل البروتوكول بالقراءة والكتابة على شكل وسوم والتحويل التلقائي للأنواع. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | برنامج تشغيل بروتوكولي OPC UA وOPC DA: يوحّد نوعَي خادم OPC في واجهة قراءة وكتابة لنقاط IoT، ويعيد نتائج مع رمز الجودة والطابع الزمني، موجّهًا للتحكّم في العمليات والجمع في التصنيع. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | مكدّس بروتوكول BACnet/IP لأتمتة المباني: ينفّذ بأسلوب مُدار بالكامل اكتشاف الأجهزة وقراءة الخصائص وكتابتها والاشتراك في تغييرات COV ومعالجة الإنذارات، ويجمع العميل والخادم، ويمكن استخدامه برنامج تشغيل لمنصات IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | مكدّس كامل لخادمَي شبكة LoRaWAN وتطبيقاتها: منفّذ بلغة C# خالصة، يتصل ببوابات Semtech وينجز انضمام OTAA/ABP وجدولة الإرسال الهابط لفئتي Class A/C وحفظ البيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | منصة إنترنت أشياء خفيفة وبوابة طرفية: تتصل بالأجهزة في الاتجاه الجنوبي عبر برامج تشغيل NewLife.IoT، وترفع البيانات وتنزّل التحكّم في الاتجاه الشمالي عبر HTTP/MQTT، ويمكن استخدامها هيكلًا لمنصة مخصّصة. | — |
| **تليماتيكا المركبات** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | سلسلة كاملة لتحديد مواقع المركبات ومراقبتها وفق JT/T 808: تغطي إصدارات البروتوكول 2011/2013/2019 وأكثر من 70 جسم رسالة، مع بوابة TCP ولوحة إدارة ويب وخدمات استهلاك البيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | بروتوكول JT/T 809 لربط المنصّات وفق المعيار الوزاري: يوفّر العميل والخادم لمنصّات الإشراف على النقل بين المستويات الأعلى والأدنى، ويدعم تشفير الوصلة، ويغطي رسائل الأعمال في الإصدارات 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | بروتوكول JT/T 1078 لفيديو المركبات: يحلّل RTP ويعيد تغليفه بصيغتي FLV/fMP4، ويوفّر الوصول عبر TCP/UDP والبث المباشر عبر HTTP/WebSocket وإعادة تشغيل التسجيلات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مكوّنات المجال** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | مكتبة مستندات مكتبية مفتوحة المصدر لـ .NET: تقرأ وتكتب Excel وWord وPPT وPDF وغيرها بشكل موحّد بلا اعتماديات خارجية، وتوفّر للتحرير بالذكاء الاصطناعي لقطات للبنية ورقعًا مرتبطة بنقاط إرساء. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | مكتبة معالجة صوتية متعدّدة المنصات لـ .NET: تنفّذ الترميز وفك الترميز وDSP والمعالجة المسبقة للكلام وقراءة الحاويات وكتابتها بأسلوب مُدار أولًا، مع إمكانية تركيب سلسلة الإشارات بحرية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | مكتبة فيديو لـ .NET موجّهة لمراقبة إنترنت الأشياء والبث المباشر: تنظّم الترميز وفك الترميز والحاويات ودفع البث عبر API على مستوى الإطار، وتغطي ONVIF وGB/T 28181 وغيرها من سيناريوهات الفيديو. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | توحّد واجهة IMap واحدة خدمات الخرائط مثل Baidu وAMap وTencent وTianditu، مع تحويل الإحداثيات وقاطع الدائرة متعدّد المفاتيح مدمجين، بحيث ينتقل التطبيق بين المزوّدين دون تعديل الشيفرة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | مكتبة تحديد موقع عناوين IPv4 موجّهة للخوادم: تعتمد دون اتصال بحثًا ثنائيًا بالتعيين في الذاكرة لتجنّب تحميل الجدول كاملًا، وتوفّر في الوضع المتصل استعلامًا اختياريًا مع تخزين مؤقت، وملف البيانات يُحدَّث تلقائيًا. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | مكتبة عطل صينية تعمل دون اتصال للحضور والجداول والفوترة: تضمّ ترتيبات العطل وأيام العمل المعدّلة للسنوات السابقة، ويمكنها استنتاج السنوات المستقبلية، مع التقويم القمري والفصول الشمسية الأربعة والعشرين. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **الأدوات والمنتجات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | صندوق أدوات متعدّد المنصات ويعمل دون اتصال للمطوّرين وفِرق التشغيل: يدمج توليد الشيفرة وتصحيح الشبكات والأجهزة الصناعية والتشفير وفك التشفير والتعبيرات النمطية ومعالجة النصوص وغيرها. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | مكتبة للتحكّم في ترتيب تنفيذ اختبارات xUnit: تدعم التنفيذ بترتيب الشيفرة المصدرية، ويمكنها تحديد الأولوية بسمة TestOrder، لتعمل الحالات المعتمدة على تسلسل معيّن كما هو متوقّع. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | مضيف خادم وكيل: تستضيف العملية الواحدة إعادة توجيه منافذ NAT والوكيل الأمامي والعكسي لـ HTTP، ويمكن تثبيتها خدمة نظام، وتدعم التحديث الفوري للتهيئة وNativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | منصة Git للاستضافة الذاتية جاهزة للاستخدام: تدعم المستودعات العامة والخاصة والصلاحيات على مستويي الفِرق والأفراد، وتضمّ تصفّح الشيفرة ومراجعة Blame وتدقيق العمليات. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | مثبّت بيئة تشغيل .NET يمكن تشغيله من مضيف أقدم: يختار تلقائيًا إصدار LTS/STS وفق النظام ويثبّته بصمت، ويغطي إصدارات Windows القديمة وLinux. | — |

> تعرض الشارات الحزمة الرئيسية لكل مشروع؛ ويعرض OPC حزمتي UA وDA جنبًا إلى جنب، أما بقية حزم السمات وحزم الإضافات والحزم التابعة فمذكورة في صفحاتها على NuGet. للمكوّنات الأخرى غير المدرجة في الجدول (إضافات Office وبرامج تشغيل البروتوكولات والسمات وغيرها) انظر [منظمة NewLifeX](https://github.com/NewLifeX) و[newlifex.com](https://newlifex.com).

## الفريق

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تأسّس فريق NewLife في عام 2002، وكرّس أكثر من عشرين عامًا لمنظومة تقنيات .NET وإنترنت الأشياء والذكاء الاصطناعي، ويقود ما يقارب 100 مشروع مفتوح المصدر (تضمّ خريطة المنظومة 48 مشروعًا رئيسيًا)، ومبدؤه "لا أسبقية في التعلّم — الإتقان يكسب الاحترام".

تغطي المشاريع مفتوحة المصدر قطاعات الطاقة والخدمات اللوجستية والشحن السريع والرعاية الصحية وإلكترونيات السيارات والتحكّم الصناعي والتعليم والتجارة الإلكترونية العابرة للحدود وإدارة المؤسسات والإنترنت والبيانات الضخمة والابتكار التقني المحلي، وتقدّم لهذه القطاعات حلولًا متكاملة تجمع البرمجيات والعتاد.

نُزّلت المكوّنات مفتوحة المصدر <!--nuget-total:start-->6.97M<!--nuget-total:end--> مرة من NuGet (على مستوى المنظومة بأكملها، حتى 2026-12).

الموقع: https://newlifex.com · المنظمة مفتوحة المصدر: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>حساب WeChat الرسمي: 智能大石头 (امسح للاشتراك)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## الترخيص

هذا المشروع مرخّص بموجب [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 فريق NewLife. يمكنك استخدامه وتعديله وإعادة توزيعه بحرية.

> إذا كان هذا المشروع مفيدًا لك، فنرحّب بمنحه نجمة (Star) أو مشاركته مع فريقك أو تقديم اقتراحات تحسين عبر Issue/PR.
