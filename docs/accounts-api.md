# Accounts, Settings & Notifications — frontend handoff

This is the contract for the account/settings/notification work. The server is
already implemented and tested; this document is what the frontend needs to
build against.

- Base URL in development: `http://localhost:5177` (or the URL printed by
  `dotnet run`).
- All request/response bodies are JSON.
- The app uses an **HTTP-only cookie** named `jm.auth`. JavaScript cannot read
  it, and it is sent automatically by `fetch` on same-origin requests. Do not
  store a token or password in `localStorage`.
- `wwwroot/js/api.js` already has `JM.signup`, `JM.login`, `JM.logout`, and a
  401 handler that redirects to `/pages/Log in page.html` except on public
  pages and auth calls.

---

## Errors

Every failure has this shape:

```json
{ "error": "A message safe to show the learner." }
```

| Status | Meaning |
|---|---|
| 400 | Invalid input (show `error` next to the field) |
| 401 | Not signed in, wrong password, or an invalidated session |
| 404 | The row does not exist or belongs to someone else |
| 409 | Username already taken (sign up) |
| 429 | Rate limited or too many failed logins (3 failures locks the username for 15 minutes); show `error` and pause submits |
| 500 | Unexpected server error (also includes `traceId`) |

> After a password change or account deletion, other browsers get **401** on
> their next request. Treat 401 as "signed out" and redirect to login.

---

## Authentication

### `POST /api/auth/signup`

```json
{ "username": "learner.one", "password": "Passw0rd!" }
```

- Username: 3–30 letters, numbers, `.` or `_`.
- Password: 8–128 chars, at least one letter, one number, one symbol.

**200** — the account is created, starting items are granted, and the player is
signed in (cookie is set):

```json
{
  "user": {
    "username": "learner.one",
    "fullName": "learner.one",
    "email": "learner.one@javamaster.local",
    "coins": 80,
    "onboarded": false
  }
}
```

- **400** invalid username or password policy.
- **409** `{ "error": "That username is already taken." }`
- **429** too many attempts.

After success, redirect to `Onboard.html` (a new account is not onboarded yet).

### `POST /api/auth/login`

```json
{ "username": "learner.one", "password": "Passw0rd!", "remember": false }
```

- `remember`: optional. `true` keeps the cookie for 7 days; `false` is a session
  cookie (still expires server-side after 1 day).
- **200** same `{ user }` shape as sign up, plus the cookie.
- **401** `{ "error": "Invalid username or password." }`
- **429** `{ "error": "Too many failed attempts. Please wait 15 minutes and try again." }`

After success, redirect to `Learn.html` if `user.onboarded` is `true`, otherwise
`Onboard.html`.

### `POST /api/auth/logout`

Clears the cookie. **200**. Safe to call even if already signed out.

### `GET /api/auth/password-policy`

Public. Use this to render the sign-up checklist instead of hard-coding the
rules:

```json
{
  "minLength": 8,
  "maxLength": 128,
  "requireLetter": true,
  "requireNumber": true,
  "requireSymbol": true,
  "rules": [
    "At least 8 characters",
    "At least one letter",
    "At least one number",
    "At least one symbol"
  ]
}
```

---

## Player (`/api/me`)

### `GET /api/me`

Returns the existing player object plus these fields:

```json
{
  "fullName": "Pat",
  "username": "learner.one",
  "email": "learner.one@javamaster.local",
  "hasPassword": true,
  "preferences": {
    "musicOn": true,
    "sfxOn": true,
    "notifSoundOn": true
  }
}
```

- Use `username` for the **login name** in Settings.
- Use `fullName` for the **display name**.
- `hasPassword` is `false` for accounts that do not use a password; hide the
  change-password UI in that case.

### `PATCH /api/me/preferences`

Send only the fields that changed:

```json
{ "musicOn": false, "notifSoundOn": false }
```

**200** with all three:

```json
{ "musicOn": false, "sfxOn": true, "notifSoundOn": false }
```

Replace the `localStorage` sound toggles with this endpoint.

### `POST /api/me/username`

```json
{ "currentPassword": "Passw0rd!", "newUsername": "new.learner" }
```

- **200** `{ "username": "new.learner", "fullName": "Pat", "email": "...", "message": "Username changed. Other devices were signed out." }`
- **400** invalid username or the same username.
- **401** wrong current password.
- **409** username already taken (case-insensitive).
- **429** rate limited.

This is the **login username**, not the display name. The current browser is
re-signed in with the new name; other browsers are signed out. The display name
is still changed with `PATCH /api/me/profile`.

### `POST /api/me/password`

```json
{ "currentPassword": "Passw0rd!", "newPassword": "NewPassw0rd!" }
```

- **200** `{ "message": "Password changed. Other devices were signed out." }`
- **400** weak/same password (show `error`).
- **401** wrong current password.
- **429** rate limited.

The current browser is re-signed in automatically, so **do not redirect** after
success. Other browsers/devices are signed out.

### `POST /api/me/delete`

```json
{ "password": "Passw0rd!" }
```

- **200** `{ "deleted": true }` — the cookie is cleared.
- **401** wrong password.
- **429** rate limited.

Deletion is a **soft delete + anonymize**: the username is freed, personal
fields and notifications are removed, owned decks become private, and the
player no longer appears on leaderboards. Always show a confirmation dialog
before calling this. Redirect to the login page on success.

### `PATCH /api/me/profile`

Existing endpoint for the **display name**, school, grade, and avatar:

```json
{ "fullName": "Pat", "school": "Example High", "grade": "10" }
```

This does **not** change the login username. Label the Settings field
"Display name", not "Username". Use `POST /api/me/username` for the login name.

---

## Notifications

### `GET /api/notifications`

```json
{
  "unread": 2,
  "notifications": [
    {
      "id": 41,
      "message": "You finished Java Basics 1. +15 XP, +8 coins.",
      "icon": "🎉",
      "type": "deck",
      "isRead": false,
      "createdAt": "2026-12-12T10:15:00Z"
    }
  ]
}
```

Returns at most the newest 50. Group/sort client-side if needed.

### `POST /api/notifications/read`

Marks everything read. **200** `{ "unread": 0 }`.

### `POST /api/notifications/{id}/read`

**200** `{ "id": 41, "isRead": true, "unread": 1 }`

### `POST /api/notifications/{id}/unread`

**200** `{ "id": 41, "isRead": false, "unread": 2 }`

### `DELETE /api/notifications/{id}`

**200** `{ "deleted": 41, "unread": 1 }`

`read`/`unread`/`delete` on a notification you do not own returns **404**.

### `DELETE /api/notifications`

Clears everything. **204**.

Use the returned `unread` to refresh the bell badge instead of recounting.

---

## Deck rewards

### `POST /api/decks/{id}/complete`

```json
{ "sessionId": "..." }
```

The server calculates accuracy from the study session; the browser never sends
a score.

| Accuracy | Reward |
|---|---|
| 90–100% | 120 XP + 30 coins |
| 80–89% | 90 XP + 22 coins |
| 60–79% | 60 XP + 15 coins |
| Below 60% | No pass |

- Minimum **5 cards and 2 different question types** to pay.
- Own decks are allowed.
- A replay pays only the difference up to 120/30.
- No daily reset and no daily cap.

Response fields include `accuracy`, `reason`, `xpEarned`, `coinsEarned`,
`paidXp`, `paidCoins`, `fullXp`, `fullCoins`, and `bestAccuracy`.

`reason` is one of `first-clear`, `top-up`, `already-full`, `too-small`, or
`no-change`.

---

## Deck leaderboard (already built)

### `GET /api/decks/{id}/leaderboard`

```json
{
  "entries": [
    {
      "rank": 1,
      "name": "Pat",
      "avatar": "/avatars/Avatar 3.png",
      "rankName": "Rising",
      "rankIcon": "/rank titles/rising.png",
      "accuracy": 92,
      "isYou": false
    }
  ],
  "you": { "rank": 4, "name": "Lee", "accuracy": 80, "isYou": true },
  "players": 12
}
```

- `entries` is the top 10.
- `you` is your row even when it is outside the top 10 (or `null`).
- **404** if the deck is private and you are not its owner.

---

## UI checklist

### Login page
- Keep the button **disabled** until username and password are non-empty, and
  show a small hint explaining why.
- Disable it while the request is in flight.
- Show `error` from 400/401/429 inline; do not clear the form on failure.
- On 401/429, keep the password field focused for a retry.

### Sign up page
- Load `GET /api/auth/password-policy` once and render the rules.
- Update the checklist on every `input` event; animate the check marks.
- Require confirm-password match and the terms checkbox.
- Disable **Create account** until username, password, confirm, and terms are
  all valid, and show a short reason while disabled.
- Show 409 next to the username field.

### Logout
- Show a confirmation modal ("Log out of Java Master?").
- On confirm, call `POST /api/auth/logout`, clear `loggedInUsername`, then go to
  the login page.
- Do not log out without confirmation.

### Settings
- Account: show the login `username` with a Change action that asks for the
  current password. Keep `fullName` as **Display name** and edit it on the
  Profile page.
- After a username change: stay on the page and show success; other browsers
  are signed out.
- Password: current + new + confirm, reuse the same checklist component.
- Sound: load from `me.preferences`, save with `PATCH /api/me/preferences`.
- Danger zone: Delete account with a confirmation that requires the password.
- After password change: stay on the page, show success, do not redirect.
- After delete: redirect to login.

### Notifications
- Show the unread pill and bell badge from `unread`.
- Per card: mark read/unread and delete, using the returned `unread` to update
  the badge.
- Empty state: "All caught up" with a bell icon and a link back to Learn.
- Clear all: keep the existing confirmation modal.
- Filter tabs (All/Unread) and date grouping can be done entirely client-side.

---

## Quick test plan

1. Sign up, confirm `/api/me` returns your `username`.
2. Save a preference, refresh, confirm it persisted.
3. Sign in from a second browser profile. Change the login username in the
   first with the current password. The old name should fail and the new name
   should work; the second profile should get a 401 on its next click.
4. Change the password in the first browser; the second should still be signed
   out.
5. Buy an item (creates a notification), mark it read, unread, delete it.
6. Delete the account; confirm login fails and the username can be used again.

## Known limitations
- Password reset by email is **not** implemented; the "Forgot password?" link
  should stay disabled or explain that it is coming.
- Notifications are capped at 50 and have no server-side paging/filtering.
