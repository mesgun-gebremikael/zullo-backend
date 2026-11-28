# Notification language and installation ownership

New clients send the selected **app** locale in the authenticated versioned
`POST /me/device-token` request. A manual selection sends a supported catalog code, e.g. `locale: "es"`.
Automatic mode sends `locale: "system"`, clears the stored override and lets
Android/iOS choose their native localized resources (English default). This
continues following the phone language even if it changes while the app is closed. Chinese
script tags accept both `zh_Hant` and `zh-Hant`; the database stores canonical
hyphen tags. Arbitrary region/unknown tags are rejected: clients must resolve
against the ready app catalog before registering.

The nullable `PushInstallations.Locale` column is additive. Apply the checked-in
EF migration during an approved backend deployment before serving this code.
No production migration has been run by this review. Old clients without a locale
remain compatible and initially use Android/iOS localized resource keys.

Every locale update reserves a **new installation version**. Reusing a version
with a different locale returns the same stale/conflict protection as changing a
token; an identical request remains idempotent. Omitting locale for an existing
same-owner binding preserves its locale; explicit `system` clears it. Ownership changes without an explicit
locale, logout, account closure and displaced bindings clear it. No previous
account's choice is inherited.

Notification delivery resolves locale only for the exact recipient/token binding
while callers hold the existing ownership/token lease. Known app locales use
explicit translated Android/APNs alert text; no app locale uses the existing
native OS localization keys. Match/message/Superlike copy stays generic: no
sender name, message text or photo is added to OS alerts or push data.

`tools/generate_push_localizations.py ../zullo-frontend` generates the backend
catalog from the same four canonical Flutter notification keys used by the native
resource generator. Run with `--check` when both repositories are available;
regenerate after any notification translation changes. There is no runtime
translation request, paid translation service or fallback to unrelated user data.
Native delivery, language changes while offline/terminated, APNs/FCM behavior and
physical phone permission settings remain device-test requirements. A language
change cannot recall an OS notification already queued or delivered.

Automated coverage: registration locale persistence/normalization and validation,
stale version rejection, ownership changes, omitted-field compatibility, logout,
exact-recipient lookup, translated message/match/Superlike payloads and legacy
native-resource behavior. No real notification was sent during these tests.
