// Small shared interactions for the application layout.
document.addEventListener('DOMContentLoaded', function () {
    const toggle = document.querySelector('[data-sidebar-toggle]');
    const closeButtons = document.querySelectorAll('[data-sidebar-close]');

    if (toggle) {
        toggle.addEventListener('click', function () {
            document.body.classList.toggle('sidebar-open');
        });
    }

    closeButtons.forEach(function (button) {
        button.addEventListener('click', function () {
            document.body.classList.remove('sidebar-open');
        });
    });

    document.addEventListener('click', function (event) {
        const button = event.target.closest('[data-toggle-password]');
        if (!button) return;

        const selector = button.getAttribute('data-toggle-password');
        const input = document.querySelector(selector);
        if (!input) return;

        const showing = input.type === 'text';
        input.type = showing ? 'password' : 'text';
        button.textContent = showing ? 'Show' : 'Hide';
        button.setAttribute('aria-pressed', String(!showing));
        button.setAttribute('aria-label', showing ? 'Show password' : 'Hide password');
    });

    const pageContent = document.querySelector('[data-page-content]');
    if (!pageContent) return;

    const normalizePath = function (path) {
        const normalized = path.replace(/\/+$/, '');
        return normalized || '/';
    };

    const pathMatchesRoot = function (path, root) {
        if (root === '/') return path === '/';
        return path === root || path.startsWith(root + '/');
    };

    const updateSidebar = function (url) {
        const path = normalizePath(new URL(url, window.location.origin).pathname);
        const links = Array.from(document.querySelectorAll('[data-sidebar-root]'));
        let activeLink = null;

        links.forEach(function (link) {
            const root = link.getAttribute('data-sidebar-root');
            const exclude = link.getAttribute('data-sidebar-exclude');
            const exact = link.hasAttribute('data-sidebar-exact');
            const aliases = (link.getAttribute('data-sidebar-alias') || '').split(',')
                .map(function (alias) { return alias.trim(); })
                .filter(Boolean);
            const matches = ((exact ? path === root : pathMatchesRoot(path, root))
                || aliases.some(function (alias) { return pathMatchesRoot(path, alias); }))
                && (!exclude || !pathMatchesRoot(path, exclude));
            link.classList.toggle('active', matches);

            if (matches) {
                link.setAttribute('aria-current', 'page');
                if (!activeLink || root.length > activeLink.getAttribute('data-sidebar-root').length) {
                    activeLink = link;
                }
            } else {
                link.removeAttribute('aria-current');
            }
        });

        links.forEach(function (link) {
            link.classList.toggle('active', link === activeLink);
            if (link !== activeLink) link.removeAttribute('aria-current');
        });
    };

    const executePageScripts = function (documentFragment) {
        const scripts = Array.from(documentFragment.querySelectorAll('script'));
        scripts.forEach(function (sourceScript) {
            const script = document.createElement('script');
            if (sourceScript.src) {
                const src = sourceScript.src;
                if (src.includes('/jquery/dist/jquery.min.js')
                    || src.includes('/bootstrap/dist/js/bootstrap.bundle.min.js')
                    || src.includes('/js/site.js')) {
                    return;
                }
                script.src = src;
                script.async = false;
            } else {
                script.text = sourceScript.textContent || '';
            }
            document.body.appendChild(script);
        });
    };

    const renderResponse = function (html, url, pushHistory) {
        const parser = new DOMParser();
        const parsed = parser.parseFromString(html, 'text/html');
        const nextContent = parsed.querySelector('[data-page-content]');
        const nextTitle = parsed.querySelector('[data-topbar-heading] strong');

        if (!nextContent) {
            window.location.assign(url);
            return;
        }

        document.querySelectorAll('.modal.show').forEach(function (modal) {
            modal.classList.remove('show');
            modal.setAttribute('aria-hidden', 'true');
        });
        document.querySelectorAll('.modal-backdrop').forEach(function (backdrop) {
            backdrop.remove();
        });
        document.body.classList.remove('modal-open');
        pageContent.innerHTML = nextContent.innerHTML;
        pageContent.removeAttribute('aria-busy');
        pageContent.classList.remove('page-content-loading');
        document.body.classList.remove('sidebar-open');

        if (nextTitle) {
            const topbarTitle = document.querySelector('[data-topbar-heading] strong');
            if (topbarTitle) topbarTitle.textContent = nextTitle.textContent;
        }

        document.title = parsed.title || document.title;
        updateSidebar(url);
        executePageScripts(parsed);

        if (pushHistory) {
            history.pushState({ appNavigation: true }, '', url);
        }
    };

    const loadPage = function (url, pushHistory) {
        pageContent.setAttribute('aria-busy', 'true');
        pageContent.classList.add('page-content-loading');

        fetch(url, {
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (response) {
                if (!response.ok) throw new Error('The page could not be loaded.');
                return response.text().then(function (html) {
                    return { html: html, url: response.url || url };
                });
            })
            .then(function (result) {
                renderResponse(result.html, result.url, pushHistory);
            })
            .catch(function () {
                pageContent.removeAttribute('aria-busy');
                pageContent.classList.remove('page-content-loading');
                pageContent.insertAdjacentHTML(
                    'afterbegin',
                    '<div class="alert alert-danger app-navigation-error" role="alert">' +
                    'This page could not be loaded. Please try again.' +
                    '</div>'
                );
            });
    };

    document.addEventListener('click', function (event) {
        const link = event.target.closest('a[href]');
        if (!link || event.defaultPrevented || event.button !== 0
            || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey
            || link.hasAttribute('data-full-navigation')
            || link.hasAttribute('download')
            || link.target === '_blank') {
            return;
        }

        const url = new URL(link.href, window.location.origin);
        if (url.origin !== window.location.origin
            || url.pathname === window.location.pathname
            && url.search === window.location.search) {
            return;
        }

        event.preventDefault();
        loadPage(url.href, true);
    });

    document.addEventListener('submit', function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)
            || form.hasAttribute('data-full-navigation')
            || form.target) {
            return;
        }

        event.preventDefault();
        const method = (form.method || 'get').toLowerCase();
        const action = new URL(form.action, window.location.origin);
        let requestUrl = action.href;
        let options = {
            method: method,
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        };

        if (method === 'get') {
            const params = new URLSearchParams(new FormData(form));
            action.search = params.toString();
            requestUrl = action.href;
        } else {
            options.body = new FormData(form);
        }

        pageContent.setAttribute('aria-busy', 'true');
        pageContent.classList.add('page-content-loading');
        fetch(requestUrl, options)
            .then(function (response) {
                if (!response.ok) throw new Error('The form could not be submitted.');
                return response.text().then(function (html) {
                    return { html: html, url: response.url || requestUrl };
                });
            })
            .then(function (result) {
                renderResponse(result.html, result.url, true);
            })
            .catch(function () {
                pageContent.removeAttribute('aria-busy');
                pageContent.classList.remove('page-content-loading');
                pageContent.insertAdjacentHTML(
                    'afterbegin',
                    '<div class="alert alert-danger app-navigation-error" role="alert">' +
                    'The form could not be submitted. Please try again.' +
                    '</div>'
                );
            });
    });

    window.addEventListener('popstate', function () {
        loadPage(window.location.href, false);
    });

    updateSidebar(window.location.href);
});
