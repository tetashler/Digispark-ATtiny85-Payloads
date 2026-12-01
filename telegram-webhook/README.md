# telegram-webhook — the relay end of the Digispark payloads

Small Flask service that sits between a flashed Digispark and Telegram. The device POSTs to it; it
forwards the POST to `api.telegram.org` under the operator's bot token.

Nothing here is specific to one payload — it takes a JSON report from the Wi-Fi Password Grabber and a
`multipart/form-data` archive upload from the Google Exfiltrator, and it also serves the Google
Exfiltrator's script and helpers so the device only types a short bootstrap.

---

## Deploy

Any Python host works. On Render: point a Web Service at this folder, set the two environment
variables, and use the `Procfile` as-is.

| Variable | Purpose |
|---|---|
| `TELEGRAM_BOT_TOKEN` | the bot token, from BotFather — **also the route token**, see below |
| `TELEGRAM_CHAT_ID` | the chat captures land in; may be overridden per run |

`GET /` reports `token=set` / `chat=set` without printing either value. Hit it after a deploy — it is
the only quick way to tell a config fault from a device fault.

---

## Routes

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/` | health, plus the config flags |
| `GET` | `/<TOKEN>` | the Google Exfiltrator script |
| `GET` | `/<TOKEN>/<name>.ps1\|.cs` | one of its helpers |
| `POST` | `/<TOKEN>` | report or upload, chat id from `TELEGRAM_CHAT_ID` |
| `POST` | `/<TOKEN>/<CHAT_ID>` | same, explicit chat — what the Wi-Fi grabber types |
| `POST` | `/<TOKEN>?chat_id=<CHAT_ID>` | same, for hand testing |

The token and the API token are the same value, which is why the device carries the bot token in the
URL path. `GET` requests are checked and answer `403` on a bad token; a bad token on `POST` is only
logged, so that a route typo does not lose a capture the device has no way to resend.

---

## Chat id resolution

Most specific source first: the path, then the `chat_id` form field (multipart upload), then the
`chat_id` query parameter, then `chat_id` in a JSON body, then `TELEGRAM_CHAT_ID`.

The path comes first because a JSON POST has no form body, and `request.form` stays **empty** for one —
a form-only lookup silently falls through to the default no matter what the device sends.

---

## Body handling

A JSON report is rendered one record per line and forwarded with `sendMessage`. A batch longer than
Telegram's 4096-character cap is split on line boundaries into several messages. A `file` part is
forwarded with `sendDocument` and a caption.

Both a JSON object and a JSON array are accepted. `ConvertTo-Json` in the Wi-Fi grabber emits a bare
object for one saved profile and an array for several, so the array is the common case, not the edge.

Anything missing — no token, no chat id — is logged as `Dropped: …` rather than swallowed. If a run
goes quiet, the host log says which of the two was empty.

---

## Caveats

- **A bot cannot open a conversation.** Message the bot once from the account that should receive the
  captures before the first run; a chat that has never spoken to it fails with `chat not found`, and
  the device cannot tell that apart from success.
- **The bot's own id is not a chat id.** Sending to it fails with `403 the bot can't send messages to
  the bot`, though `getChat` resolves it happily — so it passes a casual check.
- **`TELEGRAM_CHAT_ID` is a default, not a guess.** If it is unset and the URL carries no id, the
  report is dropped.
- **Plaintext.** Whatever the host can read, Telegram stores as message history.
- **Free Render instances sleep.** The first request after a quiet spell pays a cold start of tens of
  seconds. The request is still in flight, so the capture usually lands eventually, but the grabber's
  seven-second LED budget is long gone and a laptop that sleeps will cut it off. Wake the service with
  a `GET /` before relying on a run.
