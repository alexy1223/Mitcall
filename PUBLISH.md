# Publikacja repozytorium MitCall

Pliki projektu, konfiguracja repozytorium Dalamud i workflow wydania są przygotowane lokalnie. Gałąź `main` i tag `v0.1.0` nie zostały jeszcze wysłane do GitHuba, ponieważ środowisko Codex nie uzyskało dostępu do Git Credential Managera.

Otwórz PowerShell poza terminalem Codex w tym katalogu i wykonaj:

```powershell
git push -u origin main
git push origin v0.1.0
```

Jeśli Git Credential Manager zapyta, zaloguj się do GitHuba. Drugi push uruchomi GitHub Actions, które zbuduje ZIP, utworzy GitHub Release i zaktualizuje `pluginmaster.json`.

Gdy workflow zakończy się powodzeniem, dodaj w ustawieniach Dalamud ten adres:

```text
https://raw.githubusercontent.com/alexy1223/Mitcall/main/pluginmaster.json
```
