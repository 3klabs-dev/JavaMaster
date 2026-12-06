# Contributing workflow

This repository uses three levels of branches:

| Branch | Purpose |
|---|---|
| `master` | Stable branch. Only reviewed, tested work lands here. Owners merge into it. |
| `integration/tri` | Shared integration branch. All day-to-day work is based on this branch. |
| `feature/<name>` | Short-lived branch for one change. Push it to your fork and open a PR. |

## Day-to-day workflow

Always start from the latest integration branch:

```bash
git fetch origin
git switch integration/tri
git pull --ff-only origin integration/tri
```

Create a feature branch:

```bash
git switch -c feature/my-change
```

Make the change and commit it:

```bash
git add .
git commit -m "Describe the change"
```

Push the feature branch to your own fork:

```bash
git push fork feature/my-change
```

Open a pull request:

```text
base:  annptrcsxia/JavaMaster:integration/tri
head:  3klabs-dev/JavaMaster:feature/my-change
```

After the PR is merged, update your local integration branch:

```bash
git switch integration/tri
git pull --ff-only origin integration/tri
```

## Small direct changes

A very small, low-risk fix may be committed directly on `integration/tri`:

```bash
git switch integration/tri
git pull --ff-only origin integration/tri
# edit
git add .
git commit -m "Fix ..."
git push origin integration/tri
```

Anything larger should go through a feature branch and a pull request.

## Rules

- Never push directly to `master`.
- Never force-push `integration/tri` or `master`.
- Do not merge the old `fork/master` history into the integration branch again.
- Base feature branches on `integration/tri`, not on `master`.
- Keep `master` untouched until the integration branch is reviewed and tested.
- Pull requests target `integration/tri`, never `master`.

## Before merging into `master`

1. `dotnet build` must have 0 warnings and 0 errors.
2. `dotnet test tests/JavaMaster.Api.Tests/JavaMaster.Api.Tests.csproj` must pass.
3. Start the app against a **fresh database** and smoke-test the main flows.
4. Do not reuse a database created by an older branch; the deck schema changed.
5. The Practice compiler remains off by default. Enable it only with a JDK and a
   controlled demo environment.

## Database note

The migration history is the fork chain plus `AddFriendlyErrorRules`. A database
created from an older branch may have a different `Decks` schema and cannot be
reused. Use a fresh database or migrate the data deliberately.
