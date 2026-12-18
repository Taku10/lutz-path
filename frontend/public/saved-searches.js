// Saved searches are scoped to the signed-in user on this browser.
// Only acknowledge new listings on explicit action, even across page changes.
const limit = 5;

export function mountSearches(form, userId, api, escape, run, readQuery) {
  if (!userId) return;
  const key = 'lutzpath.searches.' + userId;
  const bar = document.createElement('div');
  bar.className = 'saved-searches';
  bar.innerHTML = `<button type="button" class="button save-search">Save search</button>
    <details><summary>Saved searches <span aria-live="polite"></span></summary>
      <p>Saved on this browser. New listings are checked when you open Explore.</p>
      <div class="search-list"></div>
    </details><small role="status"></small>`;
  form.after(bar);
  const message = bar.querySelector('[role=status]');
  const details = bar.querySelector('details');
  const list = bar.querySelector('.search-list');
  let searches = [];
  try {
    const stored = JSON.parse(localStorage.getItem(key));
    if (Array.isArray(stored)) searches = stored.filter(s => typeof s?.query === 'string' && Number.isFinite(Date.parse(s.since))).slice(0, limit);
  } catch {
    message.textContent = 'Could not read saved searches in this browser.';
  }

  function update(next, feedback) {
    try {
      localStorage.setItem(key, JSON.stringify(next));
      searches = next;
      message.textContent = feedback;
      render();
    } catch {
      message.textContent = 'Enable browser storage to update saved searches.';
    }
  }

  function label(query) {
    return [...new URLSearchParams(query)].map(([key, value]) =>
      key === 'remote' ? 'Remote only' : key === 'location' ? 'In ' + value : value
    ).join(' · ') || 'All open jobs';
  }

  bar.querySelector('.save-search').onclick = () => {
    const params = readQuery();
    if (params.has('closed')) {
      message.textContent = 'Choose open jobs to save a search.';
      return;
    }
    const query = params.toString();
    details.open = true;
    if (searches.some(s => s.query === query)) {
      message.textContent = 'Already saved.';
    } else if (searches.length >= limit) {
      message.textContent = 'Remove a search to save another.';
    } else {
      update([...searches, {query, since: new Date().toISOString()}], 'Search saved.');
    }
  };

  function render() {
    const summary = bar.querySelector('summary span');
    const counts = new Map();
    function showCount() {
      const fresh = [...counts.values()].filter(Boolean).length;
      summary.textContent = fresh ? ` · ${fresh} with new jobs` : `(${searches.length}/${limit})`;
    }
    showCount();
    list.innerHTML = searches.map(({query}) => `<div class="search-entry">
      <button class="run-search">${escape(label(query))}</button>
      <button class="new-listings" disabled>Checking…</button>
      <button class="read-search" hidden>Mark seen</button>
      <button class="remove-search" aria-label="Remove ${escape(label(query))}">Remove</button>
    </div>`).join('');
    searches.forEach(async (search, index) => {
      const entry = list.children[index];
      const params = new URLSearchParams(search.query);
      entry.querySelector('.run-search').onclick = () => run(new URLSearchParams(search.query));
      entry.querySelector('.remove-search').onclick = () => update(searches.filter(s => s !== search), 'Search removed.');
      const fresh = entry.querySelector('.new-listings');
      const seen = entry.querySelector('.read-search');
      params.set('since', search.since);
      const checked = new Date().toISOString();
      try {
        const {total} = await api('/jobs/discover?' + params);
        if (!list.contains(entry)) return;
        counts.set(search, total);
        showCount();
        fresh.textContent = total ? `${total} new` : 'No new jobs';
        fresh.disabled = !total;
        fresh.onclick = () => run(new URLSearchParams(params));
        seen.hidden = !total;
        seen.onclick = () => update(searches.map(s => s === search ? {...s, since: checked} : s), 'Marked as seen.');
      } catch {
        fresh.textContent = 'Check unavailable';
      }
    });
  }
  render();
}
