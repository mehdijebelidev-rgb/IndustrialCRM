# IndustrialCRM

پروژه با .NET 10 اجرا می‌شود. در شروع برنامه، migrationهای EF Core روی SQLite اعمال می‌شوند. مسیر پیش‌فرض فایل `industrialcrm.db` در ریشهٔ محتوای Web است. برای مسیر دیگری از `ConnectionStrings__Crm` استفاده کنید، مثلاً `Data Source=D:\CRMData\industrialcrm.db`. در استقرار مسیر را روی فضای ماندگار و قابل‌نوشتن سرویس تنظیم کنید.

## اجرا در ویندوز

برای اجرای اول با داده و حساب‌های آزمایشی، در Windows PowerShell یا Command Prompt اجرا کنید.

```powershell
.\scripts\seed-demo.bat
.\scripts\run-local.bat
```

قبل از Seed، اجرای قبلی سایت را متوقف کنید. اسکریپت Seed یک دیتابیس آزمایشی تازه می‌سازد و پس از موفقیت، نام کاربری و رمزهای ۱۰ کاراکتری را نشان می‌دهد. برای ورود به [پنل مدیریت](http://localhost:5006/Admin) از `local-admin` و آخرین رمز نمایش‌داده‌شده استفاده کنید. برای ساخت و اجرای یک‌مرحله‌ای می‌توانید `.\scripts\run-local.bat -SeedDemo` را اجرا کنید.

در محیط Development، اجرای پروژه از Visual Studio، دستور `dotnet run` و هر دو اسکریپت اجرا، مسیر آخرین دیتابیس آزمایشی را از `scripts/.last-demo-db` می‌خوانند. این فایل فقط مسیر دیتابیس را نگه می‌دارد. نام فایل دیتابیس آزمایشی در خروجی برنامه ثبت می‌شود. برای اجرای مجدد با همان حساب‌ها فقط سایت را اجرا کنید. هر بار Seed از طریق اسکریپت‌ها دیتابیس تازه‌ای می‌سازد و فایل قبلی را نگه می‌دارد.

برای برگشت به دیتابیس پیش‌فرض، سایت را متوقف و فایل `scripts/.last-demo-db` را تغییر نام دهید. تنظیم صریح `ConnectionStrings__Crm` بر مسیر آزمایشی اولویت دارد و برای ساخت دموی تازه باید این تنظیم را بردارید. محیط Production از مسیر آزمایشی استفاده نمی‌کند.

## اجرا و بیلد با اسکریپت

در ریشهٔ مخزن، در PowerShell 7 اجرا کنید.

```powershell
.\scripts\run-local.ps1 -SeedDemo
.\scripts\build.ps1
```

برای اجرای بعدی از `.\scripts\run-local.ps1` استفاده کنید. نشانی محلی [سامانه](http://localhost:5006) است. در حالت `-SeedDemo`، اسکریپت رمز مدیر و رمز مشتریان آزمایشی را جداگانه و با ورودی پوشیده می‌پرسد. نام مدیر پیش‌فرض `local-admin` است و با `-AdminUsername` قابل تنظیم است.

## اجرای آزمایشی با دستور مستقیم PowerShell

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Seed__Demo = 'true'
$env:Seed__AdminUsername = 'local-admin'
$env:Seed__AdminPassword = Read-Host 'رمز مدیر آزمایشی' -MaskInput
$env:Seed__DemoPassword = Read-Host 'رمز مشتریان آزمایشی' -MaskInput
dotnet run --project IndustrialCRM.Web
```

با فعال کردن Seed آزمایشی، دسته‌ها و محصولات نمونه درج می‌شوند. با تعیین رمز آزمایشی، حساب‌های `demo-customer` و `demo-company` با نقش مشتری ساخته می‌شوند. رمزها باید قواعد پیش‌فرض Identity را داشته باشند. از مسیر `/Login` وارد شوید و با حساب مدیر `/Admin/Users` و `/Admin/Customers` را باز کنید.

## راه‌اندازی مدیر

در اولین اجرا، از طریق تنظیمات امن محیط، `Seed__AdminUsername` و `Seed__AdminPassword` را تعیین کنید. Seed حساب موجود یا رمز و نقش آن را بازنویسی نمی‌کند. پس از ساخت مدیر، هر دو مقدار را از تنظیمات سرویس بردارید. دادهٔ آزمایشی تنها در Development و با `Seed__Demo=true` ساخته می‌شود. برای Production از فایل دیتابیس مستقل استفاده کنید.

## زبان صفحات مشتری

صفحات عمومی و حساب مشتری به فارسی و انگلیسی در دسترس‌اند. فارسی زبان پیش‌فرض است و انتخاب مشتری در کوکی مرورگر ذخیره می‌شود. حساب مدیر همیشه رابط فارسی دارد.

- متن رابط، پیام‌های فرم و متن‌های اسکریپت در فایل‌های CustomerText داخل IndustrialCRM.Web/Resources/Localization قرار دارند. برای افزودن زبان، آن را در CustomerCulture ثبت کنید و فایل resx مربوط به همان زبان را بسازید. فایل CustomerText.resx منبع فارسی و پشتیبان کلیدهای ترجمه‌نشده است.
- ترجمه‌های کاتالوگ با کد کامل زبان مانند en-US در جدول‌های CategoryTranslation، ProductTranslation و ProductAttributeTranslation ذخیره می‌شوند. هر فیلد بدون ترجمه از مقدار اصلی استفاده می‌کند. عنوان انگلیسی قدیمی TitleEn هم به‌عنوان پشتیبان حفظ شده است.
- Seed آزمایشی عنوان انگلیسی دسته‌ها و محصولات نمونه را اضافه می‌کند. برای محتوای واقعی باید ترجمهٔ همان رکوردها وارد شود.
