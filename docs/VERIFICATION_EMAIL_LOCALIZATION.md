# Verification email localization

The frontend supplies the resolved, supported app language on both registration and resend. An explicit app selection takes precedence over the phone language; unsupported phone languages resolve to English. The email endpoint accepts a supported catalog code (`zh_Hant` or `zh-Hant`, for example). Unlike push registration, `system` is not an email locale: the server cannot inspect the recipient's phone settings.

Registration and resend requests accept an optional `locale`. Missing locale preserves backward compatibility with older clients and uses English. An unknown supplied locale is rejected before reserving a challenge or contacting SMTP. Resend uses the current request language so changing language between attempts changes the next email; no locale column or migration is necessary for email challenges.

`tools/generate_email_localizations.py ../zullo-frontend` generates the forty-language body catalog from the canonical `verificationEmailBody` ARB key. `--check` rejects drift. The subject remains language-neutral (`ZULLO · code`), the body is UTF-8 plain text, and `Content-Language` identifies the actual resolved template language. Only the ephemeral six-digit verification code is substituted. No user-authored content or provider diagnostics are translated.

Tests use the existing in-memory SMTP transport seam; no external email is sent. They cover Spanish, Arabic, Traditional Chinese, old/unknown sender fallback, all forty complete templates, registration/resend language changes, invalid API locales and unchanged delivery/timeout/TLS safeguards. Passing them verifies code behavior and reviewed template presence, not inbox delivery or independent native-speaker certification.

SMTP/provider/domain configuration remains paused. Nothing in this change enables SMTP, creates credentials, sends customer mail or bypasses verification. A real configured provider and inbox tests remain required before registration can be opened for new accounts.
