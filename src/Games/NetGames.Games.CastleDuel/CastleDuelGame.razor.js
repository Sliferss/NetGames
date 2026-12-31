// Sizes the Castle Duel area to exactly fill the window below the site's header, so the page never needs to scroll.
// It measures where the game starts and how much padding sits below it, then sets --duel-height.
// It runs again whenever the window changes size or the layout above the game moves.

const watchers = new WeakMap();

export function fit(element) {
    if (!element || watchers.has(element)) return;

    const update = () => {
        const top = element.getBoundingClientRect().top + window.scrollY;
        const below = spaceBelow(element);
        const height = Math.max(window.innerHeight - top - below, 420); // never squash below 420px
        element.style.setProperty('--duel-height', `${Math.floor(height)}px`);
    };

    // Re-measure when the window resizes, or when anything above the game changes height (a nav bar wrapping, say).
    const observer = new ResizeObserver(update);
    observer.observe(document.body);
    window.addEventListener('resize', update);

    watchers.set(element, { observer, update });
    update();
    window.scrollTo({ top: 0 });
}

export function unfit(element) {
    const watcher = watchers.get(element);
    if (!watcher) return;

    watcher.observer.disconnect();
    window.removeEventListener('resize', watcher.update);
    watchers.delete(element);
}

// The padding, borders and margins of every container below the game (the game's card, the page, the layout).
function spaceBelow(element) {
    let total = parseFloat(getComputedStyle(element).marginBottom) || 0;
    for (let node = element.parentElement; node && node !== document.documentElement; node = node.parentElement) {
        const style = getComputedStyle(node);
        total += (parseFloat(style.paddingBottom) || 0)
               + (parseFloat(style.borderBottomWidth) || 0)
               + (parseFloat(style.marginBottom) || 0);
    }
    return total;
}
