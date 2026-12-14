# Windows packaging

How the WinAppSDK head becomes the `.msixbundle` that goes to the Microsoft Store.

## Building a Store package

Actions → **Build Windows Packages** → Run workflow. The artifact `MartinZikmund_<version>` holds one unsigned
`MartinZikmund_<version>.msixbundle` with the x64 and ARM64 packages. Upload that file in Partner Center under
*Packages*.

The workflow also runs on pushes to `release/v*` and on pull requests that touch the packaging files.

The bundle is unsigned on purpose: the Store signs every package itself.

## Building it locally

```bash
dotnet publish src/app/MZikmund.App/MZikmund.App.csproj -c Release -f net11.0-windows10.0.26100 \
  -r win-x64 -p:Platform=x64 -p:GenerateAppxPackageOnBuild=false
dotnet publish src/app/MZikmund.App/MZikmund.App.csproj -c Release -f net11.0-windows10.0.26100 \
  -r win-arm64 -p:Platform=ARM64 -p:GenerateAppxPackageOnBuild=false

cd src/app/MZikmund.App
winapp package bin/Release/net11.0-windows10.0.26100/win-x64/publish \
               bin/Release/net11.0-windows10.0.26100/win-arm64/publish \
  --manifest obj/x64/Release/net11.0-windows10.0.26100/win-x64/unoresizetizer/m/Package.appxmanifest \
  --exe MZikmund.App.exe --no-sign --output MartinZikmund.msixbundle
```

`winapp run <publish folder> --manifest <same manifest> --exe MZikmund.App.exe --on sandbox --detach` registers and
starts the layout in Windows Sandbox, which is the quickest way to check a Release build.

Things that are easy to get wrong:

- `-p:Platform` has to go with `-r`, or the build fails with `NETSDK1032`.
- Run `winapp package` **from the project folder**. It reads the restored package list of the project in the current
  directory to add the `Microsoft.WindowsAppRuntime.2` dependency. From anywhere else it leaves the dependency out
  without a warning, and the installed app dies at startup with `REGDB_E_CLASSNOTREG`. The workflow fails the build
  if a package in the bundle lacks the dependency.
- Pass the **generated** manifest under `obj/`. The checked-in `Package.appxmanifest` says `Version="0.0.0.0"`.
- Don't pass `-p:TargetFrameworks`: it also reaches the `net11.0` shared projects and breaks their restore
  (`NETSDK1005`). CI passes `-p:AppTargetFrameworks=<tfm>` instead, which only the two app projects read, so the
  job needs no Android, iOS or WASM workload.

## Identity and version

| Manifest value | Value | Where it comes from |
|---|---|---|
| `Identity/@Name` | `5143MartinZikmund.MartinZikmund` | `Package.appxmanifest` |
| `Identity/@Publisher` | `CN=5EDFBB6C-AD5D-4B76-B479-1C5F44017714` | `Package.appxmanifest` |
| `PublisherDisplayName` | `Martin Zikmund` | `Package.appxmanifest` |
| `Identity/@Version` | `X.Y.Z.0` | Nerdbank.GitVersioning, through `SetNbgvVersionForUnoWindows` in `src/Directory.Build.targets` |

The first three must match Partner Center's *Product identity* page exactly, and the Store rejects a version whose
fourth part is not `0`. The workflow checks all four before it packs anything.

`version.json` sets the major and minor version; the third part is the git height, so every commit on `main` gets a
higher version than the last one.

## Package size

| Setting | Why |
|---|---|
| `PublishTrimmed` with `TrimMode=partial` (publish profiles) | Full trimming removes what XAML reaches at runtime and the app dies on startup. |
| `PrunePackageReference` for Windows ML (`MZikmund.App.csproj`) | `onnxruntime.dll` and `DirectML.dll` are ~40 MB per architecture and nothing uses them. Remove the prunes if the app ever uses Windows ML. |

The Windows App Runtime is not in the package: `winapp package` adds it as a framework dependency and the Store
installs it. Measured in December 2026: x64 32 MB, ARM64 31 MB, bundle 64 MB.

A Debug build doesn't trim, so a trimming problem only shows up in a Release package. The workflow's `smoke` job
takes the x64 package out of the bundle, registers it next to the Windows App Runtime, starts it and fails if the
app isn't running 20 seconds later.

## Related

- [store-listing.md](./store-listing.md): the Store listing text.
- [store-art.md](./store-art.md): how the Store screenshots and images are made.
