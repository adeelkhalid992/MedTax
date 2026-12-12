# Date, time, and timezones

Cursor agents must follow the repo rule [`datetime-timezone.mdc`](../../../.cursor/rules/datetime-timezone.mdc) and [`1-MedTax/.cursor/rules/datetime-timezone.mdc`](../../.cursor/rules/datetime-timezone.mdc) (`alwaysApply: true`).

## Policy

| Kind | Storage | App convention |
|------|---------|----------------|
| **Instant** (created, submitted, JWT expiry) | SQL `DATETIME2`, UTC | `DateTime.UtcNow`, properties/columns `*Utc` |
| **Business day** (invoice date, report `from`/`to`) | SQL `DATE` | `DateOnly` |

Physical server location (e.g. Germany) does not matter if we never write local server time.

## Business timezone helper

**`BusinessCalendar.TodayInPakistan()`** (`MedTax.Application.Common`) returns today's date in **Asia/Karachi** (UTC+5).

```csharp
using MedTax.Application.Common;

// Dashboard, default invoice/credit-note date, export filenames
var today = BusinessCalendar.TodayInPakistan();
```

**Do not use** `DateOnly.FromDateTime(DateTime.UtcNow)` for business "today" — UTC midnight differs from Pakistan midnight by 5 hours, causing the wrong calendar day near midnight PKT.

## Agent checklist

When reviewing or adding date/time code, flag these as **Timezone violation**:

| Pattern | Why it's wrong | Fix |
|---------|----------------|-----|
| `DateTime.Now` / `DateTime.Today` | Server-local clock | `DateTime.UtcNow` for instants |
| `DateOnly.FromDateTime(DateTime.UtcNow)` | UTC day ≠ Pakistan day | `BusinessCalendar.TodayInPakistan()` |
| `GETDATE()` / `SYSDATETIME()` | Server-local SQL | `SYSUTCDATETIME()` / `GETUTCDATE()` |
| `new Date().toLocaleDateString()` for API | Browser locale shift | `yyyy-MM-dd` string from explicit TZ |

Report with file:line, what's wrong, and the recommended fix.