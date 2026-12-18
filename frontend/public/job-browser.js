import { icon } from './icons.js';

// Remember the highlighted posting across workspace refreshes, separately for each view.
const selections = new Map();

export function companyMark(company, escape) {
  return `<span class="company-mark" aria-hidden="true" data-company="${escape(company)}">${escape(company.charAt(0).toUpperCase())}</span>`;
}

export function showJobs(root, rows, api, escape, save, tracked = new Map()) {
  const view = location.hash;
  const phone = matchMedia('(max-width: 820px)');
  const previous = rows.findIndex(row => row.job.jobUrl === selections.get(view));
  const selected = Math.max(0, previous);
  root.innerHTML = `<div class="job-browser">
    <div class="result-list">${rows.map(({job, reasons}, i) => `
      <button class="result-item" type="button" data-index="${i}">
        ${companyMark(job.company, escape)}
        <span><span class="result-company">${escape(job.company)}</span>
          <strong>${escape(job.title)}</strong>
          <small>${escape(job.location || 'Location unspecified')}</small>
          ${reasons?.length ? `<span class="fit">${escape(reasons[0])}</span>` : ''}
        </span>
        ${tracked.has(job.jobUrl) ? '<small>Saved</small>' : icon('chevron')}
      </button>`).join('')}</div>
    <article class="posting panel" aria-label="Job details"></article>
  </div>`;
  const browser = root.querySelector('.job-browser');
  const panel = root.querySelector('.posting');
  const buttons = root.querySelectorAll('.result-item');
  buttons.forEach((button, i) => button.onclick = () => select(i, true));

  async function select(index, clicked) {
    const {job, reasons, unmatched} = rows[index];
    selections.set(view, job.jobUrl);
    buttons.forEach((button, i) => button.setAttribute('aria-pressed', String(i === index)));
    browser.classList.toggle('reading', clicked);
    const tags = [job.level, job.remote ? 'Remote' : '', job.closedUtc ? 'Closed' : ''].filter(Boolean);
    panel.innerHTML = `<button class="back-results">← Back to results</button>
      <div class="posting-brand">${companyMark(job.company, escape)} ${escape(job.company)}</div>
      <h2>${escape(job.title)}</h2>
      <div class="posting-meta">${escape(job.location || 'Location unspecified')}</div>
      <div class="posting-tags">${tags.map(tag => `<span>${escape(tag)}</span>`).join('')}</div>
      <div class="posting-actions">
        ${tracked.has(job.jobUrl) ? `<a class="button primary" href="#job/${tracked.get(job.jobUrl)}">View in Tracker</a>` :
          job.closedUtc ? '' : `<button class="button primary quick-save" disabled>${icon('bookmark')} Save job</button>
            <button class="button save-posting" disabled>Edit before saving</button>`}
        <a class="button" target="_blank" rel="noopener noreferrer" href="${escape(job.jobUrl)}">Employer site ↗</a>
      </div>
      ${reasons?.length ? `<section class="match-note"><strong>Why this role</strong><div>${escape(reasons.join(' · '))}</div>
        ${unmatched?.length ? `<div class="match-gaps">Preferences outside this match · ${escape(unmatched.join(' · '))}</div>` : ''}</section>` : ''}
      <h3>About the role</h3><div class="posting-text" aria-live="polite">Loading description…</div>`;
    panel.scrollTop = 0;
    const back = panel.querySelector('.back-results');
    back.onclick = () => {
      browser.classList.remove('reading');
      buttons[index].focus();
    };
    if (phone.matches && clicked) {
      back.focus();
      panel.scrollIntoView({block:'start'});
    }
    const actions = panel.querySelector('.posting-actions');
    const saveButtons = actions.querySelectorAll('button');
    let listing = job;
    for (const button of saveButtons) {
      button.onclick = async () => {
        saveButtons.forEach(item => item.disabled = true);
        try { await save(listing, button.classList.contains('quick-save')); }
        finally { saveButtons.forEach(item => item.disabled = false); }
      };
    }

    // A new selection replaces this element, so earlier responses cannot overwrite it.
    const body = panel.querySelector('.posting-text');
    try {
      const params = new URLSearchParams({ board: job.boardToken, id: job.id });
      const details = await api('/jobs/discover/details?' + params);
      if (details.closedUtc && !job.closedUtc) {
        saveButtons.forEach(button => button.remove());
        actions.prepend('Closed');
      }
      body.textContent = details.description || 'Visit the employer site for the full description.';
      if (details.description) listing = { ...job, description: details.description };
    } catch {
      body.textContent = 'Description unavailable. You can still view the posting on the employer site.';
    } finally {
      saveButtons.forEach(button => button.disabled = false);
    }
  }
  select(selected, false);
  if (selected && !phone.matches) buttons[selected].parentElement.scrollTop = buttons[selected].offsetTop;
}
