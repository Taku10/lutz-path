import { showJobs } from './job-browser.js';

import { mountSearches } from './saved-searches.js';

// Keep the current page when saving a job redraws the workspace.
let filters = new URLSearchParams();
let currentPage = 1, owner;

export function mountDiscovery(root, api, escape, save, trackedUrls, userId) {
  const results = root.querySelector('.discovery-results');
  const form = root.querySelector('.job-search');
  const toggle = form.querySelector('.filter-toggle');
  const options = form.querySelector('#more-options');
  const query = new URLSearchParams(location.hash.split('?')[1]);
  const keyword = query.get('keyword');
  const company = query.get('company');
  if (owner !== userId || keyword !== null || company !== null) {
    owner = userId;
    currentPage = 1;
    filters = new URLSearchParams();
    if (keyword) filters.set('q', keyword);
    if (company) filters.set('company', company);
    if (keyword !== null || company !== null) history.replaceState(history.state, '', '#discover');
  }

  function expand(open) {
    options.hidden = !open;
    toggle.setAttribute('aria-expanded', String(open));
  }
  toggle.onclick = () => expand(options.hidden);

  function populate() {
    form.elements.keyword.value = filters.get('q') || '';
    for (const name of ['location', 'company', 'level', 'closed']) {
      form.elements[name].value = filters.get(name) || '';
    }
    form.elements.remote.checked = filters.has('remote');
    expand(['company', 'level', 'closed'].some(key => filters.has(key)));
  }
  function readQuery() {
    const params = new URLSearchParams();
    for (const [key, value] of new FormData(form)) {
      if (value.trim()) params.set(key === 'keyword' ? 'q' : key, value.trim());
    }
    return params;
  }
  function run(params) {
    filters = params;
    populate();
    load(1);
  }
  form.onreset = event => {
    event.preventDefault();
    run(new URLSearchParams());
  };
  form.onsubmit = event => {
    event.preventDefault();
    run(readQuery());
  };
  populate();
  mountSearches(form, userId, api, escape, run, readQuery);
  const mode = document.createElement('div');
  mode.className = 'new-mode';
  mode.innerHTML = 'Showing new listings only <button class="button">Show all matches</button>';
  mode.querySelector('button').onclick = () => {
    filters.delete('since');
    run(filters);
  };
  results.before(mode);

  async function load(page) {
    currentPage = page;
    mode.hidden = !filters.has('since');
    const loading = document.createElement('p');
    loading.textContent = 'Loading listings…';
    results.replaceChildren(loading);
    try {
      const data = await api(`/jobs/discover?page=${page}&${filters}`);
      // A newer search may have finished first.
      if (!results.contains(loading)) return;
      const company = form.elements.company;
      if (company.options.length === 1) {
        for (const name of data.employers || []) company.add(new Option(name, name));
        company.value = filters.get('company') || '';
      }
      if (!data.items.length && page > 1) return load(1);
      if (!data.total) {
        results.textContent = filters.size ? 'No matches. Try changing your filters.'
          : 'No listings yet. Check that discovery is enabled and refresh in a moment.';
        return;
      }

      results.innerHTML = `
        <div class="result-pager">
          <button class="button" id="previous-page" ${page === 1 ? 'disabled' : ''}>Previous</button>
          <span>Page ${page} · ${data.total.toLocaleString()} ${data.total === 1 ? 'job' : 'jobs'}</span>
          <button class="button" id="next-page" ${data.hasNext ? '' : 'disabled'}>Next</button>
        </div><div class="result-body"></div>`;
      showJobs(results.querySelector('.result-body'), data.items.map(job => ({job})), api, escape, save, trackedUrls);
      results.querySelector('#previous-page').onclick = () => load(page - 1);
      results.querySelector('#next-page').onclick = () => load(page + 1);
    } catch {
      if (results.contains(loading)) results.textContent = 'Could not load jobs. Search again to retry.';
    }
  }
  load(currentPage);
}
