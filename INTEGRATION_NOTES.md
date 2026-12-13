# Integration notes

This branch combines `fork/master` (3klabs-dev/JavaMaster) with the original
`integration/tri` line (annptrcsxia/JavaMaster).

## What was chosen

- The fork is the base because it has the newer backend, server-backed
  profile/notifications/onboarding, deck study sessions, row locks, tests, and
  the shared lesson engine.
- The old localStorage Lesson 1, the hardcoded Study Deck page, and the
  localStorage notification/profile/onboarding code were not kept.
- The friend branch's deck-card validation was ported into the fork's
  JSON-backed `DecksController`.
- The friend branch's optional Practice compiler was kept, but it is disabled
  by default. See `README.md` â†’ "The Practice compiler (optional)".
- Old friend-only pages, legacy compiler-era controllers/tables, PNG/GIF media
  that was replaced by WebP, and the two incompatible deck migration chains
  were removed.

## Database

The migration history is now the fork chain plus these migrations:

- `20261205081916_AddFriendlyErrorRules`
- `20261212181751_AddAccounts`
- `20261212182028_AddDeckArchive`
- `20261213082202_AddDeckLifetimeRewards`

The accounts, archive, and reward work is on `integration/tri` and is based on
the newer `fork/master` accounts plus the upstream archive/leaderboard UI.

Do **not** reuse a database that was created by either old branch. The two old
chains created different `Decks` schemas. For a clean run:

```bash
dotnet ef database update
dotnet run --project JavaMaster.Api.csproj --launch-profile http
```

The app creates/seeds a fresh database on startup. If you have local data you
care about, export it first; this branch intentionally does not merge the old
`DeckCards` table into the fork's JSON `Cards` column automatically.

## Tests

```bash
dotnet test tests/JavaMaster.Api.Tests/JavaMaster.Api.Tests.csproj
```

Expected: 98 passing tests.


