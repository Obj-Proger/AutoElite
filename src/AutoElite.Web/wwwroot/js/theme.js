// The theme of the site, which index.html runs before the first paint so that a page never flashes in the other theme:
// the theme the user chose on this browser, light or dark, or else the theme of the device, followed as it changes.
// The site reads and changes the choice through autoEliteTheme.
(() => {
    const storageKey = "autoelite.theme";
    const deviceIsLight = window.matchMedia("(prefers-color-scheme: light)");

    // A choice as the site knows it: "light", "dark", or "system" to follow the device.
    const normalize = value => value === "light" || value === "dark" ? value : "system";

    // The stored choice of the user; a browser that closes the storage keeps it for as long as the page is open.
    let choice = "system";
    try {
        choice = normalize(localStorage.getItem(storageKey));
    } catch {
        // The device decides.
    }

    // Puts the theme of the choice on the root element, where tokens.css reads it.
    const apply = () => {
        const isLight = choice === "light" || (choice === "system" && deviceIsLight.matches);
        document.documentElement.dataset.theme = isLight ? "light" : "dark";
    };

    apply();
    deviceIsLight.addEventListener("change", apply);

    window.autoEliteTheme = {
        get: () => choice,
        set: value => {
            choice = normalize(value);
            try {
                if (choice === "system") {
                    localStorage.removeItem(storageKey);
                } else {
                    localStorage.setItem(storageKey, choice);
                }
            } catch {
                // The choice holds until the page is reloaded.
            }

            apply();
        }
    };
})();
