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
`ShortLinks:Host` (it also reads `X-Forwarded-Host`, so the Front Door origin host header can stay as it is).
Nothing to deploy separately; the domain only has to reach the same App Service:

1. **DNS**: the root domain cannot be a CNAME. Easiest is to do what mzikmund.dev does: create an Azure DNS zone
   for `mzik.dev` in resource group `mzikmund`, point the Namecheap nameservers at it, and add an alias `A` record
   for `@` (and a CNAME for `www`) targeting the Front Door endpoint.
2. **Front Door** (`frontdoor-mzikmund`): add `mzik.dev` and `www.mzik.dev` under *Domains* with an AFD-managed
   certificate, validate through the `_dnsauth` TXT record, and associate both with the route that serves
   `mzikmund.dev`. Keep "Redirect all traffic to HTTPS" on: `.dev` is HSTS-preloaded.
3. **Certificate renewal**: with the zone in Azure DNS, `frontdoor-revalidation.yml` picks the new root domain up
   by itself. With DNS left at Namecheap it cannot write the token, and the `_dnsauth` record has to be updated
   by hand whenever the domain drops into *Pending revalidation*.
4. **Check**: `curl -I https://mzik.dev` should answer `302` to `https://mzikmund.dev/`, and an unknown slug
   `302` to `/link-not-found`. Before DNS is live, `curl -I -H "X-Forwarded-Host: mzik.dev" https://mzikmund.dev/x`
   exercises the same code.

Links are managed in the app under Admin > Short links. A 301 is cached by browsers for good, so repeat visits
from the same browser are not counted and a changed target does not reach people who already followed it;
use 302 for anything that may move.
