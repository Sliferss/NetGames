# Contributing to NetGames

Thanks for helping build NetGames! This guide covers how we work together and the rules that keep the codebase clean as the team grows.

---

## 1. Workflow

We never commit straight to `main`. Every change goes through a **branch** and a **pull request (PR)**.

### Using GitHub Desktop

1. Make sure you're on `main` and click **Fetch origin / Pull origin** to get the latest code.
2. **Current Branch → New Branch**, then name it using the conventions below.
3. Make your changes and commit them in small, logical pieces.
4. **Publish branch**, then **Create Pull Request**.
5. Wait for the **CI / Build** check to go green ✅ and for a teammate's review.
6. Merge, then delete the branch.

### Branch names

| Type | Pattern | Example |
|---|---|---|
| New game | `game/<slug>` | `game/connect-four` |
| Feature | `feature/<short-description>` | `feature/player-rename` |
| Bug fix | `fix/<short-description>` | `fix/leaderboard-ties` |
| Docs / tidy-up | `chore/<short-description>` | `chore/update-readme` |

### Commit messages

Write the **what** in the present tense, briefly:

```
Add Connect Four game module
Fix leaderboard ordering when wins are tied
```

---

## 2. Architecture rules

The solution uses the **onion architecture**. These rules are enforced by project references, so breaking them usually means a compile error, which is intentional.

1. **Domain references nothing.** No NuGet packages, no EF attributes, no ASP.NET. Plain C# only.
2. **Application references only Domain.** It defines interfaces (such as `IMatchRepository`); Infrastructure implements them.
3. **Infrastructure references Application.** All EF Core, SQLite and Identity code lives here.
4. **Web pages talk to Application services** (`GameCatalogService`, `LeaderboardService` and so on), never to `AppDbContext` or repositories directly. Web references Infrastructure **only** so that `Program.cs` can register services.
5. **Only the `Components/Account` pages may use Identity types** (`ApplicationUser`, `UserManager`, `SignInManager`). Everywhere else, get the signed-in player from the `CurrentPlayer` service.
6. **The UI receives DTO records, never Domain entities** (`GameSummary`, `PlayerProfile`, `LeaderboardEntry`).
7. **Games reference only `NetGames.Games.Abstractions`.** They talk to the platform through `IGameSession` and nothing else.

---

## 3. Coding conventions

### General C#

- **Nullable reference types are on** in every project. Fix warnings; don't suppress them.
- Use **file-scoped namespaces**, and namespaces that match the folder (Visual Studio does this for you).
- Prefer **primary constructors** for services: `public class MatchService(IMatchRepository matches, ...)`.
- Use **`sealed record`** types for DTOs and results.
- **Async all the way:** methods that do I/O return `Task`, end in `Async` and accept a `CancellationToken ct = default`.
- **Never call `DateTime.UtcNow` in Domain or Application code.** Pass the time in, or use the injected `TimeProvider`, so tests can control the clock.

### Domain entities

- Properties have **private setters**. State changes only through methods that enforce the rules (`match.Complete(...)`, `player.Rename(...)`).
- New objects are created through **static factory methods** (`Player.Create(...)`, `Match.Start(...)`).
- A broken business rule throws `DomainException` with a message a user could understand.
- Keep a **private parameterless constructor** for EF Core.
- Entities refer to each other **by ID**, not by navigation properties.

### Blazor

- **A `.razor` file's name is also its class name.** Never give an `@inject`, field or parameter the same name as the file (that causes error `CS0542`).
- Pages are **static server-rendered** by default (no `@rendermode`). Only add interactivity where you need it.
- **Interactive components must not hold a `DbContext` for their lifetime.** Create a DI scope per operation, as `GameSession` does.
- Put shared UI in `Components/Shared` (for example `GameIcon` and `LeaderboardTable`).
- When a child component's elements need styling from a parent's scoped CSS, use `::deep`.

### Styling

- Use the **theme variables** from `wwwroot/app.css` instead of hard-coded colours:

  | Variable | Colour | Use for |
  |---|---|---|
  | `--ng-deep` | `#246B63` | Headings, buttons, links, any text on white |
  | `--ng-teal` | `#378F83` | Accents, borders, focus rings (not small text, because contrast is too low) |
  | `--ng-mint` | `#A8DCD2` | Light accents, input borders |
  | `--ng-pale` | `#D5EDE7` | Section backgrounds, active states |
  | `--ng-bg` | `#F4FAF8` | Page background |
  | `--ng-muted` | `#55706B` | Secondary text |

- Put component styles in a **scoped `.razor.css` file** next to the component. Only truly global styles go in `app.css`.

---

## 4. NuGet packages

We use **central package management**: versions live only in `Directory.Packages.props`.

- Add packages with the CLI and **always pin a 10.0.x version** so you don't accidentally pull in packages for a newer .NET:
  ```powershell
  dotnet add src/<Project>/<Project>.csproj package <PackageName> --version 10.0.x
  ```
- **Never** put `Version="..."` on a `<PackageReference>` in a `.csproj`. The restore fails with `NU1008`.
- For projects that need ASP.NET Core or Blazor types, use `<FrameworkReference Include="Microsoft.AspNetCore.App" />` instead of individual packages.

---

## 5. Database changes

1. Change the **Domain** entity (and its constants, such as max lengths).
2. Update the matching **configuration** in `Infrastructure/Persistence/Configurations`.
3. Create a migration with a descriptive name:
   ```powershell
   dotnet ef migrations add AddPlayerAvatar --project src/NetGames.Infrastructure --startup-project src/NetGames.Web --output-dir Persistence/Migrations
   ```
4. Run the app. It applies the migration automatically in Development.
5. **Commit the migration files** with your change.

Rules:
- **Never edit or delete a migration that's already on `main`.** Add a new one instead.
- If two PRs both add migrations, the second to merge must pull `main`, remove its own migration (`dotnet ef migrations remove ...`), and re-create it so the model snapshot stays consistent.
- `netgames.db` is **never committed**. Everyone has their own local database.

---

## 6. Known gotchas

| Symptom | Cause and fix |
|---|---|
| Styles or icons missing after adding files to `wwwroot` or new `.razor.css` files | Stale static-asset list. Close the solution, delete all `bin` and `obj` folders, then rebuild. |
| Error after resetting the database while logged in | Old login cookie. Already handled: the app signs you out automatically. |
| Something works on Windows but CI fails | Linux file names are case-sensitive. Check that paths and file names match exactly. |

---

## 7. Pull request checklist

Before you ask for review:

- [ ] Builds locally with **no new warnings**
- [ ] **CI is green**
- [ ] Follows the **architecture rules** above
- [ ] Includes a **migration** if the data model changed
- [ ] New UI uses the **theme variables** and looks right on a narrow screen
- [ ] New game? Followed **[docs/ADDING-A-GAME.md](docs/ADDING-A-GAME.md)**
