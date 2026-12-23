# EZCS landing page

Static bilingual (繁體中文 / English) page. No build step, no external requests.

- `index.html` — the page (CSS + a few lines of JS inline)
- `assets/` — app icon and screenshots (copied from `desktop/B3/Assets/` and `Assart/`)
- `../index.html` — tiny redirect so the site also works when Pages serves `/docs`

## Enable GitHub Pages

GitHub Pages can only serve the repository root (`/`) or `/docs` — not `/docs/site` directly.

1. Commit and push `docs/` to `main`.
2. Repo **Settings → Pages → Build and deployment → Source: Deploy from a branch**.
3. Branch `main`, folder **/docs**, Save.
4. After a minute the site is at `https://kevin99872.github.io/EZCS/` (redirects to `site/index.html`).

## Before publishing

- The footer states that no licence has been specified yet. Update both languages once a LICENSE file is added.
- The EZCS Original bank links and the v2.1.0 download only work after those files are on `main` and the release is published.

## Preview locally

    cd docs && python -m http.server 8080   # open http://localhost:8080/
