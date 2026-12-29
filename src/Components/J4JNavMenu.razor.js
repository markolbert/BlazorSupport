const listeners = new WeakMap();

export function registerClickOutside(element, dotNetHelper) {
    const clickHandler = (event) => {
        if (!element) {
            return;
        }

        if (!element.contains(event.target)) {
            dotNetHelper.invokeMethodAsync('CloseAll');
            return;
        }

        const link = event.target.closest('a[href]');
        if (link && !link.classList.contains('dropdown-toggle')) {
            dotNetHelper.invokeMethodAsync('CloseAll');
        }
    };

    const keyHandler = (event) => {
        if (event.key === 'Escape') {
            const insideMenu = element && element.contains(document.activeElement);
            dotNetHelper.invokeMethodAsync('CloseAll');

            if (insideMenu) {
                const topLi = document.activeElement.closest('.navbar-nav > .nav-item');
                const topTrigger = topLi?.querySelector(':scope > button, :scope > a');
                topTrigger?.focus();
            }
            return;
        }

        if (!element || !element.contains(event.target)) {
            return;
        }

        const navKeys = ['ArrowDown', 'ArrowUp', 'ArrowLeft', 'ArrowRight', 'Home', 'End'];
        if (!navKeys.includes(event.key)) {
            return;
        }

        const active = document.activeElement;
        if (!active || (active.tagName !== 'A' && active.tagName !== 'BUTTON')) {
            return;
        }

        const currentLi = active.closest('li');
        const currentUl = currentLi?.parentElement;
        if (!currentLi || !currentUl) {
            return;
        }

        const isRootBar = currentUl.classList.contains('navbar-nav');
        const siblingTriggers = getDirectTriggers(currentUl);
        const currentIndex = siblingTriggers.indexOf(active);

        if (currentIndex === -1 || siblingTriggers.length === 0) {
            return;
        }

        if (event.key === 'Home') {
            event.preventDefault();
            siblingTriggers[0].focus();
            return;
        }

        if (event.key === 'End') {
            event.preventDefault();
            siblingTriggers[siblingTriggers.length - 1].focus();
            return;
        }

        if (isRootBar) {
            handleRootBarKey(event, active, currentLi, siblingTriggers, currentIndex);
        } else {
            handleSubmenuKey(event, active, currentLi, currentUl, siblingTriggers, currentIndex);
        }
    };

    document.addEventListener('click', clickHandler, true);
    document.addEventListener('keydown', keyHandler);
    listeners.set(element, { clickHandler, keyHandler });
}

function handleRootBarKey(event, active, currentLi, triggers, index) {
    if (event.key === 'ArrowRight') {
        event.preventDefault();
        triggers[(index + 1) % triggers.length].focus();
    } else if (event.key === 'ArrowLeft') {
        event.preventDefault();
        triggers[(index - 1 + triggers.length) % triggers.length].focus();
    } else if (event.key === 'ArrowDown' && active.classList.contains('dropdown-toggle')) {
        event.preventDefault();
        openAndFocusFirst(active, currentLi);
    }
}

function handleSubmenuKey(event, active, currentLi, currentUl, triggers, index) {
    if (event.key === 'ArrowDown') {
        event.preventDefault();
        triggers[(index + 1) % triggers.length].focus();
    } else if (event.key === 'ArrowUp') {
        event.preventDefault();
        triggers[(index - 1 + triggers.length) % triggers.length].focus();
    } else if (event.key === 'ArrowRight' && active.classList.contains('dropdown-toggle')) {
        event.preventDefault();
        openAndFocusFirst(active, currentLi);
    } else if (event.key === 'ArrowLeft') {
        event.preventDefault();
        const parentLi = currentUl.parentElement;
        const parentToggle = parentLi?.querySelector(':scope > button.dropdown-toggle');
        if (parentToggle) {
            if (parentToggle.getAttribute('aria-expanded') === 'true') {
                parentToggle.click();
            }
            parentToggle.focus();
        }
    }
}

function openAndFocusFirst(toggleButton, containerLi) {
    const isExpanded = toggleButton.getAttribute('aria-expanded') === 'true';
    if (!isExpanded) {
        toggleButton.click();
    }

    let attempts = 0;
    const maxAttempts = 15;
    const tryFocus = () => {
        const childMenu = containerLi.querySelector(':scope > ul.dropdown-menu');
        if (childMenu) {
            const firstTrigger = getDirectTriggers(childMenu)[0];
            if (firstTrigger) {
                firstTrigger.focus();
                return;
            }
        }
        attempts++;
        if (attempts < maxAttempts) {
            requestAnimationFrame(tryFocus);
        }
    };
    requestAnimationFrame(tryFocus);
}

function getDirectTriggers(ul) {
    return Array.from(ul.querySelectorAll(
        ':scope > li > a, :scope > li > button, :scope > li > form > button'
    ));
}

export function unregisterClickOutside(element) {
    const handlers = listeners.get(element);
    if (handlers) {
        document.removeEventListener('click', handlers.clickHandler, true);
        document.removeEventListener('keydown', handlers.keyHandler);
        listeners.delete(element);
    }
}