# PatternGen VSIX — build and install

This is a local Visual Studio 2022 extension that wraps the PatternGen HTTP backend. The extension adds a **Tools → PatternGen: Generate from Model…** command and a tool window where you paste a JSON model, see the generated files, and write them into the active project.

## Requirements

- Windows 10 or 11
- **Visual Studio 2022** (Community, Professional, or Enterprise), **17.0 or later**
- The **Visual Studio extension development** workload (installed via the VS Installer; brings the VSSDK and `MSBuild.exe` from `MSBuild\Current\Bin`)
- The backend already running — in another terminal:
  ```
  dotnet run --project src/PatternGen.Api
  ```
  It listens on `http://127.0.0.1:5020` (from `launchSettings.json`), which is also the extension's default backend URL.

The extension targets `[17.0, 18.0)` — it will **not** install into VS 2019 or 2017.

---

## 1. Build the `.vsix`

The VSIX project (`src/PatternGen.Vsix`) is intentionally **not** part of `PatternGen.sln` so `dotnet build` stays cross-platform. Build it separately with MSBuild from a Windows shell that has the VS 2022 MSBuild on `PATH`.

### Option A — Developer PowerShell for VS 2022 (recommended)

Open **Developer PowerShell for VS 2022** from the Start menu, then:

```powershell
cd D:\PatternGen
msbuild src\PatternGen.Vsix\PatternGen.Vsix.csproj /restore /p:Configuration=Release
```

### Option B — call MSBuild by full path

Any shell works if you call `MSBuild.exe` by its full path:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
    src\PatternGen.Vsix\PatternGen.Vsix.csproj /restore /p:Configuration=Release
```

(Replace `Community` with `Professional` or `Enterprise` to match your edition.)

### Expected output

```
PatternGen.Vsix -> ...\src\PatternGen.Vsix\bin\Release\PatternGen.Vsix.dll
PatternGen.Vsix -> ...\src\PatternGen.Vsix\bin\Release\PatternGen.Vsix.vsix
```

The `.vsix` is about 29 KB. The build emits a handful of `VSTHRD010`/`VSSDK006`/`VSSDK007` **warnings** about main-thread assertions and null checks — they're analyzer suggestions, not errors, and don't block install.

If restore fails on the pinned `Microsoft.VSSDK.BuildTools` version, bump the `<PackageReference>` version in `src/PatternGen.Vsix/PatternGen.Vsix.csproj` to a newer `17.x` release.

---

## 2. Install the `.vsix` into Visual Studio 2022

**Close every running Visual Studio instance first** — VSIX Installer applies changes while VS is closed and will refuse (or just defer) if it's open. ([Microsoft docs](https://learn.microsoft.com/en-us/visualstudio/ide/finding-and-using-visual-studio-extensions?view=vs-2022#install-extensions-without-using-extension-manager): *"Your changes are scheduled. The modifications will begin when Microsoft Visual Studio is closed."*)

### Install (one of these)

- **Double-click `PatternGen.Vsix.vsix`** in Explorer, **or**
- Right-click the file → **Open**, **or**
- Select the file in Explorer and press **Enter**.

Any of these launch the **VSIX Installer**. In the dialog:

1. Confirm the target VS edition(s) — the installer lists every installed VS 2022 instance that matches the manifest's install target.
2. Click **Install**.
3. Wait for *"Install Complete."* and click **Close**.

If VS asks for admin elevation (writing into the shared install dir), accept it. Per-user install goes to `%LocalAppData%\Microsoft\VisualStudio\<version>\Extensions\` and does not require admin ([anatomy of a VSIX package](https://learn.microsoft.com/en-us/visualstudio/extensibility/anatomy-of-a-vsix-package?view=vs-2022#installation-location)).

### What the installer actually does

It unpacks the `.vsix` (which is a ZIP with:

- `extension.vsixmanifest`
- `[Content_Types].xml` (Open Packaging Conventions)
- `PatternGen.Vsix.dll`, `.pkgdef`
- `PatternGen.Contracts.dll` (`PatternGen.Vsix.dll` references this)
- `manifest.json`, `catalog.json`

) into the per-user Extensions folder, then updates the VS extension cache the next time `devenv.exe` starts.

---

## 3. Confirm the extension loaded

1. Launch **Visual Studio 2022**.
2. Open any C# project (or create a scratch Console App).
3. **Extensions → Manage Extensions** → **Installed** tab → look for **PatternGen** in the list. If it appears, install succeeded. (If it shows under **Pending**, VS still needs to restart once more.)
4. **Tools** menu → you should see **PatternGen: Generate from Model…** near the bottom.

Clicking the command opens the **PatternGen** tool window with three tabs: *Model (JSON)*, *Preview*, *Diagnostics*.

---

## 4. Point the extension at the backend

1. **Tools → Options → PatternGen → Backend**.
2. Set:
   - **Backend base URL** — default `http://127.0.0.1:5020`, matching the API's default launch profile. Change it only if you start the API with a different `ASPNETCORE_URLS`.
   - **Generated files folder** — default `Generated`. Regenerated files go to `Generated/<Pattern>/` and are overwritten each time; scaffolds go to `<Pattern>/` and are written only if no file of that name exists yet.
   - **Request timeout (seconds)** — default `60`.
3. **OK**.

In another terminal, make sure the API is running:

```powershell
cd D:\PatternGen
dotnet run --project src/PatternGen.Api
```

---

## 5. Smoke test

With a C# project open in VS and the API running:

1. **Tools → PatternGen: Generate from Model…**
2. In the tool window, click **Load JSON…** and pick `samples/order-observer.model.json`.

   > The sample is a *model-only* JSON (what the extension sends as the `model` field). The sibling `samples/order-observer.request.json` is the full HTTP request (model + project context) — don't load that one.

3. Click **Generate**. The *Preview* tab lists two files (`Order.Observable.cs`, `IObserver.cs`); the status bar shows file count and diagnostic count.
4. Click **Write files**. The two files appear under your project in Solution Explorer.

If generation fails, the *Diagnostics* tab shows the `PGxxxx` / `CSxxxx` entries returned by the backend. Nothing is written to disk on failure.

---

## 6. Uninstall or disable

Per Microsoft's [Extension Manager docs](https://learn.microsoft.com/en-us/visualstudio/ide/finding-and-using-visual-studio-extensions?view=vs-2022#uninstall-or-disable-an-extension):

1. **Extensions → Manage Extensions → Installed**.
2. Select **PatternGen**.
3. Click **Uninstall** (removes it) or **Disable** (keeps the files but doesn't load it).
4. **Close VS** so the change applies, then reopen.

VSIX-based extensions like this one can be either disabled or uninstalled — MSI-based ones can only be uninstalled.

---

## 7. Troubleshooting

**"The extension does not appear after install."**
Make sure you closed all VS instances during install and started a fresh `devenv.exe` afterward. If **Manage Extensions** still doesn't list it, check the per-user Extensions folder:
`%LocalAppData%\Microsoft\VisualStudio\17.0_<instance-id>\Extensions\` — there should be a `PatternGen` subfolder with the DLLs.

**"VSIX Installer says the extension is not applicable to any installed products."**
The extension targets `Microsoft.VisualStudio.Community | Pro | Enterprise, [17.0, 18.0)`. It won't install into VS 2019 (16.x), VS 2017 (15.x), or VS Code. Confirm your edition in **Help → About Microsoft Visual Studio**.

**"MSBuild says 'Cannot find Microsoft.VsSDK.targets'."**
You're not in a Developer shell. Either open **Developer PowerShell for VS 2022** or use Option B (full MSBuild path) above. The VSSDK targets ship inside the `Microsoft.VSSDK.BuildTools` NuGet package pulled by `/restore`, and they load via the `<Import …Microsoft.VsSDK.targets>` at the bottom of the csproj.

**"The command runs but every request fails with 'connection refused'."**
The backend isn't running or the URL in **Tools → Options → PatternGen → Backend** doesn't match the API's actual URL. Confirm by browsing to `<base-url>/health` — it should return `{"status":"ok"}`.

**"Write files fails with 'project not found'."**
The extension writes into the first project returned by DTE's `ActiveSolutionProjects` (what you've selected in Solution Explorer), or the first project in the solution. Click a project node in Solution Explorer before clicking **Write files**.

**"Need to see what went wrong inside the extension."**
Launch the extension in VS's Experimental Instance for a clean, loggable session:
```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\devenv.exe" /rootsuffix Exp
```
The csproj's `StartAction` is already configured for this; pressing **F5** on the VSIX project in VS does the same thing.

---

## 8. What this VSIX actually ships

The `.vsix` is an OPC-formatted ZIP with:

| File | Purpose |
|---|---|
| `extension.vsixmanifest` | VSIX metadata — identity, display name, install targets (`[17.0, 18.0)`), prerequisites (`Microsoft.VisualStudio.Component.CoreEditor`), asset list |
| `[Content_Types].xml` | OPC content-type map (required by the Open Packaging Conventions standard) |
| `PatternGen.Vsix.dll` | The AsyncPackage, menu command, tool window, services (DTE-based project collector + HTTP backend client + file writer) |
| `PatternGen.Vsix.pkgdef` | Generated from `[Provide*]` attributes — the registration entries VS reads to discover the package, menus, tool window, and options page |
| `PatternGen.Contracts.dll` | DTOs shared with the backend (serialized via `Newtonsoft.Json`, which VS 2022 ships in `PrivateAssemblies`) |
| `manifest.json`, `catalog.json` | VSIX v3 catalog metadata the installer uses |

No `System.Text.Json` is bundled — the VSIX uses `Newtonsoft.Json` so it can rely on the copy VS 2022 already loads, keeping the package small and avoiding runtime binding issues.
