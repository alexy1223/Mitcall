# Publishing MitCall

The English UI, free overlay positioning, transparent locked display, preview mode, and release workflow are prepared locally. Push the updated branch and new `v0.1.4` tag to publish this version.

Open PowerShell outside the Codex terminal in this directory and run:

```powershell
git push -u origin main
git push origin v0.1.4
```

If Git Credential Manager prompts you, sign in to GitHub. The second push triggers GitHub Actions to build the ZIP, create a GitHub Release, and update `pluginmaster.json`.

After the workflow succeeds, add this URL in Dalamud settings:

```text
https://raw.githubusercontent.com/alexy1223/Mitcall/main/pluginmaster.json
```
