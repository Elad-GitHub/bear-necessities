# Bear Necessities workspace

Two projects live here: `BearNecessities/` (.NET 8 backend) and `bear-necessities-web/` (Angular frontend). Each has its own CLAUDE.md with code conventions.

The app is called **Bear Necessities** everywhere: user-facing text says "Bear Necessities", code identifiers use `BearNecessities` (namespaces, projects, `BearNecessitiesDbContext`), folders and packages use `bear-necessities-web`. Earlier names were Nomadica (code) and HippieLand (UI); only these leftovers keep the old name on purpose:
- `nomadica-media` — the real Cloudflare R2 bucket name; renaming it means creating a new bucket.
- The Docker volume `nomadica-sql-data` (renaming it means copying the data into a new volume). The database is `BearNecessities` (renamed from `Nomadica` on 2026-11-22), the containers are `bear-necessities-sql` / `bear-necessities-seq`, and the demo account (owner of imported places) is `demo@bearnecessities.app`.
- The old session files `HippieLand-HANDOFF.md` / `HippieLand-session-transcript.json`.

Full history of the project (architecture, how to run, gotchas, pending work as of July 2026) is in `HippieLand-HANDOFF.md` in the Google Drive folder "Nomadica".

Restored here on 2026-10-27 from that Drive backup. Places come from OpenStreetMap: `dotnet run --project BearNecessities.API -- import-osm --iso PT --country Portugal`, adding `--by-region` for big countries (GR, ES, IN, ID) so each admin region is its own query.

Secrets (DB connection string, JWT key, R2 keys) live in `dotnet user-secrets` for BearNecessities.API, not in appsettings*.json — keep it that way. The local values were rotated on 2026-11-30 with `BearNecessities/tools/rotate-local-secrets.ps1` (the old ones had sat in plain config and on Drive); production gets its own fresh secrets, never these. Uploaded photos are served through the API (`/media/{id}/content`); public `r2.dev` access is off on purpose. Run `dotnet user-secrets list` in `BearNecessities/BearNecessities.API` to see which keys are set.
