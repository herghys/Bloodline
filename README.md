# Bloodline (Blazor WebAssembly)

A zero-database, browser-only Family Tree Builder built with **C# / Blazor WebAssembly (.NET 11)**.

## Features
- Add, edit, and delete people with names, gender, birth/death dates, and notes.
- Link **spouses/partners** and up to **2 parents** per person.
- Quick-add buttons (`+ Child`, `+ Spouse`, `+ Parent`) directly on selected cards.
- Automatic generation layout with SVG connector lines.
- Pan (drag background) and zoom (mouse wheel or toolbar buttons).
- Save and open compressed **`.ftree`** files (including style/theme, portraits, flags, and multiple partners). Also opens legacy `.json` files.
- Instant **EN / ID** localization using `.resx` files with zero reload.
- Switch between **Royal** (horizontal archival plaques) and **Modern** (vertical portrait cards) themes.

## Run Locally
```powershell
cd D:\CSharpProject\FamilyBuilder
dotnet run
```

## Deploy to GitHub Pages
1. Push this folder to a GitHub repository.
2. In GitHub repo **Settings → Pages → Source**, select **GitHub Actions**.
3. The included workflow (`.github/workflows/deploy.yml`) publishes the static app, sets `<base href="/<repo-name>/" />`, adds `.nojekyll`, and deploys automatically.

## Deploy to Vercel
- Build command: `dotnet publish -c Release -o release`
- Output directory: `release/wwwroot`
- Note: Vercel's default Linux build image may need a small install script for .NET 11 if not pre-installed, so **GitHub Pages** is usually the smoothest zero-config option for Blazor WASM.
