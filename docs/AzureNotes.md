Setting up managed identity for web and connecting with SQL DB: https://learn.microsoft.com/en-us/azure/azure-sql/database/azure-sql-dotnet-quickstart?view=azuresql&tabs=visual-studio%2Cpasswordless%2Cservice-connector%2Cportal#connect-the-app-service-to-azure-sql-database

az webapp connection create sql \
    -g mzikmund \
    -n app-mzikmund \
    --tg mzikmund \
    --server sql-mzikmund \
    --database sqldb-mzikmund \
    --system-identity

## CORS for the WASM app

The WASM app (mzikmund.app and its pull request previews on the Static Web App's
`jolly-mushroom-02ffa100f-<env>.<region>.2.azurestaticapps.net` hosts) needs CORS in two places:

1. **API** (`mzikmund.dev/api`): in code. `WasmAppOrigins` allows `General:WasmAppUrl`, `https://mzikmund.app`
   and the Static Web App in `General:WasmAppPreviewHost` plus its previews.
2. **CDN images** (`cdn.mzikmund.dev`): only in Azure, not in this repo. Uno's WASM renderer downloads images
   with `fetch`, so they need `Access-Control-Allow-Origin` too. Blob Storage has no CORS rules; Front Door
   adds the header in rule set `CDN` on profile `frontdoor-mzikmund`:
   - `CORS` (order 100): if `Origin` equals `https://mzikmund.app`, overwrite `Access-Control-Allow-Origin`
     with `https://mzikmund.app`.
   - `CORSPreviews` (order 200): if `Origin` begins with `https://jolly-mushroom-02ffa100f-` and ends with
     `.azurestaticapps.net` (both lowercased), overwrite `Access-Control-Allow-Origin` with `{http_req_header_Origin}`.

   Recreate these if the Front Door profile or rule set is ever rebuilt, and update both places if the
   Static Web App is replaced (its default host changes).

## Short links (mzik.dev)

`mzik.dev/<slug>` is served by the main site: `ShortLinkRedirectMiddleware` answers every request whose host is
`ShortLinks:Host`. Nothing is deployed separately; the domain reaches the same App Service through Front Door,
set up the same way as mzikmund.dev:

1. **DNS**: Azure DNS zone `mzik.dev` in resource group `mzikmund`, with the Namecheap nameservers pointed at it.
   It holds an alias `A` record for `@` and a CNAME for `www`, both targeting Front Door endpoint
   `webapp-mzikmund`, plus the `asuid` / `asuid.www` and `_dnsauth` / `_dnsauth.www` TXT records below.
2. **Front Door** (`frontdoor-mzikmund`): custom domains `mzik-dev` and `www-mzik-dev` with AFD-managed
   certificates, validated through `_dnsauth`, and associated with `default-route`. The route redirects HTTP to
   HTTPS, which `.dev` needs anyway (HSTS preload).
3. **App Service** (`webapp-mzikmund`): the origin has no host header override, so Front Door passes `mzik.dev`
   through and both host names must be bound on the web app (no TLS binding; verified through `asuid`).
   Without the binding App Service answers 404 before the site sees the request.
4. **Certificate renewal**: the zone is in Azure DNS, so `frontdoor-revalidation.yml` covers the new root domain.
5. **Check**: `curl -I https://mzik.dev` answers `302` to `https://mzikmund.dev/`, and an unknown slug `302` to
   `/link-not-found`.

Bind the host names and attach the domains to the route only once the short link code is deployed; before that
mzik.dev would serve a copy of the whole site. In Git Bash prefix `az` commands that take resource IDs with
`MSYS_NO_PATHCONV=1`.

Links are managed in the app under Admin > Short links. A 301 is cached by browsers for good, so repeat visits
from the same browser are not counted and a changed target does not reach people who already followed it;
use 302 for anything that may move.
