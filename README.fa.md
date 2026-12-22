# Easy_Learn

<div dir="rtl">

پلتفرم آموزش آنلاین (LMS) ساخته‌شده با **ASP.NET Core**، **Entity Framework Core** و **SQL Server**. راه‌حل با معماری سه‌لایه پیاده‌سازی شده است: لایه‌ی داده، یک REST API و یک رابط کاربری MVC با ظاهر فارسی و راست‌به‌چپ (RTL).

> 🇬🇧 The English version of this document is available in [README.md](README.md).

---

## امکانات

### فروشگاه و دانشجو
- کاتالوگ دوره‌ها با فیلتر، صفحه‌بندی، دسته‌بندی و پیش‌نیازها
- صفحه‌ی جزئیات دوره با تصویر کاور، سطح، مدت، قیمت / رایگان بودن و ویدئوها
- دیدگاه‌های دوره با پاسخ، لایک / دیس‌لایک و امکان دیدگاه خصوصی
- پرسش و پاسخ برای هر دوره
- علاقه‌مندی‌ها (لیست دلخواه) با دریافت یک‌باره (`GET /api/Favorite/Courses`) و افزودن سریع به سبد خرید
- سبد خرید، پرداخت و تاریخچه‌ی سفارش‌ها (یکپارچه در پوسته‌ی پنل کاربری)
- صندوق اعلان واقعی با وضعیت `IsRead`، فیلتر دسته‌بندی، خواندن تکی / خواندن همه / حذف تکی، نشانگر خوانده‌نشده در سایدبار و مسیر `/Notifications` (با ریدایرکت دائمی `/Noifications`)
- پنل کاربری **استودیوی یادگیری**: تاریخ جلالی (`PersianCalendar` / وقت تهران)، پالت دستور سریع `Ctrl+K`، حلقه‌ی پیشرفت یادگیری، جستجوی لحظه‌ای در دوره‌ها، جریان فعالیت یکپارچه با فیلتر، ویرایش واقعی پروفایل با آپلود ایمن آواتار (`PUT /api/User/Profile`)، تغییر رمز عبور با تأییدیه و نوار قدرت رمز، پرسش و پاسخ با دریافت موازی و تب‌های ARIA سازگار با RTL، مدیریت نظرات با لینک دوره، و رابط واکنش‌گرا در حالت روشن/تاریک (`320px–1440px`)

### مدرس
- درخواست مدرس شدن (تأیید توسط ادمین)
- داشبورد مدرس با آمار دوره‌ها، دانشجوها، درآمد و پرسش و پاسخ
- فضای کاری هر دوره: صفحه‌ی جزئیات با دانشجوها، ویدئوها و درآمد همان دوره
- صندوق پرسش‌ها: مشاهده و پاسخ به پرسش‌های دوره‌ها از داخل پنل
- صفحه‌های دیدگاه‌ها و فروش با صفحه‌بندی سروری
- ساخت و ویرایش دوره؛ ساخت، ویرایش و حذف ویدئوهای دوره

### مدیر (ناحیه‌ی `/Admin`)
- داشبورد با شاخص‌های کلیدی (کاربر، مدرس، دوره، ویدئو، دیدگاه، سفارش، درآمد، درخواست تدریس)، نمودار فروش ۷ روز اخیر و صف بررسی
- مدیریت دوره‌ها: فیلتر وضعیت، تایید، رد با دلیل، ویرایش و حذف
- مدیریت ویدئوها: تایید، ویرایش و حذف
- مدیریت کاربران: جستجو، فیلتر نقش، تخصیص نقش (`User`/`Teacher`/`Admin`)، قفل/بازکردن حساب، تایید ایمیل و حذف
- مدیریت سفارش‌ها با فیلتر کاربر/وضعیت/تاریخ، جزئیات سفارش و خروجی CSV
- مدیریت پرسش و پاسخ با صفحه‌ی جزئیات و حذف ایمن
- مدیریت دیدگاه‌ها (تایید/حذف)
- بررسی درخواست مدرس: تایید یا رد با دلیل
- ارسال اعلان همگانی به همه یا یک نقش
- مشاهده‌ی گزارش ممیزی با فیلتر و صفحه‌بندی؛ خروجی CSV

### حساب و امنیت
- ثبت‌نام با تأیید ایمیل، ورود، فراموشی / بازیابی رمز عبور
- نقش‌های ASP.NET Core Identity: `User`، `Admin`، `Teacher`
- توکن دسترسی JWT با refresh token چرخشی در API و احراز هویت کوکی در UI
- مجوزدهی مبتنی بر Policy با بررسی مالکیت منابع در endpointهای تغییردهنده و محافظت CSRF برای عملیات‌های حذفی POST (`Questions/Delete`، `Favorite/Remove` و `Cart/Delete`)
- محدودیت نرخ درخواست، فهرست مجاز CORS و هدرهای امنیتی
- پیام‌های خطای Identity به فارسی
- ثبت ممیزی عملیات مهم و لاگ استثناها

### موارد تکمیلی
- دیدگاه‌ها، پاسخ‌ها و سبد خرید بلادرنگ با SignalR
- سیستم طراحی ادیتوریال «Easy Notebook» (`tokens.css`، `ui-kit.css`، `user-dashboard.css`، `dark-mode.css`) با پالت سرمه‌ای جوهر، فیروزه‌ای ایرانی، زعفرانی و اناری، کامپوننت‌های مشترک، دارک‌مود و پشتیبانی از `prefers-reduced-motion`
- حالت تاریک، رابط کاربری واکنش‌گرا (Responsive) با فونت وزیر و Bootstrap RTL
- سئو: تگ‌های meta و Open Graph، آدرس canonical، JSON-LD و `sitemap.xml` پویا
- لاگ ساختاریافته با Serilog (کنسول + فایل‌های چرخشی)

---

## معماری

```
مرورگر
  │
  ├─ Easy_Learn.UI  (ASP.NET Core MVC، احراز هویت کوکی، Hubهای SignalR)
  │        │  HttpClient تایپ‌شده‌ی ساخته‌شده با NSwag (JWT Bearer)
  │        ▼
  ├─ Easy_learn.WebApi  (کنترلرها، Middleware، ریشه‌ی ترکیب)
  │        │
  │        ▼
  ├─ Easy_Learn.Infrastructure  (DbContext، ریپازیتوری‌ها، مهاجرت‌های EF Core)
  │        │
  │        ▼
  └─ Easy_Learn.Application → Easy_Learn.Domain  (DTOها، قراردادها، موجودیت‌ها)
           │
           ▼
        SQL Server
```

| پروژه | نقش |
|---|---|
| `Easy_Learn.Domain` | موجودیت‌ها و Enumها |
| `Easy_Learn.Application` | DTOها، اعتبارسنج‌ها، قراردادها، پروفایل AutoMapper، سیاست‌های دسترسی |
| `Easy_Learn.Infrastructure` | `Easy_LearnDbContext`، تنظیمات موجودیت‌ها، ریپازیتوری‌ها، `UnitOfWork`، مهاجرت‌ها، ابزارهای JWT/ایمیل |
| `Easy_learn.WebApi` | REST API: کنترلرها، Middleware، فیلترها، `Program.cs` (ریشه‌ی ترکیب) |
| `Easy_Learn.UI` | رابط کاربری MVC: کنترلرها، Viewهای Razor، ViewModelها، کلاینت تایپ‌شده‌ی API، Hubها |
| `PersianTranslation` | `IdentityErrorDescriber` فارسی برای پیام‌های Identity |

تنها API با پایگاه داده ارتباط دارد. UI هرگز به SQL Server دسترسی ندارد و از طریق کلاینت تولیدشده توسط NSwag با API کار می‌کند.

---

## تکنولوژی‌ها

| حوزه | تکنولوژی |
|---|---|
| Runtime | .NET 10 (`net10.0`) |
| وب | ASP.NET Core MVC + کنترلرهای Web API |
| داده | Entity Framework Core 10، SQL Server |
| Identity | ASP.NET Core Identity (`UserEntity : IdentityUser`) |
| احراز هویت | JWT Bearer با refresh token چرخشی (API) · احراز هویت کوکی (UI) |
| مپینگ | AutoMapper 16 |
| اعتبارسنجی | FluentValidation 12 (اعتبارسنج DTOها) |
| تست | xUnit، FluentAssertions، `WebApplicationFactory`، SQLite (یکپارچه) |
| CI | GitHub Actions: build، test، format، coverage gate، vulnerability scan |
| بلادرنگ | SignalR (`CommentHub`، `AnswersHub`، `CartHub`) |
| مستندات API | Swagger / Swashbuckle |
| کلاینت API | NSwag (`easylearn.nswag` → `Services/Base/ServiceClient.cs`) |
| لاگ‌گیری | Serilog (کنسول + فایل چرخشی) |
| ایمیل | MailKit SMTP |
| دارایی‌های فرانت‌اند | Bootstrap 5 RTL، فونت وزیر، CKEditor 5، SignalR JS با LibMan |

---

## ساختار مخزن

```
Easy_Learn/
├── Easy_Learn.Domain/
│   ├── Entities/                  # موجودیت‌های دامنه
│   └── Enums/                     # Enumهای وضعیت، نام نقش‌ها
├── Easy_Learn.Application/
│   ├── Authorization/Policies/    # سیاست‌های دسترسی
│   ├── Common/                    # انواع مشترک (صفحه‌بندی، پاسخ، توکن)
│   ├── Contracts/                 # اینترفیس ریپازیتوری، کوئری و سرویس
│   ├── DTOs/                      # DTOهای ورودی/خروجی + FluentValidation
│   ├── Mapping Profile/           # پروفایل AutoMapper
│   └── Services/                  # سرویس‌های اپلیکیشن (use caseها)
├── Easy_Learn.Infrastructure/
│   ├── Migrations/                # مهاجرت‌های EF Core
│   ├── Persistence/               # DbContext، تنظیمات موجودیت‌ها، Seeder
│   ├── Repositories/              # پیاده‌سازی ریپازیتوری‌ها + UnitOfWork
│   └── Services/                  # JWT token factory، ارسال ایمیل، Audit
├── Easy_learn.WebApi/
│   ├── Controllers/               # کنترلرهای API
│   ├── Filters/                   # فیلتر اکشن سراسری FluentValidation
│   ├── Middleware/                # هندلر استثناها
│   ├── RateLimiting/              # سیاست‌های محدودیت نرخ
│   ├── Services/                  # ابزارهای صرفاً HTTP (CurrentUser، ResponseMapping)
│   └── Program.cs                 # DI، Identity، JWT، Swagger، CORS، Serilog
├── Easy_Learn.UI/
│   ├── Areas/Admin/               # ناحیه‌ی مدیریت (کنترلر + View)
│   ├── Controllers/               # کنترلرهای عمومی، دانشجو و مدرس
│   ├── Hubs/                      # Hubهای SignalR
│   ├── Middleware/                # UiErrorReportingMiddleware
│   ├── Services/Base/             # کلاینت NSwag + ابزارهای کمکی
│   ├── ViewModels/                # ViewModel هر قابلیت
│   ├── Views/                     # Viewهای Razor (فروشگاه، کاربر، مدرس و مدیریت)
│   ├── wwwroot/                   # CSS، JS، فونت، تصاویر
│   └── Program.cs                 # احراز هویت کوکی، HttpClient، Hubها، sitemap
├── PersianTranslation/
│   └── PersianIdentityErrorDescriber.cs
├── tests/
│   ├── Easy_Learn.WebApi.Tests/    # تست‌های یکپارچه و واحد API
│   └── Easy_Learn.UI.Tests/        # تست‌های کنترلر/View رابط کاربری
├── docs/                          # baseline معماری + مستندات برنامه
├── scripts/check-coverage.sh       # گیت پوشش در CI
├── .github/workflows/ci.yml        # build، test، format، coverage، vulnerability scan
├── .editorconfig                  # تنظیمات analyzer و سبک کد
├── Directory.Build.props
├── Directory.Packages.props       # نسخه‌های متمرکز پکیج‌ها
├── easylearn.nswag                # تنظیمات تولید کلاینت NSwag
├── dotnet-tools.json              # ابزار محلی dotnet-ef
└── Easy_Learn.sln
```

---

## مدل دامنه (سطح بالا)

| موجودیت | کاربرد |
|---|---|
| `UserEntity` | کاربر Identity + فیلدهای پروفایل (نام کامل، سن، آواتار، پروفایل مدرس، ثبت‌نام‌ها، سفارش‌ها…) |
| `TeacherEntity` | پروفایل مدرس متصل یک‌به‌یک به کاربر؛ مالک دوره‌ها |
| `CourseEntity` | دوره: توضیحات، قیمت، سطح، وضعیت، تصویر، مدت، وضعیت رایگان/تأیید، دسته‌بندی، مدرس |
| `CategoryEntity` | دسته‌بندی دوره‌ها |
| `VideoEntity` | ویدئوهای دوره (آدرس، عنوان، وضعیت تأیید) |
| `PrerequisiteEntity` | پیش‌نیازهای دوره |
| `CourseEntityUserEntity` | ثبت‌نام (چند‌به‌چند کاربر ↔ دوره) |
| `CommentEntity`، `CommentReplyEntity`، `CommentReactionEntity` | دیدگاه، پاسخ، لایک/دیس‌لایک |
| `QuestionCourseEntity`، `AnswerQuestionEntity` | پرسش و پاسخ دوره |
| `FavoriteEntity` | علاقه‌مندی‌ها (کلید ترکیبی) |
| `OrderEntity`، `OrderDetailEntity` | سبد/سفارش و اقلام آن |
| `NotificationEntity` | اعلان هر کاربر همراه با وضعیت `IsRead` |
| `RequestForTeacherEntity` | درخواست مدرس شدن |
| `AuditLogEntity` | گزارش ممیزی (عملیات، خطاها، IP، جزئیات) |

تمام کلیدهای خارجی از `DeleteBehavior.NoAction` استفاده می‌کنند.

---

## احراز هویت و مجوزدهی

1. UI اطلاعات ورود را به `POST /api/Authentication/Login` می‌فرستد.
2. API آن را با ASP.NET Core Identity بررسی کرده و یک JWT برمی‌گرداند.
3. UI Claimهای توکن را می‌خواند و کاربر را با یک کوکی وارد می‌کند (خود JWT خام در Claim `NameIdentifier` نگه داشته می‌شود).
4. برای فراخوانی API، UI هدر `Authorization: Bearer <jwt>` را روی `HttpClient` کلاینت تایپ‌شده تنظیم می‌کند.

بررسی نقش‌ها در هر دو لایه اعمال می‌شود:
- کنترلرهای API از `[Authorize(Roles = "Admin" | "Teacher" | "User")]` استفاده می‌کنند
- کنترلرهای UI از `[Authorize]` و ناحیه‌ی مدیریت از نقش `Admin` و کنترلر مدرس از نقش `Teacher` استفاده می‌کنند

نقش‌ها و یک حساب seed‌شده در `Easy_LearnDbContext.OnModelCreating` تعریف شده‌اند. **اطلاعات ورود حساب seed‌شده را قبل از هر استقرار واقعی تغییر دهید.**

---

## قواعد API

- آدرس پایه (محیط توسعه): `https://localhost:7297` · رابط Swagger در `/swagger`
- کنترلرها زیر مسیر `/api/<Controller>` در دسترس هستند
- عملیات تغییردهنده یک پاسخ `Response` برمی‌گردانند:

```json
{
  "successFul": true,
  "message": "…",
  "errors": null,
  "data": "…"
}
```

- endpointهای صفحه‌بندی‌شده `PagedDto<T>` برمی‌گردانند (`items`، `page`، `pageSize`، `totalCount`، `totalPages`، `hasPrevious`، `hasNext`)
- DTOها با FluentValidation از طریق یک فیلتر اکشن سراسری اعتبارسنجی می‌شوند
- endpointهای محافظت‌شده به توکن JWT نیاز دارند

کنترلرهای اصلی: `Authentication`، `User`، `UserManagement`، `Admin`، `Course`، `Category`، `Video`، `Comment`، `QuestionCourse`، `AnswerQuestion`، `Favorite`، `Order`، `OrderDetail`، `Notification`، `Teacher`، `Audit`.

---

## قابلیت‌های بلادرنگ

Hubهای SignalR در UI میزبانی می‌شوند:

| Hub | مسیر | کاربرد |
|---|---|---|
| `CommentHub` | `/commentHub` | ایجاد/ویرایش/حذف دیدگاه، پاسخ و واکنش |
| `AnswersHub` | `/answersHub` | ایجاد/حذف پاسخ |
| `CartHub` | `/cartHub` | افزودن دوره به سبد خرید |

متدهای Hub توکن JWT را دریافت می‌کنند و به‌جای کاربر API را فراخوانی می‌کنند.

---

## لاگ‌گیری و ممیزی

- **Serilog** در کنسول و فایل‌های چرخشی می‌نویسد (`Logs/api-log-*.txt`، `Logs/ui-log-*.txt`).
- `AuditExceptionHandler` (API) استثناهای مدیریت‌نشده را در گزارش ممیزی ثبت می‌کند.
- `UiErrorReportingMiddleware` (UI) خطاهای مدیریت‌نشده‌ی UI را به API گزارش داده و صفحه‌ی خطا را نمایش می‌دهد.
- `AuditService` عملیات کاربران و خطاها را در `AuditLogs` ذخیره می‌کند که در ناحیه‌ی مدیریت قابل مشاهده است.

---

## راه‌اندازی

### پیش‌نیازها
- [.NET SDK 10](https://dotnet.microsoft.com/)
- SQL Server (Express، Developer یا LocalDB)
- اختیاری: یک حساب SMTP برای تأیید ایمیل و بازیابی رمز

### ۱. دریافت و بازیابی
```bash
git clone https://github.com/abolfazlmo006/Easy_Learn.git
cd Easy_Learn
dotnet tool restore
dotnet restore
```

### ۲. تنظیم API

مقادیر حساس هرگز commit نمی‌شوند. در توسعه در user-secrets
([مستندات](https://learn.microsoft.com/aspnet/core/security/app-secrets)) و در محیط واقعی در متغیرهای محیطی یا secret store قرار می‌گیرند. فایل `Easy_learn.WebApi/appsettings.example.json` همه‌ی کلیدها را با مقدار نمونه نشان می‌دهد.

```bash
# UserSecretsId از قبل در Easy_learn.WebApi.csproj تنظیم شده است
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=Easy_Learn;Trusted_Connection=True;TrustServerCertificate=True;" --project Easy_learn.WebApi
dotnet user-secrets set "JWT:Secret" "<یک کلید تصادفی طولانی>" --project Easy_learn.WebApi
dotnet user-secrets set "JWT:ValidIssuer" "https://localhost:7297" --project Easy_learn.WebApi
dotnet user-secrets set "JWT:ValidAudience" "https://localhost:7297" --project Easy_learn.WebApi

# اختیاری: SMTP برای تأیید ایمیل و بازیابی رمز
dotnet user-secrets set "EmailSetting:Host" "<smtp-host>" --project Easy_learn.WebApi
dotnet user-secrets set "EmailSetting:Port" "587" --project Easy_learn.WebApi
dotnet user-secrets set "EmailSetting:Email" "<smtp-user>" --project Easy_learn.WebApi
dotnet user-secrets set "EmailSetting:Email_Complete" "<sender@example.com>" --project Easy_learn.WebApi
dotnet user-secrets set "EmailSetting:Password" "<smtp-password>" --project Easy_learn.WebApi
```

API هنگام شروع تنظیمات را بررسی می‌کند: اگر `ConnectionStrings:DefaultConnection`، `JWT:Secret`، `JWT:ValidIssuer` یا `JWT:ValidAudience` نبود با پیام واضح متوقف می‌شود و اگر `EmailSetting` فقط بخشی‌اش تنظیم شده باشد هم خطا می‌دهد.

در محیط واقعی همان کلیدها را به‌صورت متغیر محیطی بدهید (`:` به `__` تبدیل می‌شود):
`ConnectionStrings__DefaultConnection`، `JWT__Secret`، `JWT__ValidIssuer`، `JWT__ValidAudience`،
`EmailSetting__Host`، `EmailSetting__Port`، `EmailSetting__Email`، `EmailSetting__Email_Complete`،
`EmailSetting__Password` و `SeedData__AdminPassword`.

CORS فقط مبدأهای UI را که در `Cors:AllowedOrigins` (یک آرایه‌ی رشته) آمده‌اند می‌پذیرد. در توسعه به‌صورت پیش‌فرض
از مبدأهای `launchSettings.json` مربوط به UI (`https://localhost:7224` و `http://localhost:5126`) استفاده می‌شود؛
خارج از توسعه این فهرست الزامی است، مثلاً `Cors__AllowedOrigins__0=https://ui.example.com`
(و `Cors__AllowedOrigins__1` و … برای مبدأهای بیشتر).

محدودیت نرخ درخواست برای کاربران احراز هویت‌شده بر اساس شناسه‌ی کاربر و برای درخواست‌های ناشناس
(از جمله `/api/Authentication/*`) بر اساس IP کلاینت اعمال می‌شود؛ IPv6 به پیشوند /64 کاهش می‌یابد تا یک
کلاینت نتواند به‌ازای هر آدرس یک partition بسازد. مسیرهای `/api/Authentication/*` یک پنجره‌ی ثابت
سخت‌گیرانه دارند (`RateLimiting:Auth:PermitLimit` درخواست در هر `RateLimiting:Auth:WindowSeconds`؛ پیش‌فرض
۳۰ در دقیقه) و بقیه‌ی endpointها در یک سبد توکن مشترک‌اند (`RateLimiting:General:*`: ۶۰ توکن انفجاری که
به‌صورت پیش‌فرض دقیقه‌ای ۳۰ تا پر می‌شود). حد احراز هویت عمداً بازتر است: سرور UI به‌جای همه‌ی کاربران
API را صدا می‌زند و این درخواست‌ها فعلاً یک partition مبتنی بر IP مشترک دارند، پس مقدار کم کل سایت را
محدود می‌کرد. جداسازی واقعی هر کلاینت نیازمند `ForwardedHeaders` با فهرست proxy مورد اعتماد است که
کورکورانه فعال نمی‌شود. درخواست بیش از حد `429 Too Many Requests` می‌گیرد. وضعیت limiter در حافظه است، پس
هر نمونه‌ی API سهم خودش را اعمال می‌کند؛ اگر محدودیت سراسری بین نمونه‌ها لازم است از limiter توزیع‌شده
(مثلاً Redis) استفاده کنید. partitionها هنوز حذف نمی‌شوند؛ اگر تعداد کلیدها مهم شد، کش با اندازه‌ی محدود
یک بهبود آینده است.

### ۳. تنظیم UI
`BaseAddress` محرمانه نیست و در `Easy_Learn.UI/appsettings.Development.json` می‌ماند:

```json
{
  "BaseAddress": "https://localhost:7297"
}
```

مقدار `BaseAddress` باید با آدرس API یکسان باشد. رمز SMTP مربوط به UI (اگر خود UI ایمیل می‌فرستد) هم در user-secrets قرار می‌گیرد:

```bash
dotnet user-secrets set "EmailSetting:Password" "<smtp-password>" --project Easy_Learn.UI
```

### ۴. ساخت / به‌روزرسانی پایگاه داده
مهاجرت‌ها در `Easy_Learn.Infrastructure` قرار دارند و پروژه‌ی API به‌عنوان Startup Project استفاده می‌شود:

```bash
dotnet ef database update --project Easy_Learn.Infrastructure --startup-project Easy_learn.WebApi
```

### ۵. اجرای هر دو پروژه
```bash
# ترمینال ۱ – API
dotnet run --project Easy_learn.WebApi

# ترمینال ۲ – UI
dotnet run --project Easy_Learn.UI
```

| پروژه | HTTPS | HTTP |
|---|---|---|
| `Easy_learn.WebApi` | `https://localhost:7297` | `http://localhost:5144` |
| `Easy_Learn.UI` | `https://localhost:7224` | `http://localhost:5126` |

(پورت‌های بالا از `launchSettings.json` هر پروژه گرفته شده‌اند.)

---

## مرجع تنظیمات

| کلید | پروژه | معنا |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | API | رشته‌ی اتصال SQL Server |
| `JWT:Secret` | API | کلید امضای متقارن |
| `JWT:ValidIssuer` / `JWT:ValidAudience` | API | اعتبارسنجی issuer/audience توکن |
| `Cors:AllowedOrigins` | API | مبدأهای UI که اجازه‌ی فراخوانی API از مرورگر را دارند (خارج از توسعه الزامی است) |
| `RateLimiting:Auth:*` / `RateLimiting:General:*` | API | محدودیت نرخ: پنجره‌ی سخت‌گیرانه برای احراز هویت و سبد توکن برای بقیه (بر اساس شناسه‌ی کاربر یا IP برای ناشناس‌ها) |
| `EmailSetting:Host` / `Port` / `Email` / `Email_Complete` / `Password` | API و UI | تنظیمات SMTP |
| `BaseAddress` | UI | آدرس پایه‌ی API برای کلاینت تایپ‌شده |
| `Serilog:*` | API و UI | سطح لاگ، مقصد و مسیر فایل‌ها |

> مقادیر حساس هرگز نباید در `appsettings*.json` باشند. در توسعه از user-secrets و در محیط واقعی از متغیرهای محیطی
> (`ConnectionStrings__DefaultConnection`، `JWT__Secret`، `EmailSetting__Password`، …) یا secret store استفاده کنید.
> فایل `appsettings.example.json` در هر پروژه کلیدهای مورد انتظار را با مقدار نمونه نشان می‌دهد.
>
> **هر اعتبارنامه‌ای که قبلاً commit شده باید تغییر کند.** تاریخچه‌ی Git هنوز رمز SQL، کلید امضای JWT و رمز SMTP قدیمی را دارد؛
> حذف آن‌ها از فایل‌های فعلی آن‌ها را باطل نمی‌کند: رمز پایگاه‌داده، رمز SMTP و `JWT:Secret` (که همه‌ی توکن‌های صادرشده را باطل می‌کند) را عوض کنید.

---

## تولید مجدد کلاینت API

کلاینت تایپ‌شده‌ی UI (`Easy_Learn.UI/Services/Base/ServiceClient.cs` و `IClient.cs`) با NSwag از روی مستند Swagger مربوط به API ساخته می‌شود. فایل `easylearn.nswag` مستند زنده‌ی `https://localhost:7297/swagger/v1/swagger.json` را می‌خواند (اول API را اجرا کنید) و خروجی را در `Easy_Learn.UI/Services/Base/ServiceClient.cs` می‌نویسد.

ابزار CLI مربوط به NSwag در `dotnet-tools.json` پین نشده است (در این محیط به‌صورت آفلاین در دسترس نیست)؛ یک‌بار نصبش کنید:

```bash
dotnet tool install --global NSwag.ConsoleCore
```

سپس از ریشه‌ی مخزن و در حالی که API در حال اجراست:

```bash
nswag run easylearn.nswag
```

مقدار `runtime` برابر `Net80` است (جدیدترین مقدار پشتیبانی‌شده توسط NSwag) و کد تولیدشده در پروژه‌ی `net10.0` مربوط به UI کامپایل می‌شود.

> **هشدار:** تولید مجدد، فایل `ServiceClient.cs` را کامل بازنویسی می‌کند. فایل فعلی تغییرات دستی دارد
> (مثلاً امضای اصلاح‌شده‌ی `GetByUser2Async`) و آن‌ها از بین می‌روند. بعد از اجرا `git diff` را بررسی کنید
> و هر چیزی که لازم است را دوباره اعمال کنید - فایل تولیدشده را هرگز بدون بررسی commit نکنید.

---

## مدل استقرار

- **فرض تک‌نمونه‌ای است.** UI نشست‌ها و توکن‌ها را در حافظه‌ی فرایند نگه می‌دارد و rate limiter و کش‌های API هم در حافظه‌اند. هیچ‌چیز بین نمونه‌ها مشترک نیست؛ اجرای بیش از یک نمونه‌ی UI یا API به sticky session و کش/rate limiter مشترک نیاز دارد که پیاده‌سازی نشده است.
- **مهاجرت‌ها خارج از برنامه اعمال می‌شوند.** برنامه در زمان شروع، پایگاه‌داده را migrate نمی‌کند. مهاجرت‌های SQL Server از `Easy_Learn.Infrastructure` را به‌عنوان بخشی از استقرار (یا دستی) قبل از انتشار نسخه‌ی جدید اعمال کنید.
- **مقادیر حساس از محیط می‌آیند.** رشته‌ی اتصال، کلید امضای JWT، رمز SMTP و اطلاعات seed از طریق متغیرهای محیطی (`ConnectionStrings__DefaultConnection`، `JWT__Secret`، `EmailSetting__Password`، …) یا secret store تأمین می‌شوند - هرگز در `appsettings*.json` commit نشوند.

---

## نکات و محدودیت‌ها

- تست‌های خودکار در `tests/` (xUnit) قرار دارند: ۲۳۸ تست یکپارچه‌ی API و ۱۰۸ تست UI. اجرا با `dotnet test Easy_Learn.sln`.
- سیاست CORS در API فقط مبدأهای `Cors:AllowedOrigins` را می‌پذیرد (در توسعه پیش‌فرض همان مبدأهای محلی UI است) و فقط متدها/هدرهایی را که UI استفاده می‌کند مجاز می‌کند.
- محدودیت نرخ در حافظه و برای هر نمونه‌ی API جداست؛ بین نمونه‌ها مشترک نیست و کش partition آن هنوز حذف (eviction) ندارد (بخش راه‌اندازی را ببینید).
- مهاجرت‌ها در `Easy_Learn.Infrastructure` قرار دارند (۱۳ مهاجرت تاکنون، از `Initial` تا `AddUserAvatarAndNotificationReadState`)؛ پس از تغییر مدل، مهاجرت جدید را همان‌جا بسازید.
- `Directory.Build.props` مقدار `AllowMissingPrunePackageData` را برای دور زدن مشکل داده‌ی pruning در SDK 10 تنظیم می‌کند.
- README قبلی به ASP.NET Core 7 اشاره می‌کرد؛ در حالی که راه‌حل اکنون **.NET 10** را هدف می‌گیرد.

---

## توسعه‌دهنده

**ابوالفضل محمدی** · [GitHub](https://github.com/abolfazlmo006)

</div>
