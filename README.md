# BountyHub — منصة حل المشكلات بالمكافآت + سوق المشاريع الجاهزة

> ## 🌐 الموقع شغّال أونلاين — جرّبه من اللينك ده: https://mmoaazezz321-spec.github.io/bountyhub/
>

> ## 🚀 عايز تشغّل الموقع؟ (لأي حد حمّل المشروع)
>
> **المتطلبات — ثبّتها مرة واحدة بس:**
> 1. **.NET 8 SDK** من https://dotnet.microsoft.com/download/dotnet/8.0 (اختار Windows x64 Installer)
> 2. **Node.js** من https://nodejs.org
>
> **التشغيل — خطوة واحدة:**
> - **Windows:** دوس دبل كليك على ملف **`run.bat`** وسيب الشاشتين السود مفتوحين، والموقع هيفتح لوحده.
> - **Linux/Mac:** شغّل `./start.sh`
>
> **الروابط بعد التشغيل:** الموقع http://localhost:5173 — توثيق الـAPI http://localhost:5000/swagger
>
> **حسابات تجريبية جاهزة (أو بدّل من شريط الأدوار داخل الموقع):**
> أدمن: `admin@bountyhub.local` / `Admin@123` — شركة: `company@bountyhub.local` / `User@123` — مطوّر: `ahmed@bountyhub.local` / `User@123`
>
> **أو بالدوكـر (SQL Server + API):** `docker compose up --build`
>
> ---
>

Full-stack ecosystem uniting a **Bounty Problem-Solving Hub** and a **Ready-Made Project Marketplace**.

## Tech Stack
- **Backend:** C# .NET 8, ASP.NET Core Web API, Clean Architecture (`Domain` / `Application` / `Infrastructure` / `API`)
- **ORM / DB:** EF Core 8 + **SQL Server** (EF Migrations in `src/Infrastructure/Persistence/Migrations`, auto-seeding on startup). SQLite is used automatically in the `Development` environment so the app runs anywhere without a SQL Server install — switch back any time via `Database:Provider` in `appsettings.json`.
- **Auth:** JWT Bearer, role-based (`User` / `Admin`), BCrypt password hashing
- **Frontend:** React + Vite, Arabic (`ar`) RTL by default with English (`en`) LTR toggle, Cairo font, Slate/Emerald palette
- **Docs:** Swagger/OpenAPI at `/swagger` in Development

## Run it
### Option A — Docker (SQL Server + API)
```bash
docker compose up --build
# API + Swagger: http://localhost:5000/swagger
```
### Option B — Local
```bash
# Backend (Development profile uses SQLite, seeds automatically)
cd src/API && dotnet run --urls http://localhost:5000
# Frontend (new terminal)
cd frontend && npm install && npm run dev   # http://localhost:5173
```
### SQL Server migrations
```bash
dotnet ef database update --project src/Infrastructure --startup-project src/API
```

## Demo accounts (Demo Role Switcher in the UI, or `GET /api/auth/demo-accounts`)
| Role | Email | Password |
|---|---|---|
| Admin | admin@bountyhub.local | Admin@123 |
| Company Client | company@bountyhub.local | User@123 |
| Company Client 2 | hospital@bountyhub.local | User@123 |
| Student/Developer | ahmed@bountyhub.local | User@123 |
| AI Developer | sara@bountyhub.local | User@123 |

Seeded: 1 admin + 4 Arabic users, 6 escrow-funded problems, 6 approved projects, 2 `PendingQC` projects in the admin QC queue.

## Business rules implemented & verified (37/37 end-to-end tests, see TEST_RESULTS.txt)
- **Escrow anti-theft:** a problem is invisible publicly until `POST /api/problems/{id}/fund-escrow` locks the bounty from the creator's wallet; funded problems carry the **"التمويل مؤمّن (Escrow Verified)"** badge.
- **Privacy by design:** submissions are `IsPrivate = true` always; only the problem creator, the solver themselves, and Admin can read them — other solvers get an empty list.
- **Winner payout:** creator picks a winner → solver receives 85%, platform records a 15% `CommissionFee` transaction.
- **Auto-split on expiry:** `POST /api/problems/{id}/resolve-expired` → 15% fee, 50% of the remainder split equally among the top 3 shortlisted solvers, the rest refunded to the creator. (Verified exactly: 10,000 EGP → fee 1,500, 2 solvers × 2,125, refund 4,250.)
- **QC gate:** projects start `PendingQC` and are hidden from `GET /api/projects` until an Admin approves after checking the required Demo Video URL + documentation (`PATCH /api/admin/projects/{id}/approve`).
- **Dual licensing:** Standard (multi-buyer) and Exclusive (transfers IP, project becomes `SoldExclusive` and disappears from the marketplace).
- **Wallet & local payments:** deposit / withdraw / purchase via Vodafone Cash, InstaPay, Visa/Mastercard, PayPal; unified dashboard (My Problems / Solutions / Projects / Purchases / Wallet).
- **Admin:** QC queue, dispute center (refund buyer reverses the sale), revenue analytics (GMV, escrow held, net 15% commissions).
- **Academic integrity disclaimer** is displayed on every marketplace page in the UI.

## API surface
`POST /api/auth/register|login`, `GET /api/auth/me|demo-accounts` · `GET|POST /api/problems`, `POST /api/problems/{id}/fund-escrow|select-winner/{subId}|resolve-expired`, `POST|GET /api/problems/{id}/submissions`, `GET /api/submissions/my`, `PATCH /api/submissions/{id}/shortlist|reject` · `GET|POST /api/projects`, `GET /api/projects/my` · `POST /api/orders`, `GET /api/orders/my`, `POST /api/orders/{id}/disputes` · `GET /api/wallet`, `POST /api/wallet/deposit|withdraw` · `GET /api/admin/projects/pending|disputes|analytics|users`, `PATCH /api/admin/projects/{id}/approve|reject`, `PATCH /api/admin/disputes/{id}/resolve` · `GET /health`
