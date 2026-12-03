# NewLife.AntJob - Lập lịch đàn kiến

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ Bản dịch này có thể lỗi thời; bản gốc có thẩm quyền là [English README](README.md).
**AntJob** là nền tảng lập lịch tác vụ phân tán và dữ liệu thời gian thực viết thuần .NET: mọi tác vụ lớn được chia thành các lát thời gian/dữ liệu chạy song song, gửi tới các nút thực thi co giãn, tự động thử lại khi thất bại và chạy lại để bù dữ liệu, kèm bảng điều khiển web để giám sát trực tiếp.

Mã nguồn mở: [https://github.com/NewLifeX/AntJob](https://github.com/NewLifeX/AntJob)  
Hướng dẫn: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)  
Bản demo trực tuyến (môi trường được lưu trữ): [http://ant.newlifex.com](http://ant.newlifex.com/)  

**Mục lục**: [Bắt đầu nhanh](#bắt-đầu-nhanh) · [Tính năng chính](#tính-năng-chính) · [Bản đồ hệ sinh thái](#bản-đồ-hệ-sinh-thái) · [Tài liệu](#tài-liệu) · [Đóng góp](#đóng-góp) · [Nhóm](#nhóm) · [Giấy phép](#giấy-phép)

## Bắt đầu nhanh

### Cài đặt

```bash
dotnet add package NewLife.AntJob
```

### Mẫu dự án (khuyến nghị)

```
dotnet new install NewLife.Templates
# Create a project with an AntJob sample
dotnet new antjob --name TestJob
cd TestJob
dotnet run
```

### Ví dụ tối giản

Mã nguồn dưới đây nằm trong [Samples/HisAgent](https://github.com/NewLifeX/AntJob/tree/master/Samples/HisAgent). Hãy tạo một dự án .NET Core 3.1+ và tham chiếu AntJob từ NuGet. Khởi tạo một Scheduler và cấu hình một network provider.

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

Thêm handler cho tác vụ lập lịch đầu tiên:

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

Handler của tác vụ phải kế thừa `Handler` và ghi đè `Execute` để hiện thực logic nghiệp vụ. Time và Step đặt trong hàm khởi tạo chỉ dùng cho lần đăng ký đầu tiên; các thay đổi về sau được thực hiện trên bảng điều khiển.

Hoặc dùng handler bất đồng bộ cho tác vụ lập lịch:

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

### Chạy thử

Ở lần chạy đầu, client tự động thử kết nối tới `tcp://127.0.0.1:9999` và `tcp://ant.newlifex.com:9999` (chính/dự phòng) theo cấu hình `AntSetting`. Nếu `Server` được cấu hình bằng địa chỉ `http(s)://`, client tự chuyển sang kênh HTTP và nhận thông báo đẩy về qua WebSocket.

Ví dụ log:

```sql
21:33:08.470  1 N - Start job scheduling engine [AntJob.Providers.NetworkJobProvider], jobs [1], timer 5s
21:33:08.471  1 N - HelloJob start work False range (2020-04-09 00:00:00, 0001-01-01 00:00:00) Offset=15 Step=10 MaxTask=8
```

### Bảng điều khiển web và đặt lại

Triển khai AntJob.Web (IIS / Kestrel / Docker) rồi đổi thiết lập Server của client trỏ tới địa chỉ dịch vụ của nó. Không cần AntServer riêng:

```json
{
  "Ant": {
    "Server": "https://ant.example.com",
    "AppId": "MyJobApp",
    "Secret": ""
  }
}
```

Sau khi client đăng nhập, nó mở một kết nối WebSocket dài hạn tới `/AntJob/Notify` thông qua heartbeat HTTP để nhận thông báo khi tác vụ thay đổi và khi có thông điệp đến; khi WebSocket không khả dụng, client vẫn hoạt động theo chu kỳ polling. Khi một tác vụ được bật trên bảng điều khiển, trung tâm lập lịch chia công việc theo mốc thời gian và phân phát: bạn có thể xem chi tiết tác vụ, thử lại các lỗi và đặt lại hàng loạt để tính lại lịch sử. Chạy nhiều Agent để mở rộng quy mô — mỗi tác vụ chỉ do đúng một nút thực thi, và các lần thất bại được thử lại theo chính sách.

### Chỉ lập lịch bằng tệp cục bộ

Khi không cấu hình `NetworkJobProvider`, Provider cục bộ mặc định được dùng, phù hợp để gỡ lỗi ngoại tuyến trên một máy.

### Docker (minh họa)

> Hiện chưa có image chính thức; bạn có thể tự đóng gói trong tổ chức của mình:

```
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
COPY ./publish/ .
ENTRYPOINT ["dotnet","AntJob.Web.dll"]
```

### Mô hình triển khai

| Mô hình | Mô tả |
| --- | --- |
| Máy đơn | Web + Server + JobApp trên cùng một máy để phát triển và kiểm thử |
| Sẵn sàng cao hai trung tâm | Hai địa chỉ trung tâm lập lịch phân tách bằng dấu phẩy (chính/dự phòng), client tự động chuyển đổi khi có sự cố |
| Cụm nhiều nút thực thi | Nhiều nút thực thi, nhóm theo nghiệp vụ hoặc tải, cùng kết nối tới một trung tâm lập lịch thống nhất |
| Kết hợp | Hai trung tâm + nhiều nút thực thi trong môi trường thật; cụm riêng cho kiểm thử/staging |

## Tính năng chính

AntJob vận dụng ý tưởng “đàn kiến chuyển nhà” để chia mọi tác vụ lớn thành những phần nhỏ chạy song song. Ý tưởng ra đời tại Lục Gia Chủy (Thượng Hải) năm 2008, giữa cuộc khủng hoảng tài chính, nhằm đáp ứng nhu cầu cấp bách của các tổ chức tài chính về phân tích dữ liệu chi phí thấp, hiệu quả cao. Các hệ thống tương đương gồm XxlJob, Quartz, Hangfire, Airflow (trong một số tình huống) và các cụm script hẹn giờ tự xây; AntJob nhấn mạnh “phân lát dữ liệu/thời gian + thử lại + nhiều chế độ thống nhất” và tích hợp không xâm lấn vào hệ sinh thái .NET sẵn có của doanh nghiệp, được kiểm chứng bằng lập lịch quy mô nghìn tỷ và hàng chục tỷ bản ghi làm sạch dữ liệu.

<details>
<summary><b>Tình huống sử dụng điển hình</b> (4)</summary>

| Kịch bản | Vì sao AntJob phù hợp |
| --- | --- |
| Log / đơn hàng / giao dịch / dữ liệu thiết bị khối lượng lớn | Trích xuất liên tục và tính toán thời gian thực trên tập dữ liệu ngày càng lớn |
| Tổng hợp cuốn theo cửa sổ thời gian | Cửa sổ giây / phút / giờ / ngày / Cron tùy chỉnh được tính lần lượt từng lát |
| Bù dữ liệu và tính lại | Có thể đặt lại các khoảng lịch sử và chạy lại mà không ảnh hưởng cửa sổ đang chạy |
| Xử lý hàng loạt đồng thời cao | Phân tán trên nhiều trung tâm dữ liệu với số nút co giãn |

</details>

<details>
<summary><b>Năng lực cốt lõi</b> (11)</summary>

| Năng lực | Giá trị mang lại |
| --- | --- |
| Nhiều chế độ lập lịch | Thời gian, cửa sổ dữ liệu, thông điệp, Cron, câu lệnh SQL và script C# động |
| Phân lát thời gian/dữ liệu của tác vụ | Tới mức giây, có bắt kịp, bù dữ liệu và đặt lại hàng loạt |
| Giao tác vụ tin cậy | Tự động thử lại sau khi lỗi, chịu được sự cố phụ thuộc tạm thời |
| Cụm co giãn | Nút thực thi vốn không trạng thái, mở rộng hay thu hẹp bất cứ lúc nào |
| Giao thức giao tiếp | HTTP REST + thông báo đẩy WebSocket (mặc định khuyến nghị), tương thích RPC TCP của NewLife.Remoting |
| Giám sát trực quan | Bảng điều khiển web với đường cong tác vụ, trạng thái task và nút trực tuyến theo thời gian thực |
| Bảng điều khiển tác vụ | Chỉnh tham số động kèm thống kê lúc chạy ngay trên bảng điều khiển |
| Provider cắm rời | Hiện thực `IJobProvider` cho nguồn mạng, tệp và nguồn tùy chỉnh cục bộ |
| Phụ thuộc nhẹ | Lõi dựa trên hệ sinh thái NewLife (log, cấu hình, tracing), giảm độ phức tạp bên ngoài |
| Đa nền tảng và đa TFM | Từ .NET Framework 4.5 đến .NET 8/9 |
| Strong name và tương thích lâu dài | Thuận tiện cho triển khai riêng và đóng gói thứ cấp trong doanh nghiệp |

</details>

<details>
<summary><b>Chế độ lập lịch</b> (5)</summary>

| Chế độ | Tình huống dùng, độ chi tiết và trường khóa |
| --- | --- |
| Thời gian / Cron | Tác vụ định kỳ thông thường với độ chi tiết từ giây đến Cron, điều khiển bởi `Job.Time` / `Cron`; biểu thức Cron thay cho khoảng Start+Step cố định |
| Dữ liệu (cửa sổ thời gian) | Xử lý dữ liệu mới thêm theo lát thời gian (từ giây đến cửa sổ bất kỳ), điều khiển bởi Start / End; cửa sổ thiếu được tự động bù, lý tưởng cho tính toán cuốn trên bảng nhật ký và bảng log |
| Thông điệp | Chế độ bị động, hướng thông điệp theo thời gian thực: `Body` của thông điệp đẩy vào hoặc hàng đợi từ bên ngoài trở thành một task |
| SQL / hướng dữ liệu | Quét một bảng dữ liệu và cắt theo khóa chính/thời gian (theo lô); thành phần mở rộng thường dùng để bù dữ liệu lịch sử hoặc di chuyển hàng loạt |
| Script C# động | Thử nghiệm nhanh và cập nhật nóng cho logic nhỏ; script được biên dịch và chạy lúc thực thi, chịu giới hạn phân quyền/sandbox |

</details>

<details>
<summary><b>Kiến trúc và mô-đun cốt lõi</b> (9)</summary>

| Thành phần | Trách nhiệm |
| --- | --- |
| AntJob.Server | Logic máy chủ trung tâm lập lịch: siêu dữ liệu Job & Task, phân lát, gán việc và chính sách thử lại |
| AntJob.Web | Nền tảng quản trị trực quan xây trên NewLife.Cube: tách biệt ứng dụng theo tenant, phân quyền, giám sát |
| AntJob (thư viện) | SDK client: trừu tượng Scheduler và Handler, giao tiếp mạng, lớp bọc ngữ cảnh |
| AntJob.Extensions | Kiểu lập lịch mở rộng: SqlMessage, DataHandler, MessageHandler, CSharpHandler, v.v. |
| Samples | Dự án mẫu (HisAgent, HisData, HisWeb, HelloWork) |
| Scheduler | Lõi điều phối lập lịch, quản lý vòng đời handler và phân phát tác vụ |
| Handler | Lớp cơ sở cho mô-đun nghiệp vụ; mỗi mô-đun hiện thực `Execute` / `ExecuteAsync` |
| IJobProvider | Provider nguồn tác vụ hỗ trợ nguồn mạng, cục bộ và tùy chỉnh |
| JobContext | Môi trường và trạng thái thực thi của một tác vụ, gồm thống kê và trợ giúp ghi log |

</details>

<details>
<summary><b>Độ tin cậy và nhất quán</b> (6)</summary>

| Bảo đảm | Cách hoạt động |
| --- | --- |
| Gán tác vụ nguyên tử | Một ID tác vụ chỉ được đúng một nút nhận |
| Máy trạng thái | Ready -> Processing -> Completed / Error / Cancelled |
| Thử lại tự động | Tác vụ lỗi được thử lại sau một khoảng trễ (mặc định 1 phút), tối đa N lần (cấu hình được) |
| Cơ chế đặt lại | Đặt lại hàng loạt một khoảng lịch sử để tính lại (bù dữ liệu / hiệu chỉnh) |
| Tính idempotent | Logic nghiệp vụ nên ghi idempotent theo khóa chính/cửa sổ thời gian |
| Heartbeat và bảng trực tuyến | Phát hiện nút trực tuyến/ngoại tuyến theo thời gian thực, hỗ trợ co giãn |

</details>

<details>
<summary><b>Cấu hình</b> (7)</summary>

| Thiết lập | Ý nghĩa |
| --- | --- |
| `Server` | Địa chỉ trung tâm lập lịch. `http(s)://` dùng kênh HTTP + WebSocket, `tcp://` dùng kênh tương thích RPC, ví dụ `https://a.example.com,https://b.example.com` hoặc `tcp://a:9999,tcp://b:9999` |
| `AppID` / `Secret` | Thông tin xác thực tách biệt ứng dụng, tự đăng ký hoặc phân phối thủ công |
| `Debug` | Công tắc gỡ lỗi, xuất log chi tiết hơn |
| `UseRegistry` | Có phân giải địa chỉ dịch vụ qua registry Stardust hay không (mặc định true); đặt false khi kết nối trực tiếp qua gateway |
| `MessageIdlePeriod` | Chu kỳ hỏi rỗi cho tác vụ kiểu thông điệp, tính bằng giây (mặc định 15); thông báo thông điệp qua kênh HTTP đánh thức ngay |
| Cơ sở dữ liệu | Kết nối phía Web/Server tự tạo bảng qua reverse engineering của XCode |
| Tích hợp Stardust | Registry, APM và trung tâm cấu hình tùy chọn cho phía Web/Server |

</details>

<details>
<summary><b>Cơ chế mở rộng</b> (6)</summary>

| Cơ chế | Cách dùng |
| --- | --- |
| Handler tùy chỉnh | Kế thừa `Handler`, ghi đè `Execute(JobContext ctx)` và trả về số mục xử lý thành công |
| Provider nguồn dữ liệu tùy chỉnh | Hiện thực `IJobProvider` (ví dụ Kafka / Redis Stream / REST) |
| Lập lịch theo thông điệp | `MessageHandler` biến thân thông điệp bất kỳ thành tác vụ |
| SQL / hướng dữ liệu | `SqlMessage` + `DataHandler` quét và cắt dữ liệu |
| Script động | `CSharpHandler` cho phép thử nhanh qua script (giới hạn quyền trong môi trường thật) |
| Đóng gói dạng plugin | Strong name và hỗ trợ đa TFM cho phép handler nằm trong assembly riêng và cắm nóng |

</details>

<details>
<summary><b>Hiệu năng và quy hoạch dung lượng</b> (7)</summary>

| Hạng mục | Khuyến nghị |
| --- | --- |
| Khối lượng lát mỗi tác vụ | Tới hàng chục tỷ bản ghi lịch sử tác vụ, tùy dung lượng cơ sở dữ liệu |
| Thông lượng mỗi nút | Phụ thuộc logic nghiệp vụ của handler; chi phí lập lịch của framework rất nhỏ (điều khiển lập lịch trong bộ nhớ) |
| Áp lực GC | Dùng object pool và cache nội bộ, tận dụng tối ưu của NewLife.Core |
| Độ chi tiết lát | Giữ vừa phải; lát quá nhỏ làm tăng chi phí siêu dữ liệu lập lịch |
| Áp lực cơ sở dữ liệu | Dùng I/O theo lô hoặc cache để giảm tải cơ sở dữ liệu |
| Cửa sổ tính toán lớn | Ưu tiên chế độ Data với vòng lặp cửa sổ con |
| Quy mô đã kiểm chứng | Gửi SMS hàng loạt cho quỹ, cắt 6 tỷ dòng từ một bảng, 12 triệu đơn chuyển phát mỗi ngày, hàng chục tỷ bản ghi làm sạch dữ liệu và lập lịch quy mô nghìn tỷ mỗi năm |

</details>

<details>
<summary><b>Khái niệm cốt lõi</b> (5)</summary>

| Khái niệm | Ý nghĩa |
| --- | --- |
| Job | Cấu hình tác vụ: thời gian/step/Cron/chế độ/giới hạn đồng thời, v.v. |
| Task | Đơn vị thực thi nhỏ nhất sau khi Job được khởi tạo, gồm mốc thời gian hoặc khoảng và thân thông điệp |
| Handler | Nơi mang logic nghiệp vụ, vòng đời do Scheduler quản lý |
| JobContext | Ngữ cảnh thực thi của một tác vụ, gồm Task, thống kê và trợ giúp ghi log |
| IJobProvider | Provider nguồn tác vụ (mạng/cục bộ/tùy chỉnh) |

</details>

<details>
<summary><b>So sánh với các scheduler khác</b> (4)</summary>

| Hệ thống | AntJob khác ở đâu |
| --- | --- |
| Quartz.NET | Thư viện lập lịch/Cron thuần; AntJob bổ sung phân lát dữ liệu/thông điệp, tính lại và phân mảnh cụm đơn giản |
| Hangfire | Tác vụ nền bền vững; AntJob tập trung vào phân lát thời gian/dữ liệu liên tục thay vì hàng đợi tác vụ một lần |
| XXL-JOB | Hệ sinh thái Java; AntJob thuần .NET với nhiều chế độ thống nhất và script động |
| Airflow | Điều phối DAG; AntJob nhẹ hơn, tập trung xử lý cửa sổ tần suất cao và có thể bổ trợ Airflow |

</details>

<details>
<summary><b>Câu hỏi thường gặp</b> (5)</summary>

| Câu hỏi | Trả lời |
| --- | --- |
| Vì sao tác vụ mặc định bị dừng sau khi đăng ký? | Để tránh hàng loạt tác vụ khởi chạy trước khi cấu hình tham số; hãy bật thủ công trên bảng điều khiển web |
| Làm sao tính lại dữ liệu một tháng? | Đổi thời gian bắt đầu trong bảng điều khiển tác vụ, đặt lại khoảng thời gian chỉ định, hoặc chọn hàng loạt task và đặt lại |
| Tác vụ lỗi có chặn các tác vụ sau không? | Không; tác vụ lỗi được thử lại sau một khoảng trễ trong khi các cửa sổ khác vẫn tiếp tục được lập lịch |
| Có thể chỉ dùng HTTP/WebSocket không? | Có. Đặt `Server` thành địa chỉ `http://` hoặc `https://` và client tự dùng HTTP REST + thông báo WebSocket mà không cần AntServer riêng; địa chỉ `tcp://` giữ kênh tương thích RPC |
| Làm sao hạn chế rủi ro của script? | Tắt CSharpHandler không dùng, hoặc cô lập nó trong tiến trình riêng với cấu hình quyền tối thiểu |

</details>

<details>
<summary><b>Tiến độ nâng cấp v4</b> (5)</summary>

| Hạng mục | Trạng thái |
| --- | --- |
| Truy cập HTTP | Xong: AntWeb cung cấp dịch vụ lập lịch, không cần AntServer; thông báo đẩy WebSocket đi kèm kênh HTTP |
| Lập lịch hẹn giờ nâng cao | Xong: hỗ trợ biểu thức Cron, dần thay thế bước Start+Step cố định |
| Tác vụ tạo trước | Dự kiến: chạy đúng thời điểm (cải thiện độ chính xác, cần đánh giá) |
| Trễ tác vụ chủ động | Xong: yêu cầu trễ trong khi thực thi mà không tính là thất bại |
| Thêm chế độ lập lịch | Dự kiến: AntAgent thường quy, tích hợp lập lịch SQL / lập lịch C#, sau đó là chế độ trích xuất và đẩy |

</details>

<details>
<summary><b>Lộ trình sau v4</b> (4)</summary>

| Hạng mục | Mô tả |
| --- | --- |
| API trễ tác vụ chủ động | Đánh giá trễ trong khi thực thi và chạy sau đó mà không tính là lỗi |
| Kênh cảnh báo cắm rời | Email / Webhook / WeCom và các kênh khác |
| Xuất chỉ số giám sát | Xuất đa chiều cho Prometheus / OpenTelemetry |
| Lớp DAG tùy chọn | Điều phối DAG / phụ thuộc sau khi lõi ổn định |

</details>

### Sơ đồ kiến trúc

Cấu trúc thành phần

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

Ứng dụng tác vụ (hiện thực IJob)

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

Kiến trúc chủ/tớ của trung tâm lập lịch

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

## Bản đồ hệ sinh thái

NewLife là một hệ sinh thái phân tầng gồm các dự án mã nguồn mở được đánh phiên bản độc lập. Bản đồ dưới đây được dùng nguyên văn ở mọi kho NewLife; mỗi dự án liên kết tới kho của nó và gói NuGet chính.

| Dự án | Chức năng | Lượt tải |
| --- | --- | --- |
| **Nền tảng** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Ghi log, cấu hình, cache, mạng, tuần tự hóa, lập lịch và tracing APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dữ liệu: bảng đơn ở quy mô hàng chục tỷ dòng, tự động phân mảnh, tách đọc-ghi, hơn 10 cơ sở dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Thư viện mạng hiệu năng cao: 1,77 triệu pps / 14,5 Gbps trên một máy (TCP 1KB, 2026-10), 4 triệu kết nối TCP dài hạn. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Giao tiếp giao thức và khung RPC cho ứng dụng client/server và thiết bị IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Cài đặt ứng dụng .NET như daemon của hệ điều hành: dịch vụ Windows và systemd trên Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Mẫu dự án `dotnet new` cho console, web, API, dịch vụ, dữ liệu và IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dữ liệu & nhắn tin** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis với độ trễ micro giây, hàng triệu thao tác/giây và hàng đợi thông điệp tích hợp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ thuần managed cho Apache RocketMQ và Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Client và máy chủ MQTT, bao gồm kết nối Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Cơ sở dữ liệu lai viết bằng C#: nhúng hoặc qua mạng, quan hệ, chuỗi thời gian, hàng đợi thông điệp và KV trong một. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Trình điều khiển MySql và lớp trợ giúp xây trên ngăn xếp dữ liệu NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Trình điều khiển TDengine ADO.NET thuần managed với truyền tải REST, WebSocket và RPC gốc, không phụ thuộc native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Trình điều khiển Presto/Trino ADO.NET thuần C# không phụ thuộc bên thứ ba, tích hợp ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & phân tán** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Khung nền tảng quản trị nhanh: phân quyền, SSO, máy chủ OAuth và khung CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Mẫu front-end tách rời cho Cube: backend WebAPI kèm Swagger cùng client React, Vue và Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Nền tảng dịch vụ phân tán: quản lý nút, APM, trung tâm cấu hình, đăng ký và trung tâm phát hành. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Nền tảng lập lịch tác vụ phân tán và dữ liệu thời gian thực với phân mảnh, thử lại và backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & thị giác** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Client thống nhất cho 46 nhà cung cấp LLM cùng ChatAI, ứng dụng chat web sẵn sàng chạy. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Nền tảng xử lý ảnh thuần managed: mô hình pixel, khế ước codec, vẽ và siêu dữ liệu không phụ thuộc native. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Thuật toán thị giác: OCR, mã vạch, phát hiện đối tượng và nhận diện khuôn mặt trên nền NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Học máy dạng bảng cho .NET: biến bảng cơ sở dữ liệu và trang tính Excel thành mô hình dự đoán và phân loại có thể triển khai. | — |
| **Công nghiệp & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Thư viện chuẩn IoT định nghĩa khế ước giao thức và trừu tượng thiết bị. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Triển khai Modbus TCP/RTU/ASCII trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Giao thức PLC Siemens trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Giao thức PLC Omron trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Giao thức PLC Mitsubishi Melsec trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Trình điều khiển giao tiếp PLC Schneider xây trên Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Client OPC cho truy cập dữ liệu công nghiệp. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Ngăn xếp giao thức tự động hóa tòa nhà BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Giao thức diện rộng công suất thấp LoRaWAN cho kết nối IoT tầm xa. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Nền tảng IoT mã nguồn mở nhẹ với quản lý gateway và thiết bị. | — |
| **Telematics xe cộ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Giao thức định vị xe JT/T 808: hơn 70 thân thông điệp, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Giao thức nền tảng-nền tảng JT/T 809 cho cơ quan quản lý giao thông. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video trên xe JT/T 1078: phân tích RTP, remux FLV/fMP4 và phát trực tiếp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Thành phần miền** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Một gói cho Excel, Word, PPT, PDF và hơn 15 định dạng tài liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Âm thanh đa nền tảng: codec, I/O thiết bị, DSP, container và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, định dạng container, xử lý khung hình và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Giao diện thống nhất trên Baidu, AMap, Tencent và Tianditu với mã hóa địa lý và chuyển đổi tọa độ. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Định vị địa lý IPv4 với cơ sở dữ liệu ánh xạ bộ nhớ ngoại tuyến và API trực tuyến dự phòng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Thư viện nhận diện ngày lễ và ngày làm bù của Trung Quốc với dữ liệu theo năm tích hợp và hỗ trợ lễ âm lịch, hoàn toàn ngoại tuyến. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Công cụ & sản phẩm** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Hộp công cụ nhà phát triển: mạng, cổng nối tiếp, mã hóa, regex, Modbus và MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Tiện ích mở rộng kiểm thử đơn vị: lớp cơ sở test, test hướng dữ liệu và trợ giúp tiêm phụ thuộc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Hệ thống quản lý mã nguồn Git tự lưu trữ. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Tự động cài đặt .NET runtime phù hợp khi được khởi chạy từ host cũ hơn. | — |

> Huy hiệu hiển thị gói chính của mỗi dự án; các gói theme, tiện ích mở rộng và vệ tinh được liệt kê trên trang NuGet tương ứng. Hơn 30 gói không có trong danh sách này (FTP, tiện ích Office, trình điều khiển giao thức, v.v.) có tại [tổ chức NewLifeX](https://github.com/NewLifeX) và trên [newlifex.com](https://newlifex.com).

## Tài liệu

| Tài liệu | Mô tả |
| --- | --- |
| [Yêu cầu](Doc/需求文档.md) | Tầm nhìn, mục tiêu cốt lõi, yêu cầu chức năng của 7 mô-đun chính và danh sách hoãn lại |
| [Danh sách tính năng](Doc/功能清单.md) | Theo dõi ba chiều hiện thực/kiểm thử/chú thích cho 85 tính năng (gồm cả bước kiểm tra tách bắt buộc) |
| [Kiến trúc](Doc/架构设计.md) | Kiến trúc phân tầng, trách nhiệm thành phần cốt lõi, sơ đồ tuần tự các luồng chính, quyết định thiết kế |
| [Triển khai HTTP và WebSocket](Doc/HTTP与WebSocket部署.md) | Cấu hình gateway, phát sóng Redis, các bước di chuyển và danh sách kiểm tra xử lý sự cố |
| [Đo hiệu năng thành phần cốt lõi](Doc/Benchmark/核心组件性能测试.md) | Dữ liệu benchmark và khuyến nghị tinh chỉnh cho biểu thức thời gian, thay thế mẫu và phân tích đoạn SQL |

- Hướng dẫn: [https://newlifex.com/blood/antjob](https://newlifex.com/blood/antjob)
- Bản demo trực tuyến: [http://ant.newlifex.com](http://ant.newlifex.com/)
- Quy tắc README đa ngôn ngữ: [Doc/多语言本地化.md](Doc/多语言本地化.md)

## Đóng góp

### Biên dịch và kiểm thử

```bash
dotnet build -c Release
dotnet test -c Release
# Only the main test project (net10.0), used by CI on win-x64 and linux-arm64
dotnet test AntTest/AntTest.csproj -c Release
```

- CI: `.github/workflows/test.yml` biên dịch, chạy kiểm thử và kiểm tra bản địa hóa cùng bộ chuyển đổi ngôn ngữ của README
- Kiểm tra README: `pwsh -File sync-readme-languages.ps1 -Check`, `pwsh -File sync-readme-package.ps1 -Check` và `pwsh -File check-readme-structure.ps1`
- Đo hiệu năng: `Benchmark/AntJob.Benchmarks` (BenchmarkDotNet)

### Cấu trúc kho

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

### Phát hành

Đẩy một tag có tiền tố `v` (ví dụ `v5.0.2026.1024`) để kích hoạt `.github/workflows/publish.yml`. Workflow đóng gói `AntJob`, `AntJob.Extensions` và `AntJob.Web`, phát hành lên NuGet.org và GitHub Packages, rồi tạo GitHub Release với ghi chú lấy từ mục `ChangeLog.md` tương ứng (asset gồm nupkg và snupkg). Chạy thủ công chỉ phát hành gói, không tạo Release. Các commit trên master chạm vào `AntJob/` hoặc `AntJob.Extensions/` cũng tạo gói beta qua `publish-beta.yml`.

### Phản hồi

- Trước khi gửi, hãy chắc rằng `dotnet build` và các bài kiểm thử liên quan đều qua; tuân theo phong cách mã của kho.
- Báo lỗi và góp ý qua [Issue](https://github.com/NewLifeX/AntJob/issues); hoan nghênh Star và PR.

## Nhóm

<img src="Doc/ant.png" width="96" align="left" alt="AntJob" />

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Thành lập năm 2002, nhóm NewLife đã dành hơn hai thập kỷ cho hệ sinh thái .NET và IoT, duy trì gần 100 dự án mã nguồn mở (44 dự án là nòng cốt của bản đồ này) và cung cấp giải pháp phần cứng, phần mềm tích hợp cho các ngành điện lực, logistics, y tế, điều khiển công nghiệp và internet. Chúng tôi theo đuổi phương châm “học vấn không phân thứ bậc — tinh thông ắt được tôn trọng”.

Các thành phần mã nguồn mở đã được tải <!--nuget-total:start-->6.48M<!--nuget-total:end--> lần từ NuGet (toàn hệ sinh thái, tính đến 2026-10).

Website: https://newlifex.com · Tổ chức mã nguồn mở: https://github.com/NewLifeX

<details>
<summary>Tài khoản WeChat chính thức: 智能大石头 (quét mã để theo dõi)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Giấy phép

Dự án này được cấp phép theo [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. Bạn có thể sử dụng, sửa đổi và phân phối lại một cách tự do.

> Nếu dự án này hữu ích với bạn, hãy Star, chia sẻ với nhóm của bạn hoặc gửi góp ý cải tiến qua Issue/PR.
