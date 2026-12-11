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
