# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Personal website and blog platform built with .NET 11 and Uno Platform. The solution (`MZikmund.slnx`, XML solution format, in repository root) consists of:
- **Web Application** (`src/web/`): ASP.NET Core website with blog, API, and admin features
- **Cross-Platform App** (`src/app/`): Uno Platform mobile/desktop application
- **Shared Libraries** (`src/shared/`): Refit API client (`MZikmund.Api`), shared utilities (`MZikmund.Shared`), DTOs (`MZikmund.DataContracts`)
- **Migration Tools** (`src/tools/`): WinUI 3 legacy content migration tool with OpenAI integration

## Build Commands

### Build Solution
```bash
dotnet restore
dotnet build
```

### Run Web Application
```bash
cd src/web/MZikmund.Web
npm install   # Required first time for frontend dependencies
dotnet run --launch-profile https
# Accessible at https://localhost:7007
```

### Run Uno Platform App
```bash
cd src/app/MZikmund.App
dotnet run -f net11.0-desktop              # Desktop (Windows, Mac, Linux)
dotnet run -f net11.0-windows10.0.26100 --property:Platform=x64    # Windows (WinUI 3); without a platform it fails on the self-contained architecture check
dotnet run -f net11.0-browserwasm          # WebAssembly
dotnet run -f net11.0-android              # Android
dotnet run -f net11.0-ios                  # iOS (requires Mac)
```

### Testing
```bash
dotnet test                                # All tests
dotnet test --filter "FullyQualifiedName~ClassName.MethodName"  # Single test

# Or run specific test project
cd src/web/MZikmund.Web.Core.Tests
dotnet test
```

### Verifying Web App Changes
After making changes to the web application, run the app locally and use the Playwright MCP to verify the changes visually in the browser (navigate to `https://localhost:7007`, take snapshots/screenshots, and confirm the UI renders correctly).

### Database Migrations
```bash
cd src/web/MZikmund.Web

# Apply migrations
dotnet ef database update

# Create new migration (must specify both projects)
dotnet ef migrations add MigrationName -p ../MZikmund.Web.Data -s .

# Remove last migration
dotnet ef migrations remove -p ../MZikmund.Web.Data -s .
```

Migrations must stay backward compatible with the previous release: the staging slot runs `Migrate()` against the production database while the old code still serves traffic. Add columns/tables freely; drop or rename only in a later release, once no deployed code uses them.

### Faster Local Builds
Copy `solution-config.props.sample` to `solution-config.props` and uncomment overrides to limit which platforms Visual Studio/CLI builds (e.g., build only Windows or only WASM).

## Architecture

### Web Application (CQRS with MediatR)

Vertical slice architecture organized by feature domain:

- `MZikmund.Web`: ASP.NET Core host, Razor Pages, controllers, middleware
- `MZikmund.Web.Core`: Business logic in `Features/` (Posts, Categories, Tags, Files, Images, Search)
- `MZikmund.Web.Data`: Entity Framework Core with SQL Server
- `MZikmund.Web.Configuration`: Configuration POCO classes
- `MZikmund.Web.Core.Tests`: xUnit tests with Moq

**Feature pattern** (each domain in `Features/{Domain}/`):
- Commands: `CreatePost`, `UpdatePost`, `DeletePost` with `IRequestHandler` implementations
- Queries: `GetPosts`, `GetPostById`, `GetPostByRouteName`, etc.
- Handlers registered automatically via MediatR assembly scanning

**Controllers** are split into public and admin:
- `Controllers/`: Public endpoints (PostsController, CategoriesController, TagsController, SearchController, SyndicationController)
- `Controllers/Admin/`: Admin endpoints with `[Authorize(Policy = "AdminPolicy")]` (PostsAdminController, CategoriesAdminController, TagsAdminController, FilesAdminController, ImagesAdminController)

**Data layer entities**: `PostEntity`, `CategoryEntity`, `TagEntity`, `PostCategoryEntity`, `PostTagEntity`, `PostRevisionEntity`, `ShortLinkEntity`. Post statuses: `Draft`, `Published`, `Deleted`. A `Published` post with a future `PublishedDate` is scheduled: public queries hide it through `IsPublishedAndVisible` until the date passes, with no background job involved. EF Core Fluent API configurations in `Entities/Configurations/`.

**Key services**: `IMarkdownConverter` (Markdig), `IPostContentProcessor` (image optimization, link handling), `IFeedGenerator` (RSS/Atom/OPML via `Syndication/`), `IBlobStorage` (Azure Blob Storage), `ICache` (in-memory), `IDateProvider` (testable DateTime abstraction).

**Search** (`Features/Search/`): a hand-written in-memory inverted index over published posts, the apps in `AppCatalog`, tags and categories — no search library and no SQL full-text. `SearchIndexStore` holds an immutable `SearchIndex` snapshot; `SearchIndexHostedService` builds it at startup and rebuilds after any command marked `IInvalidatesSearchIndex`. Scheduled posts are indexed and filtered by date at query time. Code (fenced, inline, gist embeds) is deliberately not indexed. Served by `GET api/v1/search`, the `/search` page and the Ctrl+K palette (`Scripts/SearchPalette.ts`).

**Ads** (`Services/Ads/` in Web.Core, `[Ads]` in appsettings): Google AdSense. `InArticleAdPlacer` weaves up to `Ads:InArticle:MaxAds` slots into the rendered post HTML, only between a full paragraph and a heading or another paragraph, never next to code, embeds, images, lists, tables or quotes, and spaced by prose word counts. Only `Post.cshtml.cs` calls it, so previews, embeds and feeds stay ad-free. In post Markdown, `<!-- no-ads -->` opts a post out and `<!-- ad -->` on its own line picks the spot by hand (same safety rules, and it turns automatic placement off for that post). `Scripts/AdSlots.ts` requests each slot just before it scrolls into view and collapses ones that cannot fill. The label must stay "Advertisements": AdSense allows only that or "Sponsored Links".

**Short links** (`Features/ShortLinks/`, `[ShortLinks]` in appsettings): `ShortLinkRedirectMiddleware` runs first in the pipeline and answers every request to the short domain (`ShortLinks:Host`, `mzik.dev`): a slug redirects to its target with the query string carried over, the bare domain to the site, anything unknown to `/link-not-found` on the main site. A link stores either a URL or a `PostId`; post links resolve the post's URL on every click. A post gets its link from the slug sent with the post (`Post.ShortLinkSlug`, saved by `PostShortLinkBehavior` for commands marked `ISavesPostShortLink`); the app's editor requires one for new posts, the API does not, so older app builds keep working. The post page shares the short link when there is one (`GetPostShortLinkQuery`) and never creates it. Handlers use `DatabaseContext` directly, like comments. Managed from the app (Admin > Short links) through `api/v1/admin/shortlinks`. DNS and Front Door setup is in `docs/AzureNotes.md`.

**Middleware**: `ReallySimpleDiscoveryMiddleware` (RSD endpoint), `ShortLinkRedirectMiddleware` (see above), `LegacyUrlRedirectRule` (URL rewriting for old blog URLs).

**Startup** (`Program.cs`): Auto-migrates database, configures CORS policy `"WasmAppPolicy"` for WASM app, JWT Bearer auth with Auth0, Swagger in Development mode.

### Uno Platform App (MVVM + Host-based)

Single project structure targeting Android, iOS, WASM, Desktop, Windows.

- `MZikmund.App`: UI layer (XAML views in `Views/`), uses `WindowShell` pattern for main window
- `MZikmund.App.Core`: ViewModels (CommunityToolkit.Mvvm with `[ObservableProperty]`, `[RelayCommand]`), services
- `MZikmund.DataContracts`: Shared DTOs between web API and app
- `MZikmund.App.Core.Tests`: xUnit and Moq tests for ViewModels, on `net11.0-desktop` because App.Core has no plain `net11.0` target

Use Uno APP MCP to test the desktop app.

**App initialization** (`App.xaml.cs`): Host-based architecture using Uno.Extensions. Configures embedded `appsettings.json`, logging, Refit HTTP client with JWT token refresh, and dependency injection for all ViewModels and services.

**API client**: `MZikmund.Api` project uses Refit to generate typed HTTP client from interface definitions, shared via `MZikmund.DataContracts`.

**UnoFeatures**: Hosting, HttpRefit, Configuration, Serialization, Mvvm, Localization, ThemeService, Lottie, WebView, Logging (Skia rendering is implicit in Uno 7).

**Windows-specific**: Custom `StartupObject` (`MZikmundProgram`), OAuth2Manager callback handling via `OnUriCallback`.

### Authentication

**Web API**: JWT Bearer tokens via Auth0. Admin policy requires `permissions` claim with `admin:all`. Config keys: `Auth0:Domain`, `Auth0:Audience`.

**Uno App**: Supabase (GoTrue over plain HTTP) with PKCE for Google/Apple and email OTP. Windows waits for the `mzikmund-app://oauthcallback` protocol activation, desktop uses a loopback listener, other heads use `WebAuthenticationBroker`. Only `app_metadata.role == "admin"` shows the Admin menu. See `docs/SUPABASE_AUTH.md`. (Auth0 app config is pending removal.)

### Package and Build Configuration

- **Central Package Management**: All versions in `src/Directory.Packages.props`. Project files use `<PackageReference>` without version numbers.
- **Shared properties** (`src/Directory.Build.props`): Nullable enabled, C# preview language, implicit usings, Nerdbank.GitVersioning.
- **Versioning** (`version.json`): Nerdbank.GitVersioning, base version 1.0, public releases from `main` only, release branches: `release/v{version}`.
- **SDK**: .NET 11.0.100 or later feature band (`global.json`), Uno.Sdk 7.1.0-dev.70 (see `global.json` for the current pin). Uno 7 is Skia-only and builds the Windows head against WindowsAppSDK 2.x.
- **Package sources**: `NuGet.config` at the repo root pins restore to nuget.org only, so local restore matches CI. Do not rely on machine-level feeds — Uno.Sdk 6.7.7 exists only on the private "Uno Internal" feed and will fail CI.

### CI/CD Workflows (`.github/workflows/`)

- `fullbuild.yml`: Builds and tests full solution on push/PR to main/release branches
- `azure-publish.yml`: Deploys web app to the `staging` slot of Azure App Service, then swaps it into production once `/health` responds (main branch, OIDC auth). All slot config is sticky, so staging carries its own copy of production's settings
- `package-windows.yml`: Builds the Store `.msixbundle` (x64 + ARM64) with the winapp CLI and smoke-launches it; manual trigger, `release/v*` pushes and PRs touching packaging files. See `docs/windows-packaging.md`; the Store listing and its images are in `docs/store-listing.md` and `docs/store-art.md`
- `static-web-apps-deploy.yml`: Deploys Uno WASM app to Azure Static Web Apps
- `todo.yml`: Converts TODO comments to GitHub issues

## Code Style

Enforced via `.editorconfig`:
- **Indentation**: Tabs (width 4) for code; spaces for CSS/YAML (width 2)
- **Braces**: Allman style (`csharp_new_line_before_open_brace = all`)
- **Namespaces**: File-scoped (`csharp_style_namespace_declarations = file_scoped:warning`)
- **var**: Preferred when type is obvious
- **Naming**: Interfaces `IPascalCase`, type params `TPascalCase`, private fields `_camelCase`, constants `PascalCase`, params/locals `camelCase`
- **Performance analyzers**: Set to error level
- **Line endings**: CRLF

## Adding New Features

**Web Application:**
1. Create feature folder in `src/web/MZikmund.Web.Core/Features/{FeatureName}/`
2. Add commands/queries with `IRequestHandler` implementations (auto-registered by MediatR)
3. Add controller in `Controllers/` (or `Controllers/Admin/` with `[Authorize(Policy = "AdminPolicy")]`)
4. Add Razor page in `Pages/` if UI needed

**Database changes:**
1. Modify entities in `MZikmund.Web.Data/Entities/`
2. Add Fluent API configuration in `Entities/Configurations/`
3. Update `DatabaseContext.cs` if adding new DbSet
4. Create migration: `dotnet ef migrations add MigrationName -p ../MZikmund.Web.Data -s .` (from `MZikmund.Web/`)

**Uno Platform App:**
1. Add view in `src/app/MZikmund.App/Views/`
2. Add ViewModel in `src/app/MZikmund.App.Core/ViewModels/`
3. Register ViewModel in `App.xaml.cs` DI container
4. Configure navigation

## Final Steps

Always run `dotnet format MZikmund.slnx` at the end of your work to ensure consistent code formatting.

## Important Notes

### Suppressed Warnings
Globally suppressed in `Directory.Build.props`: `NU1507`, `NETSDK1201`, `PRI257`, `XAOBS001`, `CA1873`. `Uno0001` set as non-error.

### Workarounds
- `AllowUnsafeBlocks` enabled for Uno Platform issue #18464
- Custom `UnoGenerateAssetsManifestDependsOn` for Uno.Wasm.Bootstrap compatibility
- Windows startup object override for WinUI 3 targets
