// CopilotDemo browser interop.
// Two small, dependency-free helpers used by the Blazor client:
//   theme    - reads/writes the persisted color theme and reflects it on <html data-theme>.
//   focusTrap - confines Tab focus inside the open detail drawer and restores it on close.
(function () {
    const THEME_KEY = "copilotdemo-theme";

    window.copilotTheme = {
        // Returns "light" | "dark". Falls back to the OS preference, then light.
        get() {
            const stored = localStorage.getItem(THEME_KEY);
            if (stored === "light" || stored === "dark") {
                return stored;
            }
            return window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
        },
        // Applies the theme to <html data-theme> and persists it.
        set(theme) {
            const value = theme === "dark" ? "dark" : "light";
            document.documentElement.setAttribute("data-theme", value);
            document.documentElement.style.colorScheme = value;
            localStorage.setItem(THEME_KEY, value);
        }
    };

    window.copilotFocus = {
        _previous: null,
        _container: null,
        _handler: null,

        // Remembers the currently-focused element, then traps Tab/Shift+Tab inside `container`.
        trap(container) {
            if (!container) {
                return;
            }
            this.release();
            this._previous = document.activeElement;
            this._container = container;

            this._handler = (e) => {
                if (e.key !== "Tab") {
                    return;
                }
                const focusable = this._focusable(container);
                if (focusable.length === 0) {
                    e.preventDefault();
                    return;
                }
                const first = focusable[0];
                const last = focusable[focusable.length - 1];
                const active = document.activeElement;
                if (e.shiftKey && (active === first || !container.contains(active))) {
                    e.preventDefault();
                    last.focus();
                } else if (!e.shiftKey && active === last) {
                    e.preventDefault();
                    first.focus();
                }
            };
            document.addEventListener("keydown", this._handler, true);

            // Move focus into the drawer so keyboard users land inside it.
            const focusable = this._focusable(container);
            (focusable[0] || container).focus();
        },

        // Removes the trap and returns focus to where it was before the drawer opened.
        release() {
            if (this._handler) {
                document.removeEventListener("keydown", this._handler, true);
                this._handler = null;
            }
            this._container = null;
            if (this._previous && typeof this._previous.focus === "function") {
                this._previous.focus();
            }
            this._previous = null;
        },

        _focusable(container) {
            const selector = [
                "a[href]",
                "button:not([disabled])",
                "input:not([disabled])",
                "select:not([disabled])",
                "textarea:not([disabled])",
                "[tabindex]:not([tabindex='-1'])"
            ].join(",");
            return Array.from(container.querySelectorAll(selector))
                .filter((el) => el.offsetParent !== null || el === document.activeElement);
        }
    };

    // Apply the persisted theme as early as possible to avoid a flash of the wrong theme.
    window.copilotTheme.set(window.copilotTheme.get());
})();
