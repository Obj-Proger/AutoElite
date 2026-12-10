// The language of the page, which the site sets to the language of its texts, so that screen readers read them in it
// and the browser hyphenates and spells them as it should.
window.autoElitePage = {
    setLanguage: language => {
        document.documentElement.lang = language;
    }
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
