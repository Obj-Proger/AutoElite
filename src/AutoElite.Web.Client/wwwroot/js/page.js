// The language of the page, which the site sets to the language of its texts, so that screen readers read them in it
// and the browser hyphenates and spells them as it should.
window.autoElitePage = {
    setLanguage: language => {
        document.documentElement.lang = language;
    },

    // Saves a file that the site received, such as a report, as the browser saves a download.
    saveFile: async (fileName, contentType, streamReference) => {
        const blob = new Blob([await streamReference.arrayBuffer()], { type: contentType });
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 10000);
    },

    // Copies a text, such as the key of the authenticator app, to the clipboard; false when the browser refused.
    copyText: async text => {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch {
            return false;
        }
    },

    // Prints the page, such as the recovery codes that the print styles leave alone on it.
    print: () => window.print()
};

// Escape closes the open dialog even when the focus has left it, as it does when a step of the dialog replaces the
// element that held the focus: the dialog itself only hears the keys pressed inside it.
document.addEventListener('keydown', event => {
    if (event.key !== 'Escape' || event.defaultPrevented) {
        return;
    }

    const layers = document.querySelectorAll('.dialog-layer');
    const layer = layers[layers.length - 1];
    if (layer && !layer.contains(document.activeElement)) {
        layer.querySelector('.dialog-scrim')?.click();
    }
});
