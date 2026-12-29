# Adding a game to NetGames

Every game is its **own project** in `src/Games/`. It depends only on the small contract in `NetGames.Games.Abstractions`, so you can build your game without touching the platform's database, pages or other games.

Once your game is registered, the platform:

- **lists it** in the game library with its icon, title and player count
- **hosts it** at `/games/<your-slug>`, running live on the server (Blazor Interactive Server)
- gives it a **`Session`** for recording matches and results, which feed the **dashboard and leaderboards** automatically

The working example to copy is **`src/Games/NetGames.Games.GuessTheNumber`**.

---

## How a game plugs in

```
 Program.cs:  builder.Services.AddGame<MyGameModule>();
                         │
                         ▼
 ┌─ NetGames.Web ─────────────────────────────────────────────────────────┐
 │  Startup: game catalogue sync  ──►  adds/updates your game in the DB   │
 │  /games/my-game:  GameHost  ──renders──►  <MyGameGame Session="..."/>  │
 └────────────────────────────────────────────────────────────────────────┘
                         │ Session.StartMatchAsync / CompleteMatchAsync
                         ▼
                Matches table  ──►  Dashboard stats & Leaderboards
```

## The contract

| Type | What it's for |
|---|---|
| `GameModule<TComponent>` | Describes your game: slug, name, description, player limits, icon, and which component to render. |
| `GameComponentBase` | Base class for your game's main component. Gives you `Session` and `Me`. |
| `IGameSession` | What your game can ask of the platform (see below). |
| `GamePlayer` | `(Guid Id, string DisplayName)`: the signed-in player. |
| `GameResult` | `(Guid PlayerId, GameOutcome Outcome, int Score = 0)`: one player's result. |
| `GameOutcome` | `Win`, `Loss` or `Draw`. |

### `IGameSession`

| Member | Use |
|---|---|
| `Player` (or `Me` in your component) | The signed-in player who opened the game. |
| `StartMatchAsync(playerIds?)` | Call when a match **actually starts** (e.g. a "Start" button). With no arguments it's a solo match for `Me`. Returns the match ID. |
| `CompleteMatchAsync(matchId, results)` | Call **once** when the match ends, with **one result for every player** in the match. |
| `AbandonMatchAsync(matchId)` | Ends a match with no result. Abandoned matches never count. |

---

## Step by step

Replace `MyGame` with your game's name in PascalCase (e.g. `ConnectFour`), and `my-game` with its slug (e.g. `connect-four`).

### 1. Create the project

From the repo root:

```powershell
dotnet new razorclasslib -n NetGames.Games.MyGame -o src/Games/NetGames.Games.MyGame --no-restore

Remove-Item src/Games/NetGames.Games.MyGame/Component1.razor*, src/Games/NetGames.Games.MyGame/ExampleJsInterop.cs
Remove-Item src/Games/NetGames.Games.MyGame/wwwroot/* -Recurse
```

### 2. Replace the `.csproj`

`src/Games/NetGames.Games.MyGame/NetGames.Games.MyGame.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\NetGames.Games.Abstractions\NetGames.Games.Abstractions.csproj" />
  </ItemGroup>

</Project>
```

### 3. Replace `_Imports.razor`

```razor
@using Microsoft.AspNetCore.Components.Web
@using NetGames.Games.Abstractions
```

### 4. Add the module: `MyGameModule.cs`

```csharp
using NetGames.Games.Abstractions;

namespace NetGames.Games.MyGame;

public sealed class MyGameModule : GameModule<MyGameGame>
{
    public override string Slug => "my-game";
    public override string Name => "My Game";
    public override string Description => "One or two sentences that appear in the library and on the game page.";
    public override int MinPlayers => 1;
    public override int MaxPlayers => 1;
    public override string? IconUrl => "_content/NetGames.Games.MyGame/icon.svg";
}
```

**Rules** (checked at startup; the app won't start if they're broken):

| Field | Rule |
|---|---|
| `Slug` | Unique across all games; lowercase letters, numbers and hyphens; max 50 characters. **Don't change it after release**, because match history is linked to it. |
| `Name` | 1–80 characters |
| `Description` | Max 500 characters |
| `MinPlayers` / `MaxPlayers` | `1 ≤ MinPlayers ≤ MaxPlayers` |
| `IconUrl` | Optional; max 300 characters. Leave it out to show the game's initials instead. |

### 5. Keep the rules in a plain C# class: `MyGameRound.cs`

Put the game logic in a class with **no Blazor code**. That makes it easy to unit test, and keeps the component simple. See `GuessTheNumberRound.cs` for an example.

```csharp
namespace NetGames.Games.MyGame;

public sealed class MyGameRound
{
    public bool IsOver { get; private set; }
    public bool IsWon { get; private set; }

    // Your game's state and rules go here.
}
```

### 6. Add the component: `MyGameGame.razor`

```razor
@inherits GameComponentBase

<div class="my-game">
    @if (round is null)
    {
        <h2>Ready, @Me.DisplayName?</h2>
        <button class="btn btn-primary btn-lg" @onclick="StartAsync" disabled="@busy">Start game</button>
    }
    else if (!round.IsOver)
    {
        @* Your game UI goes here *@
    }
    else
    {
        <h3>@(round.IsWon ? "You win!" : "Game over")</h3>
        <button class="btn btn-primary" @onclick="StartAsync" disabled="@busy">Play again</button>
    }
</div>

@code {
    private MyGameRound? round;
    private Guid matchId;
    private bool busy;

    private async Task StartAsync()
    {
        busy = true;
        try
        {
            matchId = await Session.StartMatchAsync(); // solo match for the signed-in player
            round = new MyGameRound();
        }
        finally
        {
            busy = false;
        }
    }

    // Call this when your game decides the round has ended.
    private async Task FinishAsync()
    {
        var outcome = round!.IsWon ? GameOutcome.Win : GameOutcome.Loss;
        await Session.CompleteMatchAsync(matchId, [new GameResult(Me.Id, outcome)]);
    }
}
```

Add a `MyGameGame.razor.css` file next to it for styles, and use the platform's `--ng-*` theme variables so your game matches the site (see [CONTRIBUTING.md](../CONTRIBUTING.md#styling)).

### 7. Add an icon: `wwwroot/icon.svg`

- Square artwork (e.g. `viewBox="0 0 120 120"`) that fills the whole square. The platform rounds the corners for you.
- Files in your project's `wwwroot` are served at `_content/NetGames.Games.MyGame/...`.
- If Visual Studio won't show the empty `wwwroot` folder, create the file from the terminal:
  ```powershell
  New-Item src/Games/NetGames.Games.MyGame/wwwroot/icon.svg -ItemType File
  ```

### 8. Register the game

```powershell
dotnet sln add src/Games/NetGames.Games.MyGame/NetGames.Games.MyGame.csproj
dotnet add src/NetGames.Web/NetGames.Web.csproj reference src/Games/NetGames.Games.MyGame/NetGames.Games.MyGame.csproj
```

In `src/NetGames.Web/Program.cs`, add the `using` at the top and one line in the games section:

```csharp
using NetGames.Games.MyGame;
```
```csharp
// ---------- Games: one line per installed game ----------
builder.Services.AddGame<GuessTheNumberModule>();
builder.Services.AddGame<MyGameModule>();
```

### 9. Run it

Because you've added a new project and new static files, do a clean build first: close the solution, delete all `bin` and `obj` folders, then rebuild. Press **F5**, open **Games**, and your game appears in the library.

---

## Good practice

- **Start a match on a user action, never in `OnInitialized`.** Game components are rendered without prerendering, but a "Start" button also makes the intent clear, and avoids counting matches the player never really played.
- **Report every player.** `CompleteMatchAsync` needs exactly one `GameResult` per player in the match, and none of them can be undecided.
- **Results are trustworthy** because your game's code runs on the server, so players can't fake a win by editing the page. Keep it that way: don't take outcomes from JavaScript.
- **Keep state in your component and your logic class.** Each player's browser tab gets its own instance.
- **Don't inject Application or Infrastructure services.** Everything you need is on `Session`. If you need something new from the platform, propose an addition to `IGameSession` in a separate PR.
- **Use `Score`** if your game has points. It's stored with the result, ready for future "high score" boards.

## Multiplayer

The contract already supports multiple players: pass several player IDs to `StartMatchAsync` and one result per player to `CompleteMatchAsync`. What's still to come is a **lobby system** for players on different devices to find and join each other's games. Until then, design multiplayer games so the logic class can handle several players, and keep the solo or hot-seat version working.

---

## Checklist before opening your PR

- [ ] Branch named `game/<your-slug>`
- [ ] Unique slug that follows the rules above
- [ ] Game logic in a plain C# class, separate from the component
- [ ] Main component starts with `@inherits GameComponentBase`
- [ ] `StartMatchAsync` called on a user action; `CompleteMatchAsync` called once with a result for every player
- [ ] Icon at `wwwroot/icon.svg`, with `IconUrl` pointing to it
- [ ] Project added to the solution, referenced by Web, and registered with `AddGame<...>()` in `Program.cs`
- [ ] Styles use the `--ng-*` theme variables
- [ ] Builds with no warnings, and CI is green
