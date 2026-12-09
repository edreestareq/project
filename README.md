# 🚗 منصة كراجك (KARAJAK AI) - AI-Powered Car Commerce Platform (Microservices Architecture)
## مشروع تخرج جامعة الشرق الأوسط (MEU) - كلية تكنولوجيا المعلومات
**إعداد الطلاب:** نارت خماش & إدريس السلاج  
**إشراف:** د. سامر حنا

---

## 📌 نبذة عن المشروع
منصة ويب متكاملة وتفاعلية لبيع وشراء السيارات الحديثة والفاخرة مدعومة بالذكاء الاصطناعي (**Google Gemini API**)، مبنية وفق معمارية **Microservices + API Gateway (Ocelot)** مع تقسيم كل خدمة إلى **4 طبقات نظيفة (4-Layer Clean Architecture: `API` / `BL` / `DAL` / `Domain`)** وقواعد بيانات مستقلة على **Microsoft SQL Server**.

تتيح المنصة تجربة متكاملة لثلاثة أدوار رئيسية (**المشتري / Buyer**، **البائع / Seller**، و**مدير النظام / Administrator**) مع عزل كامل للصلاحيات، البحث الذكي باللغة الطبيعية، التوصيات والتسعير الذكي، الحجز والدفع الإلكتروني، المحادثات المباشرة، الإشعارات، والتحقق الثنائي الحقيقي عبر البريد الإلكتروني (2FA OTP).

---

## 🏗️ معمارية النظام (Microservices & 4-Layer Architecture)
يضم الحل البرمجي **`Gateway API.slnx`** إجمالي **25 مشروعاً (`.csproj`)**:

| المكوّن / الخدمة | المنفذ (Port) | قاعدة بيانات SQL Server | الطبقات والمشاريع | المسؤوليات الرئيسية |
| :--- | :---: | :--- | :--- | :--- |
| **Gateway API** | `5112` | — | `Gateway API` | بوابة **Ocelot API Gateway** لتوجيه جميع طلبات `/api/*`، واستضافة واجهة المستخدم (`wwwroot/`)، وتشغيل الخدمات المصغّرة تلقائياً |
| **Car Service** | `7001` | `Karajak_CarDb` | `.API`, `.BL`, `.DAL`, `.Domain` | إدارة إعلانات السيارات، رفع الصور، الحجوزات، الفواتير، التقييمات، البلاغات، واعتماد الإعلانات إدارياً |
| **Payment Service** | `7002` | `Karajak_PaymentDb` | `.API`, `.BL`, `.DAL`, `.Domain` | بوابة الدفع الإلكتروني (`Checkout`)، سجل الحركات المالية، وتصدير التقارير المالية (`CSV`) |
| **Message Service** | `7003` | `Karajak_MessageDb` | `.API`, `.BL`, `.DAL`, `.Domain` | مركز المحادثات الفورية بين المشتري والبائع مع ربط سياق السيارة |
| **Notification Service** | `7004` | `Karajak_NotificationDb` | `.API`, `.BL`, `.DAL`, `.Domain` | إدارة الإشعارات الفورية عبر جميع الخدمات وتحديث حالة القراءة |
| **Analysis Service** | `7005` | `Karajak_AnalysisDb` | `.API`, `.BL`, `.DAL`, `.Domain` | محرك الذكاء الاصطناعي (**Google Gemini AI**): البحث باللغة الطبيعية، التوصيات، تحليل الأسعار، والمساعد الذكي |
| **Auth Service** | `7006` | `Karajak_AuthDb` | `.API`, `.BL`, `.DAL`, `.Domain` | التسجيل، تسجيل الدخول (`JWT`)، تسجيل الدخول عبر **Google OAuth**، التحقق الثنائي للأدمن (`SMTP 2FA OTP`)، وإدارة المستخدمين وإعدادات المنصة |

---

## 🛠️ التقنيات المستخدمة (Technology Stack)
- **Backend & Microservices:** ASP.NET Core Web API (`.NET 10`) + **Ocelot API Gateway**
- **Architecture:** 4-Layer Architecture (`API`, `BL`, `DAL`, `Domain`) لكل خدمة مصغّرة + Database-per-Service
- **Database:** **Microsoft SQL Server** (`(localdb)\mssqllocaldb` افتراضياً) مع Entity Framework Core (`UseSqlServer`)
- **AI Integration:** Google Gemini API
- **Authentication & Security:** JWT Bearer Authentication، Google Sign-In (`ClientId`)، ورمز تحقق ثنائي عشوائي من 6 أرقام عبر البريد (`SMTP 2FA`)
- **Frontend:** 22 شاشة متكاملة بملفات HTML5 و CSS3 و JavaScript مفصولة بالكامل داخل `Gateway API/wwwroot/` مع دعم العربية والإنجليزية والوضع الليلي/الفاتح

---

## ⚡ كيفية تشغيل المشروع كاملًا بأمر واحد
تم تزويد **`Gateway API`** بخدمة تشغيل تلقائية (`MicroservicesOrchestratorService`) تقوم بتشغيل جميع الخدمات المصغّرة الستة (`7001..7006`) وإنشاء قواعد بيانات **SQL Server** الستة تلقائياً عند تشغيل البوابة:

### الطريقة الأولى: عبر سكربت التشغيل المباشر
```powershell
.\run-all.ps1
```
*(أو بالضغط المزدوج على ملف `run-all.bat`)*

### الطريقة الثانية: عبر CLI أو Visual Studio
```powershell
dotnet run --project "Gateway API"
```
ثم افتح المتصفح على الرابط:
- **`http://localhost:5112`**

---

## 🔐 إعدادات البريد الإلكتروني (SMTP) وتسجيل الدخول عبر Google (اختياري للتطوير المحلي)
لحماية بياناتك السرية من الرفع على GitHub، ضع إعداداتك المحلية داخل ملف `Gateway API/appsettings.Development.json` (هذا الملف مستثنى تلقائياً في `.gitignore`، وتقوم البوابة بتمريره تلقائياً للخدمات المصغّرة):

```json
{
  "Google": {
    "ClientId": "YOUR_GOOGLE_CLIENT_ID.apps.googleusercontent.com"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "SenderEmail": "your-email@gmail.com",
    "SenderName": "KARAJAK AI Security",
    "Password": "xxxx xxxx xxxx xxxx"
  },
  "Gemini": {
    "ApiKey": "YOUR_GEMINI_API_KEY"
  }
}
```
> **ملاحظة:** في حال عدم ضبط `Smtp` محلياً، يظهر رمز التحقق الثنائي للأدمن (`6-digit OTP`) مباشرة في نافذة الـ Terminal الخاصة بـ `Gateway API` لتسهيل الفحص والتجربة.

---

## 👤 الحسابات الأساسية المجهّزة للتجربة
تُنشأ قواعد البيانات نظيفة تماماً بدون أي إعلانات أو حجوزات وهمية، مع الحسابات الأساسية الثلاثة فقط:
- **مدير النظام (Admin):** `admin@karajak.ai` | كلمة المرور: `Admin123!` *(يتطلب رمز 2FA OTP)*
- **البائع (Seller):** `seller@karajak.ai` | كلمة المرور: `Seller123!`
- **المشتري (Buyer):** `buyer@karajak.ai` | كلمة المرور: `Buyer123!`
