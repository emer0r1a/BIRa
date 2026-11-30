# BIRa — Philippine BIR Tax Compliance Assistant
`https://bira-tax.vercel.app`

**BIRa** is a Blazor WebAssembly (.NET 8) web application backed by Supabase that helps Filipino freelancers, self-employed professionals, micro businesses, and sole proprietors track Bureau of Internal Revenue (BIR) filing deadlines, prepare required documents, estimate taxes and late-filing penalties, and ask questions in a moderated community forum.

> **Disclaimer:** BIRa is an informational aid only and is not affiliated with the Bureau of Internal Revenue. Always verify deadlines, form codes, and tax types against your official **BIR Form 2303 Certificate of Registration (COR)** and current BIR issuances.

---

## Features

### 1. Real BIR Compliance Calendar & Deadlines
- **Statutory Due Dates (`Models/TaxCalendar.cs`, `Models/StarterDeadlines.cs`)**: Generates actual BIR due dates for `1701Q` (Q1–Q3), `1701A` (Annual ITR), `2551Q` (Quarterly Percentage Tax), and `2550Q` (Quarterly VAT) based on the business's tax type, regime, and optional COR registration date (`RegisteredOn`).
- **Weekend & Holiday Adjustment (`Models/PhCalendar.cs`)**: Automatically shifts due dates falling on weekends or Philippine holidays to the next working day and records an adjustment note.
- **Custom Deadlines (`Components/UI/CustomDeadlineDrawer.razor`, `DeadlineDrawer.razor`)**: Add, edit, mark as filed, and delete custom deadlines (e.g., local permits or RDO appointments).
- **Calendar Export (`Services/IcsExporter.cs`)**: Export a business's deadlines to an RFC 5545 `.ics` file with 7-day `VALARM` reminders.

### 2. Multi-Business Workspace
- **Manage Businesses (`Components/Pages/Businesses.razor`, `BusinessDrawer.razor`)**: Add, edit, switch between (`WorkspaceSwitcher.razor`), and delete businesses/freelance profiles, each with its own regime, tax type, RDO, deadlines, and checklist progress.

### 3. Sequential Guides & Checklists
- **Step-by-Step Workflows (`Components/Pages/Guides.razor`, `GuideCatalog.cs`)**: Plain-language guides for business registration, quarterly filing prep, Form 2307 collection, sales summary sheets, and books/receipts setup.
- **Sequential Locking (`Components/UI/ChecklistStep.razor`)**: Later steps stay locked until earlier steps are completed, and unchecking an earlier step automatically resets subsequent steps. Progress is saved per business in Supabase (`guide_progress`).

### 4. Tax Estimator, Penalty Calculator & What-If Comparison
- **Tax Estimate (`Components/Pages/Estimator.razor`, `Services/TaxCalculator.cs`)**: Calculates estimated income tax and business tax (`Percentage tax 3%` or `12% VAT` less input VAT) with eligibility guards preventing `8% flat income tax` selection on VAT-registered businesses or gross sales above ₱3,000,000.
- **What-If Regime Comparison & Breakeven Analysis**: Side-by-side breakdown comparing **8% flat**, **Graduated + OSD (40%)**, and **Graduated + Itemized**, including a live what-if deductible expenses input, effective tax rate, gross crossover point (`OsdVsFlat8CrossoverGross`), and itemized expense breakeven (`ExpenseBreakevenForItemized`).
- **Penalty Calculator**: Estimates surcharge, interest, and compromise penalty (`TaxRules.CompromiseBands`) based on taxpayer classification (`TaxpayerClass`) and days late.

### 5. Knowledge Hub
- **Searchable Advisories (`Components/Pages/Hub.razor`, `KnowledgeCatalog.cs`)**: Filter BIR rules and updates by topic, search keyword, or relevance to the currently selected business.

### 6. Community Forum & Safety
- **Scenario Threads (`Components/Pages/Community.razor`, `Services/CommunityState.cs`)**: Ask questions, filter by status (`Open`, `Solved`, `Verified`) or scenario tag, vote threads as helpful, post replies, accept an answer, and edit your own threads/replies.
- **Moderation & Rate Limiting**: Client-side 60-second cooldown and PostgreSQL triggers (`enforce_forum_rate_limit`) prevent spam; users can report threads or replies (`forum_reports`).

### 7. Notifications & Reminder Settings
- **Notifications Feed (`Components/Pages/Notifications.razor`, `Services/NotificationState.cs`)**: Surfaces overdue and upcoming filing deadlines across all businesses alongside unread replies to your community threads (with `Mark all as read` and direct `?thread=` deep-linking).
- **Reminder Preferences (`Components/Pages/NotificationSettings.razor`)**: Configure reminder lead time (`1`, `3`, `7`, `14`, or `30` days before due date) and email digest preference (`notification_prefs`).

### 8. Admin Dashboard
- **Moderation & Verification (`Components/Pages/Admin.razor`, `Services/AdminState.cs`)**: Accessible to users with `profiles.account_type = 'admin'`. Supports verifying/unverifying replies, reviewing and resolving reports, and hiding or deleting threads and replies via security-definer RPCs.

### 9. Account Management, Legal & Theming
- **Account Settings (`Components/Pages/Settings.razor`)**: Update display name and account type, change password, and permanently delete your account (`delete-account` Edge Function).
- **Legal Pages (`Components/Pages/Terms.razor`, `Privacy.razor`)**: Terms of Service (Philippine law) and Privacy Policy (RA 10173 / Data Privacy Act), linked from `/register` and the dashboard footer.
- **Light & Dark Mode (`Services/ThemeState.cs`, `wwwroot/app.css`, `BiraLogo.razor`)**: Persisted in `localStorage` (`bira-theme`), applied before first paint in `wwwroot/index.html`, with adaptive logo marks, wordmark colors, and favicons.

---

## Tech Stack

- **Frontend:** .NET 8 Blazor WebAssembly (`Microsoft.AspNetCore.Components.WebAssembly`)
- **Styling:** Compiled Tailwind CSS v3.4.17 (`wwwroot/tailwind.css`) + custom dark-mode overrides (`wwwroot/app.css`)
- **Backend / Auth / Database:** Supabase (`Supabase` NuGet `8.12.0`, PostgreSQL with Row-Level Security, RPC functions, and Deno Edge Functions)

---

## Project Structure

```text
BIRa/
├── Components/
│   ├── Layout/
│   │   ├── AuthLayout.razor          # Split layout for login, register, legal, password pages
│   │   └── DashboardLayout.razor     # Main authenticated shell, sidebar, theme toggle, skeleton
│   ├── Pages/
│   │   ├── Admin.razor               # /admin — reports, verified answers, thread moderation
│   │   ├── Businesses.razor          # /businesses — business profiles CRUD
│   │   ├── Community.razor           # /community — forum threads, search, filters, drawers
│   │   ├── Dashboard.razor           # /dashboard — overview, calendar, custom deadlines, .ics export
│   │   ├── Estimator.razor           # /estimator — tax estimate, what-if comparison, penalties
│   │   ├── ForgotPassword.razor      # /forgot-password
│   │   ├── Guides.razor              # /guides — sequential checklists
│   │   ├── Home.razor                # / — public landing page
│   │   ├── Hub.razor                 # /hub — knowledge hub
│   │   ├── Login.razor               # /login
│   │   ├── NotificationSettings.razor# /settings/notifications
│   │   ├── Notifications.razor       # /notifications — filing + reply notifications
│   │   ├── Privacy.razor             # /privacy
│   │   ├── Register.razor            # /register
│   │   ├── ResetPassword.razor       # /reset-password
│   │   ├── Settings.razor            # /settings — profile, password, delete account
│   │   └── Terms.razor               # /terms
│   └── UI/                           # Reusable drawers, cards, badges, inputs, BiraLogo
├── Models/                           # Domain models, TaxCalendar, PhCalendar, catalogs
├── Properties/launchSettings.json    # Local dev URLs (http://localhost:5071, https://localhost:7271)
├── Services/                         # State containers, Supabase DTOs, TaxCalculator, IcsExporter
├── Styles/tailwind.css               # Tailwind CSS entry file
├── supabase/
│   ├── bira_v2_migration.sql         # v2 tables, RLS policies, grants, triggers, and RPCs
│   └── functions/delete-account/     # Deno Edge Function for authenticated user deletion
├── wwwroot/
│   ├── appsettings.json              # Supabase URL and anon public key
│   ├── app.css                       # Base styles and [data-theme="dark"] overrides
│   ├── tailwind.css                  # Compiled & minified production Tailwind CSS
│   ├── index.html                    # WASM host page, theme init, JS interop helpers
│   └── favicon.svg / favicon.png     # App icons
├── BIRa.csproj
├── Program.cs
└── tailwind.config.js
```

---

## Routes

| Route | Auth Required | Description |
|---|---|---|
| `/` | No | Public landing page |
| `/login`, `/register` | No | Sign in & sign up (links to Terms & Privacy) |
| `/forgot-password`, `/reset-password` | No | Password recovery flow |
| `/terms`, `/privacy` | No | Terms of Service & Privacy Policy |
| `/dashboard` | Yes (Business) | Filing overview, calendar, custom deadlines, `.ics` export |
| `/businesses` | Yes | Manage business profiles |
| `/guides` | Yes (Business) | Sequential filing & registration checklists |
| `/estimator` | Yes (Business) | Tax estimator, What-If comparison, penalty calculator |
| `/hub` | Yes | Knowledge Hub |
| `/community` | Yes | Community forum (`?tag=`, `?ask=true`, `?thread=`) |
| `/notifications` | Yes | Filing reminders & post-reply alerts |
| `/settings/notifications` | Yes | Reminder lead-time & email preferences |
| `/settings` | Yes | Profile, password change, account deletion |
| `/admin` | Admin only | Report review, reply verification, moderation |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A [Supabase](https://supabase.com/) project (with base tables `profiles`, `businesses`, `deadlines`, `guide_progress`, `forum_threads`, `forum_replies`, `forum_votes`, and `forum_thread_stats` already created)
- *(Optional)* [Supabase CLI](https://supabase.com/docs/guides/cli) for deploying Edge Functions from the terminal
- *(Optional)* Node.js (`npx tailwindcss`) if you modify Tailwind utility classes and want to recompile `wwwroot/tailwind.css`

---

## How to Run Locally

### 1. Clone the repository
```bash
git clone https://github.com/emer0r1a/BIRa
cd BIRa
```

### 2. Start the app
```powershell
dotnet restore
dotnet watch run
```

Or use hot reload during development:
```powershell
dotnet watch
```

Open **`http://localhost:5071`** (or **`https://localhost:7271`**) in your browser.

---
