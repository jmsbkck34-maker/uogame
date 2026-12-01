# Shard wiki

A static website built from the game itself (the in-game guide, the player commands, every creature model).

## Build

From `tools/wiki`:

```
..\.venv\Scripts\python.exe build_wiki.py --name "Shardwalker" --download "https://link-to-your-installer"
```

The site lands in `tools/wiki/dist` (about 2 MB). Rebuild it whenever the guide or models change.

`--download` is where players get `Setup.exe`. Cloudflare Pages can't host the installer itself (files there are
limited to 25 MB and the installer is about 150 MB): put it on Cloudflare R2, OneDrive, Google Drive or GitHub
Releases and pass that link.

## Upload to Cloudflare Pages

Either way gives you a free `<project>.pages.dev` address (and you can add your own domain later).

- **In the browser:** Cloudflare dashboard > Workers & Pages > Create > Pages > Upload assets. Name the project
  (e.g. `myshard-wiki`), then drag the `dist` folder in. To update, open the project > Create new deployment and drag
  the folder again.
- **From the command line:** `npx wrangler pages deploy dist --project-name myshard-wiki` (asks you to log in to
  Cloudflare the first time).

## Content

- Guide topics: `Projects/UOContent/Custom/Misc/ShardGuide.cs` (the same text players read in game).
- Hand-written pages: `tools/wiki/pages/*.html` (first line `<!-- title: ... -->`; `{{SITE}}` and `{{DOWNLOAD}}` are
  filled in).
- Commands: the player sections of "UO Shard Docs\In-Game Commands.md" (`--commands` to point elsewhere).
- Bestiary: `tools/animforge/models` (monsters and animals; townsfolk and player bodies are left out).
