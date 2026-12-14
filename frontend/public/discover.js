import { showJobs } from './job-browser.js';

// Keep the current page when saving a job redraws the workspace.
let filters = new URLSearchParams();
let currentPage = 1;

export function mountDiscovery(root, api, escape, save, trackedUrls) {
  const results = root.querySelector('.discovery-results');
  const form = root.querySelector('form');
  form.elements.keyword.value = filters.get('q') || '';
  for (const name of ['location', 'provider', 'level', 'closed']) {
    form.elements[name].value = filters.get(name) || '';
  }
  form.elements.remote.checked = filters.has('remote');
  const toggle = form.querySelector('.filter-toggle');
  const options = form.querySelector('#more-options');
  function expand(open) {
    options.hidden = !open;
    toggle.setAttribute('aria-expanded', String(open));
  }
  toggle.onclick = () => expand(options.hidden);
  expand(['company', 'provider', 'level', 'closed'].some(key => filters.has(key)));
  form.onreset = () => {
    expand(false);
    filters = new URLSearchParams();
    load(1);
  };

  form.onsubmit = event => {
    event.preventDefault();
    filters = new URLSearchParams();
    for (const [key, value] of new FormData(form)) {
      if (value.trim()) filters.set(key === 'keyword' ? 'q' : key, value.trim());
    }
    load(1);
  };

  async function load(page) {
    currentPage = page;
    const loading = document.createElement('p');
    loading.textContent = 'Loading listings…';
    results.replaceChildren(loading);
    try {
      const data = await api(`/jobs/discover?page=${page}&${filters}`);
      // A newer search may have finished first.
      if (!results.contains(loading)) return;
      const company = form.elements.company;
      if (company.options.length === 1) {
        for (const name of data.employers) company.add(new Option(name, name));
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
