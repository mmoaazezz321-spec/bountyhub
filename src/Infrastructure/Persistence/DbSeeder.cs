using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, bool isSqlServer)
    {
        if (isSqlServer) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();
        if (await db.Users.AnyAsync()) return;

        string H(string p) => BCrypt.Net.BCrypt.HashPassword(p);
        var admin = new User { Name = "مدير المنصة", Email = "admin@bountyhub.local", PasswordHash = H("Admin@123"), Role = UserRole.Admin, WalletBalance = 100000, Bio = "Platform Administrator", Rating = 5 };
        var company = new User { Name = "شركة النيل للتقنية", Email = "company@bountyhub.local", PasswordHash = H("User@123"), Role = UserRole.User, WalletBalance = 80000, Bio = "شركة برمجيات مصرية تبحث عن حلول مبتكرة", Skills = "SaaS, FinTech", Rating = 4.9 };
        var company2 = new User { Name = "مستشفى الشفاء الرقمي", Email = "hospital@bountyhub.local", PasswordHash = H("User@123"), Role = UserRole.User, WalletBalance = 60000, Bio = "مؤسسة صحية", Skills = "Healthcare, AI", Rating = 4.8 };
        var dev1 = new User { Name = "أحمد خريج علوم الحاسب", Email = "ahmed@bountyhub.local", PasswordHash = H("User@123"), Role = UserRole.User, WalletBalance = 5000, Bio = "Full-stack developer", Skills = ".NET, React, Python", Rating = 4.7 };
        var dev2 = new User { Name = "سارة مهندسة ذكاء اصطناعي", Email = "sara@bountyhub.local", PasswordHash = H("User@123"), Role = UserRole.User, WalletBalance = 7000, Bio = "AI / ML engineer", Skills = "Python, TensorFlow, NLP عربي", Rating = 4.9 };
        db.Users.AddRange(admin, company, company2, dev1, dev2);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        Problem P(User c, string t, string d, ProblemCategory cat, decimal amt, int days) => new() { CreatorId = c.Id, Title = t, Description = d, Category = cat, BountyAmount = amt, Currency = Currency.EGP, Deadline = now.AddDays(days), EscrowVerified = true, Status = ProblemStatus.Open };
        var problems = new[]
        {
            P(company, "نظام كشف احتيال لحظي لمدفوعات فودافون كاش", "نحتاج نموذج كشف احتيال بزمن استجابة أقل من 200ms", ProblemCategory.AI, 15000, 21),
            P(company, "تطبيق توصيل يعمل بدون إنترنت في المناطق الريفية", "Offline-first مع مزامنة عند عودة الاتصال", ProblemCategory.Software, 12000, 18),
            P(company2, "مساعد فرز طبي بالعربية من الأعراض", "NLP عربي لفهم الأعراض وتصنيف الخطورة", ProblemCategory.AI, 20000, 25),
            P(company, "إعادة تصميم لوحة تحكم SaaS عربية RTL", "تحسين تجربة الاستخدام ورفع التحويل", ProblemCategory.UIUX, 8000, 14),
            P(company2, "حساس رطوبة تربة منخفض التكلفة للري الذكي", "تصميم هندسي + قائمة مكونات BOM", ProblemCategory.Engineering, 10000, 20),
            P(company, "خطة دخول سوق الخليج لمنتج SaaS مصري", "بحث سوق وتسعير وخطة إطلاق 90 يوم", ProblemCategory.Business, 6000, 12),
        };
        // escrow accounting for seeded funded problems
        company.WalletBalance -= 15000 + 12000 + 8000 + 6000; company.EscrowBalance += 15000 + 12000 + 8000 + 6000;
        company2.WalletBalance -= 20000 + 10000; company2.EscrowBalance += 20000 + 10000;
        db.Problems.AddRange(problems);
        db.Transactions.AddRange(problems.Select(p => new Transaction { UserId = p.CreatorId, Type = TransactionType.EscrowLock, Amount = p.BountyAmount, PaymentMethod = PaymentMethod.VodafoneCash, Status = TransactionStatus.Completed, Reference = $"Seed escrow {p.Title}" }));
        // one shortlisted submission (private) for the expired-split demo
        db.Submissions.Add(new Submission { ProblemId = problems[0].Id, SolverId = dev1.Id, PitchText = "نموذج XGBoost + قواعد لحظية، دقة 96% على بيانات تجريبية", RepoOrDemoUrl = "https://github.com/demo/fraud-detection", Status = SubmissionStatus.Shortlisted, IsPrivate = true });
        db.Submissions.Add(new Submission { ProblemId = problems[0].Id, SolverId = dev2.Id, PitchText = "شبكة عصبية خفيفة ONNX تعمل على الحافة", RepoOrDemoUrl = "https://github.com/demo/fraud-edge", Status = SubmissionStatus.Shortlisted, IsPrivate = true });
        await db.SaveChangesAsync();

        Project Pr(User s, string t, string d, string stack, decimal std, decimal exc, ProjectStatus st, int sales = 0) => new() { SellerId = s.Id, Title = t, Description = d, Category = ProblemCategory.Software, TechStack = stack, DemoVideoUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ", LivePreviewUrl = "https://demo.example.com", SourceCodeArchiveUrl = "https://example.com/source.zip", DocumentationIncluded = true, StandardPrice = std, ExclusivePrice = exc, Status = st, SalesCount = sales };
        db.Projects.AddRange(
            Pr(dev1, "Smart Irrigation IoT System — نظام ري ذكي", "ESP32 + حساسات رطوبة + لوحة تحكم عربية + تنبيهات موبايل", "ESP32, MQTT, .NET, React", 3500, 25000, ProjectStatus.Approved, 7),
            Pr(dev2, "Arabic E-Commerce SaaS — متجر إلكتروني عربي متكامل", "متجر متعدد البائعين، فودافون كاش وإنستاباي، RTL كامل", ".NET 8, React, SQL Server", 4500, 40000, ProjectStatus.Approved, 11),
            Pr(dev2, "AI Medical Assistant — مساعد طبي ذكي", "فرز أعراض بالعربية + حجز مواعيد + تقارير", "Python, FastAPI, React", 5000, 45000, ProjectStatus.Approved, 5),
            Pr(dev1, "نظام إدارة مدارس وحضور بالبصمة", "حضور، مصروفات، رسائل أولياء أمور", ".NET, Blazor, SQL Server", 3000, 22000, ProjectStatus.Approved, 4),
            Pr(dev2, "منصة حجز عيادات ومستشفيات", "حجز، ملف مريض، دفع إلكتروني", "Node.js, React, PostgreSQL", 3800, 28000, ProjectStatus.Approved, 6),
            Pr(dev1, "تطبيق إدارة مخزون ومبيعات POS", "نقاط بيع، باركود، تقارير ضريبية مصرية", ".NET MAUI, SQLite", 2800, 20000, ProjectStatus.Approved, 9),
            Pr(dev1, "نظام تتبع أسطول GPS — قيد المراجعة", "تتبع لحظي وتنبيهات صيانة", ".NET, Leaflet", 3200, 24000, ProjectStatus.PendingQC),
            Pr(dev2, "بوت خدمة عملاء عربي بالذكاء الاصطناعي — قيد المراجعة", "واتساب + ردود عربية تلقائية", "Python, OpenAI API", 4200, 30000, ProjectStatus.PendingQC)
        );
        await db.SaveChangesAsync();
    }
}
