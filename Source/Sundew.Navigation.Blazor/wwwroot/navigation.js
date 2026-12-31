// What BrowserHistory, NavigationHost and DialogContainer need from the browser.
const entriesKey = 'sundew-navigation-entries:';
const scrollKey = 'sundew-navigation-scroll';
const longestWait = 500;

const getState = () => history.state?.userState ?? '';

export function connect(dotNet) {
    const previousRestoration = history.scrollRestoration;
    let scrolls = {};
    let isHeld = false;
    let run = 0;
    let height = 0;

    try {
        scrolls = JSON.parse(sessionStorage.getItem(scrollKey)) ?? {};
    } catch {
        // Without the storage the positions last as long as the document.
    }

    // The pages come after the browser has moved, so it would restore the position too early.
    history.scrollRestoration = 'manual';

    const onScroll = () => {
        const newHeight = document.documentElement.scrollHeight;
        // A shorter page is drawn before its entry is written, and scrolls the document without the user.
        const isPushedUp = newHeight < height && scrollY >= newHeight - innerHeight - 1;
        height = newHeight;
        if (!isHeld && !isPushedUp) {
            scrolls[getState()] = [scrollX, scrollY];
        }
    };

    const onPopState = () => {
        // The page of the other entry is still shown and changes in a moment, which also scrolls.
        isHeld = true;
    };

    const onHide = () => {
        if (document.visibilityState === 'hidden') {
            save();
        }
    };

    const save = () => {
        try {
            sessionStorage.setItem(scrollKey, JSON.stringify(scrolls));
        } catch {
            // The storage is full or blocked.
        }

        dotNet.invokeMethodAsync('SaveAsync');
    };

    addEventListener('scroll', onScroll, { passive: true });
    addEventListener('popstate', onPopState);
    addEventListener('pagehide', save);
    document.addEventListener('visibilitychange', onHide);

    return {
        getState,

        getEntries: tag => {
            try {
                return sessionStorage.getItem(entriesKey + tag);
            } catch {
                return null;
            }
        },

        setEntries: (tag, entries) => {
            try {
                sessionStorage.setItem(entriesKey + tag, entries);
            } catch {
                // After a reload the entries are only known by their addresses then.
            }
        },

        go: delta => history.go(delta),

        // For an entry that shows the same page as the one before.
        keepScroll: () => {
            isHeld = false;
            scrolls[getState()] = [scrollX, scrollY];
        },

        // Scrolls to where the entry was left, or to the top if it is new. The page may still be loading what makes it long enough.
        scroll: isNew => {
            const current = ++run;
            const state = getState();
            const [x, y] = isNew ? [0, 0] : scrolls[state] ?? [0, 0];
            const start = performance.now();
            isHeld = true;
            const step = () => {
                if (current !== run) {
                    return;
                }

                scrollTo({ left: x, top: y, behavior: 'instant' });
                if (Math.abs(scrollY - y) > 1 && performance.now() - start < longestWait) {
                    requestAnimationFrame(step);
                } else {
                    isHeld = false;
                    scrolls[state] = [scrollX, scrollY];
                }
            };

            requestAnimationFrame(step);
        },

        dispose: () => {
            run++;
            removeEventListener('scroll', onScroll);
            removeEventListener('popstate', onPopState);
            removeEventListener('pagehide', save);
            document.removeEventListener('visibilitychange', onHide);
            history.scrollRestoration = previousRestoration;
        },
    };
}

// The element with the keyboard is gone with its page. Without this, Tab starts over at the top of the document and a screen reader says nothing.
export function focusPage(page) {
    if (page && (document.activeElement === null || document.activeElement === document.body)) {
        page.focus({ preventScroll: true });
    }
}

export function showDialog(element, dotNet) {
    const previous = document.activeElement;

    const onKeyDown = e => {
        // A dialog inside this one, or the page itself, may have used the key.
        if (e.key === 'Escape' && !e.defaultPrevented) {
            e.preventDefault();
            e.stopPropagation();
            dotNet.invokeMethodAsync('CloseAsync');
        }
    };

    const onCancel = e => {
        // Without a key this is the back button of a phone.
        if (e.target === element) {
            e.preventDefault();
            dotNet.invokeMethodAsync('GoBackAsync');
        }
    };

    const onClose = e => {
        // The browser closes it anyway when it is asked twice, but only the navigator decides.
        if (e.target === element && element.isConnected) {
            element.showModal();
        }
    };

    element.addEventListener('keydown', onKeyDown);
    element.addEventListener('cancel', onCancel);
    element.addEventListener('close', onClose);
    element.showModal();

    return {
        dispose: () => {
            element.removeEventListener('close', onClose);
            if (element.open) {
                element.close();
            }

            if (previous?.isConnected) {
                previous.focus({ preventScroll: true });
            }
        },
    };
}
