# Release Notes

## Important Notes Before Update

- Reverse proxy deployments: verify the trusted proxies/networks configured via `ReverseProxy:KnownProxies` or `ReverseProxy:KnownNetworks`; forwarded headers are now ignored without an explicit trust configuration, and the new per-client-IP login rate limit can otherwise group all users under the proxy address (issue #658).

## What's New

- Security: `POST /api/auth/login` is rate-limited per client IP (30 requests per 30 seconds by default, configurable via `RateLimiting:AuthLogin:*`); once the limit is exceeded, the API returns HTTP 429 with `Err_LoginRateLimited` before password verification, and the login page shows a localized temporary error message (issue #658).

## Wichtige Hinweise vor dem Update

- Reverse-Proxy-Deployments: die über `ReverseProxy:KnownProxies` bzw. `ReverseProxy:KnownNetworks` konfigurierten vertrauenswürdigen Proxys/Netzwerke prüfen; ohne explizite Trust-Konfiguration werden Forwarded Headers jetzt ignoriert, und das neue Client-IP-basierte Login-Rate-Limit kann sonst alle Benutzer unter der Proxy-Adresse bündeln (Issue #658).

## Neuerungen

- Sicherheit: `POST /api/auth/login` wird pro Client-IP ratenlimitiert (standardmäßig 30 Requests je 30 Sekunden, konfigurierbar über `RateLimiting:AuthLogin:*`); oberhalb des Limits antwortet die API bereits vor der Passwortprüfung mit HTTP 429 und `Err_LoginRateLimited`, und die Login-Seite zeigt eine lokalisierte temporäre Fehlermeldung (Issue #658).
