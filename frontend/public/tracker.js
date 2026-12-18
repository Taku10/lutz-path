export const stages = {
  saved: ['Saved', 'NotApplied'],
  applied: ['Applied', 'Assessment'],
  interviews: ['Interview'],
  offers: ['Offer', 'Accepted'],
  archived: ['Rejected', 'Withdrawn']
};

export function belongsTo(view, status) {
  if (view === 'applications') return !stages.saved.includes(status);
  return !Object.hasOwn(stages, view) || stages[view].includes(status);
}

export function board(entries, escape, badge, nextStep) {
  const columns = { saved:'Saved', applied:'Applied', interviews:'Interview', offers:'Offers', archived:'Archived' };
  return '<div class="stage-board">' + Object.entries(columns).map(([key, title]) => {
    const cards = entries.filter(({application}) => belongsTo(key, application.status));
    return `<section class="stage-column"><h2>${title} <span>${cards.length}</span></h2>
      ${cards.map(({job, application}) => `<article>
        <small>${escape(job.company)}</small>
        <button class="role-name" data-action="job-detail" data-id="${job.id}">${escape(job.title)}</button>
        ${badge(application.status)}
        ${nextStep(application)}
      </article>`).join('')}
    </section>`;
  }).join('') + '</div>';
}

export async function showHistory(root, api, statusLabel, formatDate) {
  try {
    const events = await api('/applications/' + root.dataset.history + '/history');
    root.replaceChildren(...events.map(({status, changedUtc}) => {
      const item = document.createElement('li');
      item.textContent = statusLabel(status) + ' · ' + (changedUtc
        ? formatDate(changedUtc, {year:'numeric',hour:'numeric',minute:'2-digit'}) : 'Initial record');
      return item;
    }));
    if (!events.length) root.textContent = 'No status changes yet.';
  } catch {
    root.textContent = 'History unavailable. Reopen this job to try again.';
  }
}
