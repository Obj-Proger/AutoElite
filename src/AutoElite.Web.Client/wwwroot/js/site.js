// The public pages of the site, which the host renders on the server, cannot know who is signed in: the session lives in
// the browser. The pages of a signed-in user leave a mark here (autoEliteSite.setSignedIn), so that the start page of
// the school leads them on to their pages, unless they asked to see the site itself (/?site), and the bar of the public
// pages offers their account instead of signing in.
window.autoEliteSite = (() => {
    const key = 'autoelite.signedIn';

    const isSignedIn = () => {
        try {
            return localStorage.getItem(key) === '1';
        } catch {
            return false;
        }
    };

    if (isSignedIn() && location.pathname === '/' && !new URLSearchParams(location.search).has('site')) {
        location.replace('start');
    }

    // The way in of the bar leads to the account once the page is there.
    const showAccount = () => {
        if (!isSignedIn()) {
            return;
        }

        for (const link of document.querySelectorAll('[data-account-href]')) {
            link.href = link.dataset.accountHref;
            link.textContent = link.dataset.accountText;
        }
    };
    document.addEventListener('DOMContentLoaded', () => {
        showAccount();
        window.Blazor?.addEventListener?.('enhancedload', showAccount);
    });

    return {
        setSignedIn: signedIn => {
            try {
                if (signedIn) {
                    localStorage.setItem(key, '1');
                } else {
                    localStorage.removeItem(key);
                }
            } catch {
                // A browser that keeps nothing shows the public pages as to anyone.
            }
        },
        showAccount
    };
})();
