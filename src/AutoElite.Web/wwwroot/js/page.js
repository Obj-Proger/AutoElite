// The language of the page, which the site sets to the language of its texts, so that screen readers read them in it
// and the browser hyphenates and spells them as it should.
window.autoElitePage = {
    setLanguage: language => {
        document.documentElement.lang = language;
    }
};
