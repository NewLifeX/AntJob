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

## Bản đồ hệ sinh thái

Hệ sinh thái NewLife được phân lớp theo phụ thuộc, mỗi dự án có phiên bản riêng và phát hành độc lập. Bản đồ dưới đây được dùng nguyên văn trong mọi kho NewLife; mỗi dự án liên kết tới kho mã nguồn và gói NuGet tương ứng.

| Dự án | Chức năng | Lượt tải |
| --- | --- | --- |
| **Nền tảng cơ sở** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Thư viện lõi nền tảng của hệ sinh thái NewLife: cung cấp thống nhất các tính năng ghi log, cấu hình, cache, mạng, tuần tự hóa, lập lịch định kỳ và theo vết APM, cân bằng giữa hiệu năng cao và cấp phát thấp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dữ liệu .NET hiệu năng cao: dùng cache nhiều tầng, tự động chia bảng và chia cơ sở dữ liệu, truy vấn kiểu mạnh để hỗ trợ bảng đơn quy mô hàng chục tỷ dòng, tương thích hàng chục loại cơ sở dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Thư viện truyền thông mạng .NET hiệu năng cao, hỗ trợ giao thức TCP/UDP và SRMP, đo thực tế trên một máy đạt 1,77 triệu pps và 4 triệu kết nối dài hạn. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Khung truyền thông từ xa thống nhất cho .NET: dùng SRMP, HTTP và WebSocket để truyền tải RPC, đẩy dữ liệu dạng luồng, gửi lệnh xuống thiết bị và tự động cập nhật. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Khung dịch vụ đa nền tảng cho ứng dụng .NET chạy lâu dài: cài chương trình thành dịch vụ hệ thống, cung cấp thống nhất khởi động/dừng, giám sát, khởi động lại và tự phục hồi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Bộ mẫu dotnet new cho các dự án NewLife: gồm trang quản trị, WebApi, tầng dữ liệu, tác vụ nền, dịch vụ hệ thống và dịch vụ mạng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Lưu trữ dữ liệu & nhắn tin** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis .NET hiệu năng cao: độ trễ cỡ micro giây, tích hợp sẵn connection pool và hàng đợi thông điệp, tương thích với Redis trên Alibaba Cloud, Tencent Cloud và Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ .NET thuần managed: hỗ trợ truy cập qua cả hai giao thức Remoting và gRPC, không phụ thuộc bên thứ ba, tương thích với Apache RocketMQ và nhiều dịch vụ hàng đợi thông điệp trên đám mây. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Triển khai giao thức MQTT không phụ thuộc bên thứ ba: cùng một gói cung cấp client và Broker, hỗ trợ từ phiên bản 3.1 đến 5.0, tích hợp sẵn cụm máy chủ, cầu nối và bộ máy luật. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Cơ sở dữ liệu lai thuần C#: chạy ở cả chế độ nhúng và qua mạng, một bộ máy hợp nhất cơ sở dữ liệu quan hệ, chuỗi thời gian, hàng đợi thông điệp và lưu trữ khóa-giá trị; chỉ cần sao chép thư mục là có thể sao lưu và di chuyển. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Trình điều khiển MySQL ADO.NET thuần C#, không phụ thuộc bên thứ ba: tăng thông lượng bằng ghi hàng loạt theo pipeline và xử lý bất đồng bộ xuyên suốt, hỗ trợ XCode và EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Trình điều khiển TDengine ADO.NET thuần C#: tự động chọn REST, WebSocket hoặc RPC gốc theo địa chỉ; hai cách đầu không cần thư viện động trên máy. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Trình điều khiển ADO.NET thuần C#, không phụ thuộc bên thứ ba: một gói tương thích cả PrestoDB và Trino, ưu tiên tích hợp XCode và hỗ trợ EF Core/EF6 ở chế độ chỉ đọc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & phân tán** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Hạ tầng phát triển nhanh trang quản trị cho .NET: chỉ cần định nghĩa thực thể là có trang quản trị kèm phân quyền người dùng và API chuẩn; tích hợp sẵn SSO, máy chủ OAuth và khả năng multi-tenant. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Skin giao diện Vue 3 + Element Plus cho Cube: sau khi định nghĩa controller và siêu dữ liệu trường ở backend là có trang CRUD sử dụng được, hỗ trợ ghi đè cục bộ và lắp ghép micro-frontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Skin giao diện React 19 + Ant Design 6 cho Cube: sinh danh sách và biểu mẫu theo siêu dữ liệu trường ở backend; kết hợp với NewLife.Cube, chỉ cần thêm gói là có ngay trang quản trị hoàn chỉnh. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Gom đăng ký và khám phá dịch vụ, cấu hình, giám sát, phát hành và gateway của ứng dụng phân tán vào một nền tảng; ứng dụng chỉ cần thêm hai dòng mã, mỗi nút chỉ cần cài một agent là có thể kết nối vào. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Nền tảng lập lịch tác vụ phân tán và tính toán dữ liệu thời gian thực thuần .NET: chia tác vụ lớn thành các phân mảnh song song, tự động thử lại khi thất bại; phía nghiệp vụ chỉ cần viết một Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, giao diện & thị giác** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Thư viện AI mã nguồn mở cho .NET: dùng giao diện IChatClient thống nhất để kết nối 47 nhà cung cấp dịch vụ mô hình, cung cấp tính năng gọi hàm, MCP, đa phương thức và đa tác nhân. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Hệ thống hội thoại Web tiêu chuẩn mã nguồn mở và AI gateway dựa trên NewLife.AI: cung cấp hội thoại đa mô hình, kỹ năng và quản lý mức sử dụng; có thể triển khai độc lập hoặc nhúng vào ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Thư viện nền tảng hình ảnh .NET thuần managed: không cần thành phần đồ họa hệ thống vẫn mã hóa/giải mã đa định dạng, xử lý điểm ảnh và kết xuất 2D; hỗ trợ NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Khung giao diện đa nền tảng cho HMI công nghiệp, bảng giám sát và văn phòng trên nền công nghệ nội địa: cung cấp cây giao diện, bố cục, kiểu dáng và định tuyến đầu vào thuần managed; ưu tiên cầu nối native, tự vẽ làm phương án dự phòng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Thư viện hiểu thị giác cho .NET: biến điểm ảnh thành kết quả văn bản, mã vạch, đối tượng và khuôn mặt có thể tìm kiếm, phục vụ ra quyết định; có thể thay thế bộ máy nhận dạng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Thư viện học máy cho dữ liệu dạng bảng và dữ liệu luồng trên .NET: biến bảng nghiệp vụ thành mô hình có thể triển khai qua bốn bước lấy dữ liệu, huấn luyện, lưu và dự đoán; tái sử dụng kết quả huấn luyện bên ngoài qua ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Công nghiệp & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Thư viện chuẩn IoT: định nghĩa giao diện trình điều khiển, mô hình thiết bị (thing model) và khế ước truyền tải thống nhất, tách nền tảng IoT khỏi trình điều khiển phần cứng, đồng thời cung cấp các trình điều khiển phổ biến cho cổng nối tiếp, TCP, HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Thư viện giao thức Modbus cho hiện trường công nghiệp: đầy đủ cả phía master và slave, bao gồm 19 mã chức năng và truyền tải TCP/UDP/RTU/ASCII, hỗ trợ gom các địa chỉ liên tiếp để thu thập hàng loạt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Thư viện giao thức S7 của Siemens: truy cập thuần managed các dòng S7-200 đến S7-1500, hỗ trợ đọc/ghi vùng DB và vùng đầu vào/đầu ra, tích hợp sẵn trình mô phỏng PLC và có thể dùng làm trình điều khiển chuẩn IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Thư viện giao thức PLC Omron: dùng FINS/TCP, FINS/UDP và HostLink để bao quát các dòng dùng cổng mạng và cổng nối tiếp, đọc/ghi vùng nhớ và giám sát thiết bị mà không phụ thuộc bên thứ ba. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Thư viện truyền thông PLC Mitsubishi: dùng FxLinks qua cổng nối tiếp cùng khung Ethernet MC, SLMP để bao quát các dòng FX, Q, iQ-R; thuần managed và không phụ thuộc thư viện bản quyền thương mại. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Trình điều khiển truyền thông PLC Schneider: dựa trên Modbus TCP để phân tích các địa chỉ gốc như %MW, %M, %I, %QW; che giấu chi tiết giao thức bằng đọc/ghi theo nhãn và tự động chuyển đổi kiểu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Trình điều khiển giao thức OPC UA và OPC DA: hợp nhất hai loại máy chủ OPC thành giao diện đọc/ghi điểm IoT, trả kết quả kèm mã chất lượng và dấu thời gian, hướng tới điều khiển quá trình và thu thập dữ liệu sản xuất. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Ngăn xếp giao thức điều khiển tòa nhà BACnet/IP: triển khai thuần managed việc phát hiện thiết bị, đọc/ghi thuộc tính, đăng ký thay đổi COV và xử lý cảnh báo; có cả client và máy chủ, có thể dùng làm trình điều khiển cho nền tảng IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Ngăn xếp đầy đủ cho máy chủ mạng và máy chủ ứng dụng LoRaWAN: triển khai thuần C#, kết nối gateway Semtech và hoàn tất nhập mạng OTAA/ABP, lập lịch đường xuống Class A/C cùng lưu trữ dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Nền tảng IoT nhẹ và gateway biên: phía thiết bị (southbound) dùng trình điều khiển NewLife.IoT để thu thập dữ liệu, phía nền tảng (northbound) báo cáo và gửi lệnh điều khiển qua HTTP/MQTT; có thể dùng làm bộ khung khởi đầu cho nền tảng tùy chỉnh. | — |
| **Telematics xe cộ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Toàn bộ chuỗi định vị và giám sát phương tiện JT/T 808: bao gồm ba phiên bản giao thức 2011/2013/2019 và hơn 70 thân thông điệp, kèm gateway TCP, quản trị Web và dịch vụ tiêu thụ dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Giao thức kết nối nền tảng tiêu chuẩn ngành JT/T 809: cung cấp client và máy chủ cho các nền tảng giám sát vận tải cấp trên và cấp dưới, hỗ trợ mã hóa đường truyền, bao gồm thông điệp nghiệp vụ của ba phiên bản 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Giao thức video trên xe JT/T 1078: phân tích RTP và đóng gói lại thành FLV/fMP4, cung cấp kết nối TCP/UDP, phát trực tiếp qua HTTP/WebSocket và phát lại bản ghi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Thành phần miền** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Thư viện tài liệu văn phòng mã nguồn mở cho .NET: đọc/ghi thống nhất các định dạng như Excel, Word, PPT, PDF mà không phụ thuộc bên ngoài; cung cấp ảnh chụp cấu trúc và bản vá theo điểm neo cho AI biên tập. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Thư viện xử lý âm thanh đa nền tảng cho .NET: ưu tiên thuần managed trong mã hóa/giải mã, DSP, tiền xử lý giọng nói và đọc/ghi container; chuỗi tín hiệu có thể kết hợp tự do. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Thư viện video .NET hướng tới giám sát IoT và truyền phát đa phương tiện thời gian thực: dùng API cấp khung hình để tổ chức mã hóa/giải mã, container và đẩy luồng, bao quát các tình huống video như ONVIF, GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Dùng một bộ giao diện IMap để hợp nhất các dịch vụ địa lý như Baidu, AMap, Tencent và Tianditu; tích hợp sẵn chuyển đổi tọa độ và cơ chế circuit breaker cho nhiều Key, doanh nghiệp đổi nhà cung cấp mà không cần sửa mã. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Thư viện tra cứu vị trí IPv4 cho phía máy chủ: ngoại tuyến dùng tìm kiếm nhị phân bằng ánh xạ bộ nhớ để tránh nạp toàn bộ bảng, trực tuyến là tùy chọn kèm cache, tệp dữ liệu tự động cập nhật. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Thư viện ngày lễ Trung Quốc ngoại tuyến cho chấm công, xếp ca và tính phí: tích hợp sẵn lịch nghỉ lễ và làm bù các năm, có thể suy ra các năm tương lai, kèm âm lịch và 24 tiết khí. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Công cụ & sản phẩm** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Hộp công cụ ngoại tuyến đa nền tảng cho nhà phát triển và vận hành: tích hợp các khả năng thông dụng như sinh mã nguồn, gỡ lỗi mạng và thiết bị công nghiệp, mã hóa/giải mã, regex và xử lý văn bản. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Thư viện kiểm soát thứ tự thực thi kiểm thử xUnit: hỗ trợ chạy theo thứ tự mã nguồn hoặc chỉ định độ ưu tiên bằng thuộc tính TestOrder, giúp các ca kiểm thử có phụ thuộc thứ tự chạy đúng như mong đợi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host máy chủ proxy: một tiến trình đồng thời chạy chuyển tiếp cổng NAT, proxy HTTP thuận và ngược; có thể cài thành dịch vụ hệ thống, hỗ trợ cập nhật nóng cấu hình và NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Nền tảng Git tự lưu trữ sẵn sàng dùng ngay: hỗ trợ kho công khai, kho riêng tư và phân quyền hai cấp nhóm/cá nhân, tích hợp sẵn duyệt mã, xem Blame và kiểm toán thao tác. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Trình cài đặt .NET runtime khởi chạy được từ host phiên bản thấp: tự động chọn phiên bản LTS/STS theo hệ thống và cài đặt im lặng, bao quát Windows cũ và Linux. | — |

> Huy hiệu lấy gói NuGet chính của từng dự án; OPC hiển thị song song hai gói UA và DA, còn các gói theme, gói mở rộng và gói vệ tinh khác xem trên trang NuGet tương ứng. Các thành phần khác không có trong bảng (tiện ích Office, các trình điều khiển giao thức và skin, v.v.) xem tại [tổ chức NewLifeX](https://github.com/NewLifeX) và [newlifex.com](https://newlifex.com).

## Nhóm

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Thành lập năm 2002, nhóm NewLife đã dành hơn hai thập kỷ cho hệ sinh thái .NET, IoT và AI, dẫn dắt gần 100 dự án mã nguồn mở (bản đồ hệ sinh thái gồm 48 dự án trụ cột) và theo đuổi phương châm “học vấn không phân thứ bậc — tinh thông ắt được tôn trọng”.

Các dự án mã nguồn mở bao quát các ngành điện lực, logistics và chuyển phát nhanh, y tế và sức khỏe, điện tử ô tô, điều khiển công nghiệp, giáo dục, thương mại điện tử xuyên biên giới, quản trị doanh nghiệp, internet, dữ liệu lớn và công nghệ thông tin nội địa; nhóm cung cấp giải pháp tích hợp phần cứng và phần mềm cho các ngành này.

Các thành phần mã nguồn mở đã được tải <!--nuget-total:start-->6.97M<!--nuget-total:end--> lần từ NuGet (toàn hệ sinh thái, tính đến 2026-12).

Website: https://newlifex.com · Tổ chức mã nguồn mở: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Tài khoản WeChat chính thức: 智能大石头 (quét mã để theo dõi)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Giấy phép

Dự án này được cấp phép theo [MIT](https://github.com/NewLifeX/AntJob/blob/master/LICENSE) © 2002-2026 NewLife Team. Bạn có thể sử dụng, sửa đổi và phân phối lại một cách tự do.

> Nếu dự án này hữu ích với bạn, hãy Star, chia sẻ với nhóm của bạn hoặc gửi góp ý cải tiến qua Issue/PR.
