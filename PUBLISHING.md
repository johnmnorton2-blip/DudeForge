# Publish DudeForge on GitHub

This repository is ready for a first upload. Neither a GitHub repository nor a donation account has been created for you.

## 1. Create your GitHub repository

1. Go to https://github.com/join and sign in or create a free account.
2. Visit https://github.com/new and name your repository **DudeForge**.
3. Choose **Public** if you intend anyone to download and browse it. Leave initialization options unchecked; this package already includes a README. Click **Create repository**.
4. Extract the repository ZIP. On the empty repository page choose the link to upload an existing file (or **Add file → Upload files**). Upload the contents of the extracted folder, preserving the `docs/`, `src/` and `.github/` directories. Commit the files to the default branch, usually `main`. GitHub Desktop is another option if folder upload is inconvenient.
5. Decide whether and under what terms others may copy or modify your source. No license has been assigned on your behalf.

## 2. Set up your optional coffee link

1. Go to https://buymeacoffee.com/ and set up your own creator account.
2. Choose a creator username, verify your email and complete your profile.
3. Connect the payout account following Buy Me a Coffee's Stripe onboarding prompts. Provide payout details privately to the service—not in your repository or to visitors. Your page may remain hidden until the payout setup is completed.
4. Copy your actual creator-page URL, for example `https://buymeacoffee.com/YOUR-COFFEE-NAME`.
5. Edit `docs/config.js` in the GitHub repository (or before uploading) to set the two addresses. Replace the example values with your real URLs:

```js
window.DUDEFORGE_CONFIG = {
  repository: "https://github.com/YOUR-GITHUB-NAME/DudeForge",
  coffee: "https://buymeacoffee.com/YOUR-COFFEE-NAME"
};
```

6. Commit the change. The website's **Buy me a coffee** button automatically activates and directs visitors to your verified creator page. The **Suggest a feature** button opens GitHub Issues after the repository URL is set.
7. Optional: add the real coffee link to the README or enable GitHub's Sponsor button with a `.github/FUNDING.yml` file containing `custom: ["https://buymeacoffee.com/YOUR-COFFEE-NAME"]`.
8. Visitors can choose whether to give a tip. Downloads remain free and no payment is required. Buy Me a Coffee handles the payments and payout process; review its current fees, terms and payout requirements.

## 3. Turn on GitHub Pages

1. In your GitHub repo select **Settings → Pages**.
2. Under **Build and deployment**, choose **Deploy from a branch**.
3. Choose branch **main**, folder **/docs**, then **Save**.
4. After deployment, open the URL shown in Pages settings, normally
   `https://YOUR-GITHUB-NAME.github.io/DudeForge/`.
5. Check the download, source, suggestions and coffee links. Do not announce a release until you test the Windows app and the payment destination is correct.

## 4. Make a release

The site already links to the ZIP in `docs/downloads/`. For a formal GitHub release, use **Releases → Draft a new release**, tag it `v0.4.0-beta`, add the release ZIP and notes from CHANGELOG.md, mark it pre-release, and publish when ready. Do not upload any original game files or private saves.

## Official help

- GitHub Pages: https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site
- GitHub upload: https://docs.github.com/en/repositories/working-with-files/managing-files/adding-a-file-to-a-repository
- Buy Me a Coffee: https://help.buymeacoffee.com/
