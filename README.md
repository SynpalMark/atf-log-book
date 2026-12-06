# ATF Log Book (demo)

A bound-book style acquisitions and dispositions log for a Federal Firearms Licensee (FFL), built with **.NET 10 and ASP.NET Core Razor Pages**.

This repository is a **no-login, no-database demo**. It has no accounts, no connection strings, no keys and no passwords. All data is **sample data** kept in one JSON file in a `context` folder on the web server. Every dealer, FFL number, customer, serial number and address here is made up (`DEMO-` FFLs, `@example.com` emails, `DEMO-SN-` serials).

<!-- TODO: add a screenshot or short GIF of the running demo and save it as docs/img/log-book.png -->
![Log book screenshot (placeholder)](docs/img/log-book.png)

## What it does

- **Bound book (home page):** one row per firearm, in-stock and disposed counts, search, CSV download, and a print view you can save as a PDF.
- **Operations:** new acquisition, check-in (serial numbers received against an acquisition), and new product.
- **Sales:** new and edited customers, and invoices. An invoice line with a serial number marks that firearm disposed and records the buyer or the transfer FFL.
- **Reports:** acquisitions and sales by date range, each with CSV and print views.
- **Edits and history:** correct a log entry. The earlier version is kept, and the home page shows what changed, when, and who recorded it.
- **Demo mode banner** on every page, with a **Reset demo data** button that restores the sample data.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/SynpalMark/atf-log-book.git
cd atf-log-book
dotnet run --project AtfLogBook.csproj
```

Open http://localhost:5080. To run the tests: `dotnet test`.

There is nothing to configure. The first request creates `context/logbook.json` from the sample data.

## How the data is stored: the JSON `context` folder

```mermaid
flowchart LR
    B[Browser] --> P[Razor Pages<br/>Log book / Ops / Sales / Reports]
    P --> R[Repository interfaces<br/>IAtfLogRepository, IOpsRepository,<br/>ISalesRepository, report repositories]
    R --> L[LedgerOps<br/>business rules in C#]
    L --> S[JsonContextStore<br/>one lock, copy on write]
    S -->|atomic write: temp file, then replace| F[("context/logbook.json<br/>live data, not committed")]
    Z[("seed/logbook.seed.json<br/>sample data, committed")] -->|file missing, or Reset demo data| S
```

- **One document.** `context/logbook.json` holds the whole demo: vendors, products, customers, acquisitions, receipts, invoices and the log entries.
- **Thread safe.** `JsonContextStore` takes a single lock for every read and write. A change runs against a copy of the data. If it throws, nothing is saved. If it succeeds, the copy is written to a temp file in the same folder, flushed, and swapped in with `File.Replace`, so a crash can't leave a half-written file.
- **Seeded on demand.** If the file is missing the store creates it from `seed/logbook.seed.json`. If the file is unreadable it is renamed to `logbook.json.corrupt-<time>` and the seed is restored.
- **Configurable path.** Both paths are in `appsettings.json` and are relative to the content root unless you give an absolute path:

  ```json
  "Context": { "Path": "context/logbook.json", "SeedPath": "seed/logbook.seed.json" }
  ```

  You can override them with environment variables, for example `Context__Path=/var/data/logbook.json`.
- **Seed committed, live file ignored.** Only the seed is in git. `context/logbook.json` is in `.gitignore` (with a `context/.gitkeep` so the folder exists). That keeps `git status` clean while you click around, and "Reset demo data" always has a known-good copy to restore.
- **Change history without a database.** When you edit an entry or an invoice disposes of a firearm, the previous version of the row is pushed onto that row's `logChangesJson` list. The home page diffs those versions to show the history.
- **A demo, not a production data store.** One process, one file, a lock in memory. It is meant for a single running instance.

## Built with Grok

The original ATF Log Book is the project I built with Grok on grok.com, across four chats in the Grok project **ATF Log Book App**:

1. **ATF Log Book Web App in .NET Core.** Grok designed the Razor Pages app in this repository: the bound-book UI, the Ops and Sales pages, the date-range reports, the print and CSV views, and the repository layer.
2. **SQL for the `atf.Web_PostJson` stored-procedure payload.** Grok designed one stored procedure that takes an `@ActionCode` plus a JSON payload and handles six actions: `Acquisition`, `CheckIn`, `Product`, `Customer`, `CustomerEdit` and `Invoice`. It was designed on a shared `core.ApiJsonInNew2` table with `core.ApiAction` and `core.ApiActionCode` lookups. In this demo those six actions are implemented in C# against the JSON file (`Services/Json/LedgerOps.cs`). The SQL itself is not in this repository.
3. **FTP Windows Service for DB backup.** Grok designed a daily FTP/FTPS backup service for the production database. It is not part of this repository.
4. **SQL toggle for a temporal table.** Grok designed the temporal-table toggle that gave the production app its change history. In this demo that history is rebuilt in C# on the JSON file, as described above. The SQL is not in this repository.

Grok also designed the daily PDF export of the log to removable media for ATF recordkeeping. This demo has the print-to-PDF and CSV views, but not the automated removable-media export.

The production app, which uses SQL Server and a sign-in, is private. This demo edition removes the login and the database so anyone can run it without keys.

## What's in this repo, and what isn't

| Piece | In this repo? |
|---|---|
| Razor Pages app (Models, Pages, Services, CSS/JS) | Yes |
| JSON store, seed data and business rules in C# | Yes |
| xUnit tests for the store and the rules | Yes (`tests/`) |
| Login, Azure AD / Entra ID, SQL Server code, SSRS report | **No** (removed for this demo) |
| Stored procedures, temporal-table script | **No** (designed in the Grok chats, not shipped) |
| FTP backup service, removable-media PDF export | **No** |

## License

[MIT](LICENSE) © 2026 Mark Wilkinson
