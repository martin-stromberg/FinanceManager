# Übersetzte Anforderung

Quelle: GitHub-Issue #652 „security: PBKDF2-Iterationszahl auf aktuelle OWASP-Empfehlung anheben" (martin-stromberg/FinanceManager), aufbereitete Beschreibung vom 2026-12-06.

## Ziel

Die PBKDF2-Iterationszahl des Passwort-Hashers `Pbkdf2IdentityPasswordHasher` wird von 100.000 auf die aktuelle OWASP-Empfehlung für PBKDF2-HMAC-SHA256 (600.000) angehoben. Bestehende Hashes bleiben ohne Datenmigration verifizierbar und werden transparent beim nächsten erfolgreichen Login eines Benutzers auf die neue Iterationszahl migriert (Rehash-on-Login).

## Verarbeitungseinheit

- Passwort-Hashing und -Verifikation in `Pbkdf2IdentityPasswordHasher` (`FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`), genutzt über ASP.NET Identity (`IPasswordHasher<User>`) und intern (`IPasswordHashingService`).

## Auslösende Ereignisse

- Neuanlage/Passwortänderung eines Benutzers → neuer Hash mit 600.000 Iterationen.
- Erfolgreicher Login eines Benutzers mit veraltetem Hash (< 600.000 Iterationen) → automatischer Rehash mit aktuellem Sollwert durch Identity (`SuccessRehashNeeded`).
- Login mit aktuellem oder altem Hash → Verifikation weiterhin erfolgreich bzw. abgelehnt wie bisher.

## Erwartete Wirkung

1. Neu erzeugte Passwort-Hashes tragen mindestens 600.000 Iterationen.
2. Bestehende Hashes mit 100.000 Iterationen bleiben ohne manuelle Migration verifizierbar.
3. `VerifyHashedPassword` meldet bei erfolgreicher Verifikation eines veralteten Hashs `PasswordVerificationResult.SuccessRehashNeeded`, sodass `SignInManager.PasswordSignInAsync` (verwendet in `UserAuthService.LoginAsync`) den Hash automatisch erneuert.
4. Login bleibt im Performance-Zielbereich (< 1 s pro Login auf der Zielhardware); Messung vorher/nachher dokumentiert.
5. Die Entscheidung zu `Mcp:TokenHash:Iterations` ist dokumentiert (Empfehlung: unverändert bei 100.000 belassen, da ≥160-Bit-Token-Secrets und per-request-Verifikation).

## Akzeptanzszenarien

### Happy Path: Neuer Benutzer / Passwortänderung

Ein neuer Benutzer registriert sich (oder ändert sein Passwort). Der gespeicherte Hash hat das Format `pbkdf2|600000|<salt>|<key>` — die Iterationszahl im Hash beträgt 600.000.

### Happy Path: Bestandsbenutzer mit altem Hash

Ein Benutzer mit einem Hash mit 100.000 Iterationen meldet sich mit korrektem Passwort an. Der Login ist erfolgreich. Der gespeicherte Hash wird automatisch durch einen Hash mit 600.000 Iterationen ersetzt (Rehash-on-Login). Ein erneuter Login verifiziert gegen den neuen Hash.

### Fehlerfall: Falsches Passwort

Ein Benutzer mit altem oder neuem Hash meldet sich mit falschem Passwort an → Verifikation schlägt fehl, kein Rehash, bisheriges Fehler- und Lockout-Verhalten unverändert.

### Robustheit: Malformed Hashes

Ungültige Hash-Strings (falsche Segmentzahl, nicht-numerische Iterationszahl, ungültiges Base64) werden weiterhin als Fehlschlag behandelt, ohne Exception.

## Scope-Ausschlüsse

- Keine Änderung an `Mcp:TokenHash:Iterations` (Status: durch Issue-Empfehlung vorgegeben; Entscheidung wird dokumentiert, nicht angehoben). — bestätigt durch die Issue-Beschreibung als Anweisung (Empfehlung der Aufbereitung: unverändert lassen).
- Kein Umstieg auf Argon2id oder andere Hash-Algorithmen (langfristige Option, eigenes Folge-Thema).
- Keine Datenbankmigration, kein Schema- oder Backup-Eingriff (Hash-Format unverändert).

## Offene Punkte der Issue-Beschreibung — Klärung

Die Issue-Beschreibung (Anweisung) enthält drei offene Punkte, die wie folgt entschieden werden:

1. **MCP-Token-Hashes:** Entscheidung gemäß Issue-Empfehlung — `Mcp:TokenHash:Iterations` bleibt unverändert; die Entscheidung wird in `McpOptions`-XML-Doku bzw. Feature-Doku festgehalten.
2. **Testlaufzeiten:** Messung der Hash-Dauer erfolgt; wenn E2E-/Testlaufzeit messbar leidet, wird eine Test-spezifische Reduzierung erwogen — Entscheidung nach Messung, dokumentiert in `test-results.md`.
3. **Zielhardware:** Messung erfolgt auf dem verfügbaren Entwicklungsrechner (Windows, aktuelle CPU); die Dokumentation weist ausdrücklich darauf hin, dass schwächere Zielhardware höhere absolute Werte liefert und der Richtwert < 1 s darauf zu verifizieren ist.

Da die Issue-Beschreibung laut Ereignis-Anweisung die verbindliche Anweisung ist und ihre Empfehlungen eindeutig sind, gelten diese Punkte als geklärt; eine Rückfrage am Issue ist nicht erforderlich.

## Review-Einordnung (aus dem Issue)

Priorität: mittel — Aufwand: XS/S — Empfehlung: S-2. Kontext: Architektur- & Sicherheitsreview 2026-12 (#635, PR #648).
