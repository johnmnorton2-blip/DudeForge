# Update DudeForge on GitHub

The existing repository is https://github.com/johnmnorton2-blip/DudeForge.

This bundle contains an upload-ready **v0.6.0 beta update**. It does not contain the game or private saves. It does not automatically publish changes.

## 1. Update the existing repository

1. Extract the GitHub update ZIP. The extracted folder contains `README.md`, `CHANGELOG.md`, `CODE-GUIDE.md`, this guide, `.editorconfig`, `.github/`, `docs/`, and `src/`.
2. Open the existing GitHub repository, select **Code** and confirm the default branch.
3. Select **Add file → Upload files**. Upload the **contents** of the extracted folder, not its outer folder or the outer ZIP. Preserve subdirectories. GitHub Desktop is an alternative for copying the update over a local clone and committing it.
4. Review the pending changes and preserve any existing license, donation links, custom README content and other files. The update intentionally omits `docs/config.js` so existing donation settings are not overwritten. Do not delete existing files that are absent from this update bundle.
5. Commit with a message such as `Release v0.6.0 beta - individual combat stats`.

## 2. Coffee and feedback links

The support link is website-only. It is not part of the desktop app or its release ZIP. If you already configured `docs/config.js` and/or `.github/FUNDING.yml`, keep them. The site already has the correct repository and issue links as defaults.

If you have not configured your coffee link:

1. Set up your creator page at https://buymeacoffee.com/; complete its payout onboarding privately.
2. Copy your actual public creator-page URL.
3. Copy `docs/config.example.js` to `docs/config.js` and set `coffee` to that exact URL. If config.js already exists, edit only the coffee value.
4. Commit the configuration. The website's **Buy me a coffee** button will activate.
5. Optional: configure GitHub's Sponsor button with a `.github/FUNDING.yml` containing your verified creator-page URL, or add the URL directly to your README.

Visitors may optionally tip; downloads remain free. Do not put credentials, bank details or payout details in the repository. The support button remains inactive until a valid public creator URL is configured.

## 3. GitHub Pages

If Pages is already active, committing the update should deploy the new site. If not, choose **Settings → Pages → Deploy from a branch**, select the default branch and **/docs**, and save. The site's expected URL is https://johnmnorton2-blip.github.io/DudeForge/; check Pages settings for the actual deployment address.

Check the updated download and SHA-256 links, source link, issue link and coffee destination.

## 4. Make the beta release

1. Open https://github.com/johnmnorton2-blip/DudeForge/releases/new.
2. Use tag `v0.6.0-beta` targeting the release commit.
3. Name the release `DudeForge v0.6.0 Beta — Individual Stats`.
4. Attach **docs/downloads/DudeForge-0.6.0-beta.zip** (the small user download, not the GitHub update ZIP).
5. Attach `docs/downloads/SHA256SUMS.txt` if desired. Use the 0.6.0 entry in CHANGELOG.md for release notes.
6. Mark the release as a pre-release because comprehensive Windows testing remains pending. Publish when ready.

The included download is already linked from the README and Pages site. Do not distribute the original game, its files, or personal saves.

## Official help

- GitHub Pages: https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site
- GitHub upload: https://docs.github.com/en/repositories/working-with-files/managing-files/adding-a-file-to-a-repository
- Buy Me a Coffee: https://help.buymeacoffee.com/
