/**
 * Search behavior for the user-facing help hub.
 */

class HelpPageManager {
    constructor() {
        this.language = this.detectLanguage();
        this.features = [];
        this.indexReady = false;
        this.indexLoadPromise = null;
        this.featureIdPattern = /^[a-z][a-z0-9-]{0,63}$/;
        this.init();
    }

    detectLanguage() {
        const culture = document.documentElement.getAttribute('data-culture') || document.documentElement.lang || navigator.language || 'de';
        return culture.startsWith('en') ? 'en' : 'de';
    }

    async init() {
        // This script also runs on /help/view/* detail pages, which have no search UI -
        // skip the index fetch there entirely instead of issuing a functionless request
        // per topic view.
        if (!document.getElementById('helpSearch')) {
            return;
        }

        // Wire the listeners before the fetch so Enter/button/live input stay responsive
        // even when the index cannot be loaded: performSearch retries the load on demand.
        this.setupSearch();
        await this.ensureIndexLoaded();
        const searchInput = document.getElementById('helpSearch');
        if (this.indexReady && searchInput && searchInput.value.trim().length >= 2) {
            // The user may have typed while the index was still loading; those input events ran
            // against an empty feature list, so repeat the search once the index is ready.
            this.performSearch(searchInput.value);
        }
    }

    // Loads the index once. Concurrent callers share the in-flight request; a failed
    // attempt leaves indexReady false and shows the localized error, so the next search
    // trigger (Enter, button, live input) retries the fetch instead of staying dead.
    ensureIndexLoaded() {
        if (this.indexReady) {
            return Promise.resolve();
        }
        if (this.indexLoadPromise) {
            return this.indexLoadPromise;
        }

        this.indexLoadPromise = (async () => {
            try {
                await this.loadSearchIndex();
                this.indexReady = true;
            } catch {
                this.showError(this.getText('textUnavailable', this.language === 'en'
                    ? 'The help search is currently unavailable. Please try again.'
                    : 'Die Hilfesuche ist aktuell nicht verfuegbar. Bitte versuchen Sie es erneut.'));
            } finally {
                this.indexLoadPromise = null;
                document.getElementById('helpSearchIndexLoading')?.classList.add('d-none');
            }
        })();

        return this.indexLoadPromise;
    }

    async loadSearchIndex() {
        // The indicator ships hidden (d-none) so a page where this script never executes does
        // not show a permanent "loading" state; reveal it only while the fetch is in flight.
        // Null-safe because the script also runs on help detail pages without the element.
        document.getElementById('helpSearchIndexLoading')?.classList.remove('d-none');
        const response = await fetch(`api/help/search-index/${this.language}.json`);
        if (!response.ok) {
            throw new Error('Search index unavailable');
        }

        const data = await response.json();
        this.features = Array.isArray(data.documents)
            ? data.documents.filter(feature => this.isValidFeature(feature))
            : [];
    }

    setupSearch() {
        const searchInput = document.getElementById('helpSearch');
        const searchBtn = document.getElementById('searchBtn');
        if (!searchInput || !searchBtn) {
            return;
        }

        searchInput.addEventListener('keyup', event => {
            if (event.key === 'Enter') {
                this.performSearch(searchInput.value);
            }
        });

        searchBtn.addEventListener('click', () => this.performSearch(searchInput.value));

        let debounceTimer;
        searchInput.addEventListener('input', event => {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(() => this.performSearch(event.target.value), 200);
        });
    }

    performSearch(query) {
        const searchResultsDiv = document.getElementById('searchResults');
        const featureListDiv = document.getElementById('featureList');
        if (!searchResultsDiv || !featureListDiv) {
            return;
        }

        const normalizedQuery = (query || '').trim();
        if (normalizedQuery.length < 2) {
            searchResultsDiv.classList.add('d-none');
            featureListDiv.classList.remove('d-none');
            searchResultsDiv.replaceChildren();
            return;
        }

        if (!this.indexReady) {
            // The initial fetch is still in flight or has failed: (re-)trigger it and run
            // the query once the index arrives. A repeated failure resurfaces the error
            // message via ensureIndexLoaded instead of leaving the search inert.
            this.ensureIndexLoaded().then(() => {
                if (!this.indexReady) {
                    return;
                }

                // Re-read the field instead of replaying the captured query: the user may
                // have shortened or replaced the text while the fetch was in flight - a
                // stale query would show results that no longer match the input. A value
                // below the threshold takes the normal topic-list restore branch.
                const searchInput = document.getElementById('helpSearch');
                this.performSearch(searchInput ? searchInput.value : query);
            });
            return;
        }

        const results = this.searchFeatures(normalizedQuery);
        // Reveal the aria-live region before mutating it: content inserted while the region
        // is display:none is never announced by screen readers.
        featureListDiv.classList.add('d-none');
        searchResultsDiv.classList.remove('d-none');
        searchResultsDiv.replaceChildren(results.length === 0
            ? this.createAlert('alert alert-warning', this.getText('textNoResults', this.language === 'en' ? 'No matching help topics found.' : 'Keine passenden Hilfethemen gefunden.'))
            : this.renderResults(results));
    }

    searchFeatures(query) {
        const q = query.toLowerCase();
        return this.features.filter(feature =>
            feature.title.toLowerCase().includes(q) ||
            feature.excerpt.toLowerCase().includes(q) ||
            feature.keywords.some(keyword => keyword.toLowerCase().includes(q)));
    }

    renderResults(features) {
        const grid = document.createElement('div');
        grid.className = 'help-topic-grid';

        for (const feature of features) {
            grid.appendChild(this.createFeatureCard(feature));
        }

        return grid;
    }

    createFeatureCard(feature) {
        const card = document.createElement('a');
        card.className = 'help-topic-card';
        card.href = `help/view/${encodeURIComponent(feature.id)}`;

        const label = document.createElement('span');
        label.className = 'help-topic-card-label';
        label.textContent = this.getText('textGuide', this.language === 'en' ? 'Guide' : 'Anleitung');

        const title = document.createElement('h3');
        title.textContent = feature.title;

        const excerpt = document.createElement('p');
        excerpt.textContent = feature.excerpt;

        const action = document.createElement('span');
        action.className = 'help-topic-card-action';
        action.textContent = this.getText('textOpenTopic', this.language === 'en' ? 'Open topic' : 'Thema oeffnen');

        card.append(label, title, excerpt, action);
        return card;
    }

    getText(key, fallback) {
        // Localized texts are rendered onto #searchResults as data-text-* attributes; the script also
        // runs on help detail pages without that element, so reads must stay null-safe.
        const value = document.getElementById('searchResults')?.dataset?.[key];
        return value || fallback;
    }

    createAlert(className, message) {
        const alert = document.createElement('div');
        alert.className = className;
        alert.textContent = message;
        return alert;
    }

    showError(message) {
        const searchResultsDiv = document.getElementById('searchResults');
        if (!searchResultsDiv) {
            return;
        }

        // Keep the server-rendered topic list visible and reachable: the topics still
        // work when only the search index fails, so hiding the list would dead-end the
        // whole help behind a transient error. The notice (with its retry button) is
        // rendered into #searchResults, which sits directly above the list.
        document.getElementById('featureList')?.classList.remove('d-none');

        // The localized retry button re-attempts the index fetch on demand - a transient
        // network failure must not dead-end the page behind a static message.
        const alert = this.createAlert('alert alert-warning', message);
        const retryButton = document.createElement('button');
        retryButton.type = 'button';
        retryButton.className = 'help-search-retry';
        retryButton.textContent = this.getText('textRetry', this.language === 'en' ? 'Try again' : 'Erneut versuchen');
        retryButton.addEventListener('click', () => this.retryIndexLoad());
        alert.appendChild(retryButton);

        // Reveal the aria-live region before mutating it (see performSearch).
        searchResultsDiv.classList.remove('d-none');
        searchResultsDiv.replaceChildren(alert);
    }

    // Explicit retry from the error notice: re-attempts the index fetch, then runs the
    // search with the current field value - a value below the two-character threshold
    // simply restores the topic list. A repeated failure re-shows the error (including
    // a fresh retry button) via ensureIndexLoaded.
    retryIndexLoad() {
        this.ensureIndexLoaded().then(() => {
            if (!this.indexReady) {
                return;
            }

            const searchInput = document.getElementById('helpSearch');
            this.performSearch(searchInput ? searchInput.value : '');
        });
    }

    isValidFeature(feature) {
        return feature
            && typeof feature.id === 'string'
            && this.featureIdPattern.test(feature.id)
            && typeof feature.title === 'string'
            && typeof feature.excerpt === 'string'
            && Array.isArray(feature.keywords)
            && feature.keywords.every(keyword => typeof keyword === 'string');
    }
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        window.helpPageManager = new HelpPageManager();
    });
} else {
    window.helpPageManager = new HelpPageManager();
}
