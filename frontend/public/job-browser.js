import { icon } from './icons.js';

// Remember the highlighted posting across workspace refreshes, separately for each view.
const selections = new Map();

export function companyMark(company, escape) {
  const colors = { Stripe: '#635bff', Notion: '#222', Discord: '#5865f2', Ramp: '#29664c', Zoox: '#16616b' };
  const color = Object.hasOwn(colors, company) ? colors[company] : 'var(--action)';
  return `<span class="company-mark" aria-hidden="true" style="background:${color}">${escape(company.charAt(0).toUpperCase())}</span>`;
}

export function showJobs(root, rows, api, escape, save, tracked = new Set()) {
  const view = location.hash;
  const phone = matchMedia('(max-width: 820px)');
  const previous = rows.findIndex(row => row.job.jobUrl === selections.get(view));
  const selected = Math.max(0, previous);
  root.innerHTML = `<div class="job-browser">
    <div class="result-list">${rows.map(({job, score}, i) => `
      <button class="result-item" type="button" data-index="${i}">
        ${companyMark(job.company, escape)}
        <span><span class="result-company">${escape(job.company)}</span>
          <strong>${escape(job.title)}</strong>
          <small>${escape(job.location || 'Location unspecified')}</small>
          ${score ? `<span class="fit">${score}% match</span>` : ''}
        </span>
        ${tracked.has(job.jobUrl) ? '<small>In Jobs</small>' : icon('chevron')}
      </button>`).join('')}</div>
    <article class="posting panel" aria-label="Job details"></article>
  </div>`;
  const browser = root.querySelector('.job-browser');
  const panel = root.querySelector('.posting');
  const buttons = root.querySelectorAll('.result-item');
  buttons.forEach((button, i) => button.onclick = () => select(i, true));

  async function select(index, clicked) {
    const {job, score, reasons} = rows[index];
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
        <a class="button primary" target="_blank" rel="noopener noreferrer" href="${escape(job.jobUrl)}">Employer site ↗</a>
        ${job.closedUtc ? '' : tracked.has(job.jobUrl) ? '<a class="button" href="#jobs">In Jobs</a>' :
          `<button class="button save-posting">${icon('bookmark')} Save job</button>`}
      </div>
      ${score ? `<section class="match-note"><strong>${score}% match</strong><div>${escape(reasons.join(' · '))}</div></section>` : ''}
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
    const saveButton = panel.querySelector('.save-posting');
    if (saveButton) {
      saveButton.disabled = true;
      saveButton.onclick = () => save(job);
    }

    // A new selection replaces this element, so earlier responses cannot overwrite it.
    const body = panel.querySelector('.posting-text');
    try {
      const params = new URLSearchParams({ board: job.boardToken, id: job.id });
      const details = await api('/jobs/discover/details?' + params);
      if (details.closedUtc && saveButton) saveButton.replaceWith('Closed');
      body.textContent = details.description || 'Visit the employer site for the full description.';
      if (saveButton && details.description) {
        saveButton.onclick = () => save({ ...job, description: details.description });
      }
    } catch {
      body.textContent = 'Description unavailable. You can still view the posting on the employer site.';
    } finally {
      if (saveButton) saveButton.disabled = false;
    }
  }
  select(selected, false);
  if (selected && !phone.matches) buttons[selected].parentElement.scrollTop = buttons[selected].offsetTop;
}
