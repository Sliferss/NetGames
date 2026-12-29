# NetGames

![CI](https://github.com/<your-github-user-or-org>/NetGames/actions/workflows/ci.yml/badge.svg)

A games platform built by our dev team as a **C# skill-up project**. Players sign up, pick a game from the library, play, and compete on the leaderboards. Every game is written by a teammate in C# and Blazor, and plugs into the platform as its own project.

---

## Features

- **Accounts**: sign up, log in, account settings (ASP.NET Core Identity)
- **Dashboard**: your stats (played, wins, draws, losses, win rate), games and top players
- **Game library**: every installed game as a rounded icon tile
- **Leaderboards**: overall and per game, ranked by wins, then draws, then fewest games played
- **Plug-in games**: each game is a separate project that registers itself with one line of code

## Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 10 (LTS), C# 14 |
| UI | Blazor Web App: static server rendering for pages, Interactive Server for games |
| Data | Entity Framework Core 10 with SQLite |
| Auth | ASP.NET Core Identity |
| Architecture | Onion / Clean Architecture |
| CI | GitHub Actions (`.github/workflows/ci.yml`) |

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The exact version is pinned in `global.json`.
- Git, or [GitHub Desktop](https://desktop.github.com/)
- Visual Studio 2026, or VS Code with C# Dev Kit, or Rider

Check your SDK from inside the repo folder:

```powershell
dotnet --version   # should print 10.0.xxx
```

### First run

```powershell
git clone https://github.com/<your-github-user-or-org>/NetGames.git
cd NetGames
dotnet tool restore        # installs the repo's EF Core CLI tool (dotnet-ef)
```

1. Open **`NetGames.slnx`** in Visual Studio.
2. Right-click **NetGames.Web** and choose **Set as Startup Project**.
3. Press **F5**.

On the first run in Development, the app **creates the SQLite database automatically** (`src/NetGames.Web/netgames.db`) and adds every installed game to the library. Click **Create an account** to get started.

From the command line instead:

```powershell
dotnet run --project src/NetGames.Web
```

---

## Project structure

```
NetGames/
├─ .github/workflows/ci.yml          CI build on every push and pull request
├─ docs/ADDING-A-GAME.md             How to build and plug in a new game
├─ src/
│  ├─ NetGames.Domain/               Entities and business rules (no dependencies)
│  ├─ NetGames.Application/          Use cases, DTOs, repository interfaces
│  ├─ NetGames.Infrastructure/       EF Core, SQLite, Identity, repositories, migrations
│  ├─ NetGames.Web/                  Blazor UI, layouts, pages, Program.cs (composition root)
│  └─ Games/
│     ├─ NetGames.Games.Abstractions/    The contract every game implements
│     └─ NetGames.Games.GuessTheNumber/  Example game: copy this to start a new one
├─ Directory.Build.props             Shared C# settings for every project
├─ Directory.Packages.props          Central NuGet package versions
└─ global.json                       Pins the .NET SDK version
```

## Architecture

The solution follows the **onion architecture**: dependencies only point **inwards**.

```
   Web  ──►  Infrastructure  ──►  Application  ──►  Domain
    │                                  ▲
    └──────────────────────────────────┘
    Games ──► Games.Abstractions   (games know nothing else)
```

| Layer | Contains | May reference |
|---|---|---|
| **Domain** | `Player`, `Game`, `Match`, rules and invariants | nothing |
| **Application** | `GameCatalogService`, `MatchService`, `LeaderboardService`, `PlayerService`, interfaces such as `IMatchRepository` | Domain |
| **Infrastructure** | `AppDbContext`, entity configurations, repositories, leaderboard SQL, migrations, `ApplicationUser` | Application |
| **Web** | Pages, layouts, components, `Program.cs` | Application, Infrastructure (only for DI registration), Games |
| **Games** | One project per game | Games.Abstractions only |

See [CONTRIBUTING.md](CONTRIBUTING.md) for the full team rules.

---

## Common tasks

### Add a database migration

After changing a Domain entity or an EF configuration:

```powershell
dotnet ef migrations add <DescriptiveName> --project src/NetGames.Infrastructure --startup-project src/NetGames.Web --output-dir Persistence/Migrations
```

In Development the app applies pending migrations automatically when it starts. Commit the generated migration files.

### Reset your local database

Stop the app, then:

```powershell
Remove-Item src/NetGames.Web/netgames.db*
```

The database is recreated on the next run. Your local accounts are deleted, so sign up again.

### Let others on your network play

If your `launchSettings.json` has the `lan` profile, select it next to the ▶ button. The app then listens on `http://*:5000`. For players outside your network, a Visual Studio **Dev Tunnel** gives you a temporary HTTPS address without changing router settings.

---

## Troubleshooting

| Problem | Fix |
|---|---|
| Page has no styling, or the browser console says `MIME type ("")` | Stale build output. Close the solution, run `Get-ChildItem src -Directory -Recurse -Include bin, obj \| Remove-Item -Recurse -Force`, then **Rebuild**. In the browser: F12 → Application → Clear site data. |
| `A compatible .NET SDK was not found` | Install the .NET 10 SDK. `global.json` requires 10.0.x. |
| `'git' is not recognized` | GitHub Desktop doesn't add Git to the terminal. Use GitHub Desktop for commits, or install Git for Windows. |
| `CS0542: member names cannot be the same as their enclosing type` | A `.razor` file's name is also its class name. Rename the `@inject`, field or parameter that clashes. |
| Nullable warnings (`CS8632`) in a new project | Add `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>` to its `.csproj`. |
| App crashes on startup naming a game | A game module has invalid details (duplicate slug, name too long and so on). The error message says which. |

---

## Contributing

- Read **[CONTRIBUTING.md](CONTRIBUTING.md)** before your first pull request.
- Building a game? Follow **[docs/ADDING-A-GAME.md](docs/ADDING-A-GAME.md)**.
