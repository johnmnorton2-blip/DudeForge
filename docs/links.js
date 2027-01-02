(() => {
  const config = window.DUDEFORGE_CONFIG || {};
  // Validate public URLs before enabling buttons.
  const repo =
    typeof config.repository === "string" &&
    /^https:\/\/github\.com\/[A-Za-z0-9-]+\/[A-Za-z0-9_.-]+\/?$/.test(config.repository)
      ? config.repository.replace(/\/$/, "")
      : "https://github.com/johnmnorton2-blip/DudeForge";
  const coffee =
    typeof config.coffee === "string" &&
    /^https:\/\/(?:www\.)?buymeacoffee\.com\/[A-Za-z0-9_-]+\/?$/.test(config.coffee)
      ? config.coffee
      : "";

  // Unconfigured links stay inactive.
  function activate(id, url) {
    const element = document.getElementById(id);
    if (url) {
      element.href = url;
      element.removeAttribute("aria-disabled");
    }
  }

  activate("source", repo);
  activate("ideas", repo && repo + "/issues/new/choose");
  activate("coffee", coffee);
  document.getElementById("link-status").textContent =
    coffee
      ? "Voluntary support. Downloads remain free."
      : "Downloads are free. Coffee support will activate when configured.";
})();
