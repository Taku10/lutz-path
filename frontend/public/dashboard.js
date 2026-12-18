import { drawLandscape } from './landscape.js';

export function applicationStats(applications) {
  const submitted = applications.filter(a => !['Saved', 'NotApplied'].includes(a.status));
  const total = submitted.length;
  const interviews = submitted.filter(a => a.status === 'Interview').length;
  const offers = submitted.filter(a => ['Offer','Accepted'].includes(a.status)).length;
  const share = count => total ? Math.round(100 * count / total) + '%' : '—';
  return { total, interviews, offers, interviewShare: share(interviews), offerShare: share(offers) };
}

export function weeklyActivity(applications, now = new Date()) {
  const monday = new Date(now);
  monday.setHours(0, 0, 0, 0);
  monday.setDate(monday.getDate() - (monday.getDay() + 6) % 7 - 49);
  const dates = applications.filter(a => a.dateApplied && !['Saved', 'NotApplied'].includes(a.status))
    .map(a => new Date(a.dateApplied));
  return Array.from({ length: 8 }, () => {
    const start = new Date(monday);
    monday.setDate(monday.getDate() + 7);
    const count = dates.filter(date => date >= start && date < monday && date <= now).length;
    return { label: start.toLocaleDateString('en-US', { month: 'short', day: 'numeric' }), count };
  });
}

export async function mountDashboard(root, api, escape, applications, admin, user, reminders) {
  const stats = applicationStats(applications);
  const now = new Date();
  const greeting = now.getHours() < 12 ? 'Good morning' : now.getHours() < 18 ? 'Good afternoon' : 'Good evening';
  const pending = reminders.filter(r => !r.completed).sort((a,b) => new Date(a.dueDate) - new Date(b.dueDate));
  const weeks = weeklyActivity(applications, now);
  const peak = Math.max(...weeks.map(week => week.count));
  const firstVisit = applications.length === 0;
  const preferences = user && [user.skills, user.interests, user.preferredLocations, user.preferredLevel].some(Boolean);
  const overdue = pending.filter(r => new Date(r.dueDate) < now).length;
  const nextStep = firstVisit ? 'Save your first job to start tracking applications and follow-ups.'
    : overdue ? `You have ${overdue} overdue ${overdue === 1 ? 'reminder' : 'reminders'}.`
    : pending.length ? `You have ${pending.length} upcoming ${pending.length === 1 ? 'reminder' : 'reminders'}.`
    : 'You’re all caught up on reminders.';
  root.innerHTML = `
    <div class="home-intro">
      <div><span>${now.toLocaleDateString('en-US', {weekday:'long', month:'long', day:'numeric'})}</span>
      <h1>${greeting}${user ? ', ' + escape(user.firstName) : ''}.</h1>
      <p>${nextStep}</p>
      <div class="home-actions">
        ${pending.length ? '<a class="button primary" href="#reminders">Review reminders</a>'
          : '<a class="button primary" href="#discover">Find jobs</a>'}
        <button class="button" data-action="new-job">Add a job</button>
      </div></div>
      <svg class="landscape" aria-hidden="true" viewBox="0 0 480 165"><circle cx="300" cy="82" r="49" fill="#ffbc78"/></svg>
    </div>
    ${firstVisit ? `<section class="panel onboarding">
      <h2>Set up your job search</h2>
      <div class="home-actions">
        <button class="button" data-action="edit-profile">${preferences ? 'Edit' : 'Set'} job preferences</button>
        <a class="button" href="#resumes">Prepare a resume</a>
      </div>
    </section>` : `
    <section class="panel">
      <h2 class="sr-only">Application progress</h2>
      <div class="dashboard-stats">
        <div><a href="#applications">Submitted</a><strong>${stats.total}</strong></div>
        <div><a href="#interviews">Interview stage</a><strong>${stats.interviews} · ${stats.interviewShare}</strong></div>
        <div>Offers<strong>${stats.offers} · ${stats.offerShare}</strong></div>
        <div><a href="#saved">Saved jobs</a><strong>${applications.filter(a => ['NotApplied','Saved'].includes(a.status)).length}</strong></div>
      </div>
      <p class="form-hint">Percentages show the current share of submitted applications.</p>
    </section>
    <div class="home-grid">
      <section class="panel"><h2>Application activity</h2>
        <small>By application date · Last 8 weeks</small>
        ${peak ? `<div class="week-chart">${weeks.map(w => `
          <div><b>${w.count}</b><svg aria-hidden="true"><rect width="100%" y="${100 - w.count / peak * 100}%" height="${w.count / peak * 100}%" rx="4"/></svg><small>${w.label}</small></div>`).join('')}</div>`
          : '<p>Add an application date to see your weekly progress.</p><a href="#jobs">Open tracker →</a>'}
      </section>
      <section class="panel"><h2>Coming up</h2>
        ${pending.slice(0,3).map(r => `<div class="dashboard-line"><div>
          <button class="reminder-title" data-action="edit-reminder" data-id="${r.id}">${escape(r.title)}</button>
          <small>${new Date(r.dueDate) < now ? 'Overdue · ' : ''}${new Date(r.dueDate).toLocaleString(undefined,{dateStyle:'medium', timeStyle:'short'})}</small></div>
          <button class="button" data-action="toggle-reminder" data-id="${r.id}" aria-label="Complete: ${escape(r.title)}">Done</button></div>`).join('') ||
          '<p>Set a reminder for your next interview or follow-up.</p><button class="button" data-action="new-reminder">Add reminder</button>'}
        ${pending.length ? '<a href="#reminders">All reminders →</a>' : ''}
      </section>
    </div>`}
    <section class="panel" ${preferences ? '' : 'hidden'}><h2>Picked for you</h2><div class="discovery-results" id="home-matches"></div>
      <a href="#recommended">View recommendations →</a></section>
    ${!firstVisit && !preferences ? '<section class="panel"><h2>Get job recommendations</h2><button class="button" data-action="edit-profile">Set job preferences</button></section>' : ''}
    <section class="panel" id="open-jobs">Loading jobs…</section>`;

  drawLandscape(root.querySelector('.landscape'));
  const summary = root.querySelector('#open-jobs');
  try {
    const jobs = await api('/jobs/dashboard');
    summary.innerHTML = `<h2>${jobs.total} open jobs</h2>` +
      jobs.byCompany.slice(0, 5).map(item => `<div class="dashboard-line"><a href="#discover?company=${encodeURIComponent(item.company)}">${escape(item.company)}</a><strong>${item.count}</strong></div>`).join('') +
      '<a href="#discover">Browse open jobs →</a>';
  } catch (error) {
    summary.textContent = error.message;
  }
}

export async function mountAdmin(root, api, escape) {
  root.innerHTML = `
    <section class="panel detail-panel">
      <h2>Employer boards</h2>
      <p class="form-hint">Changes apply to everyone. Enter a board token such as zoox, then choose Sync now.</p>
      <form class="discovery-filters toolbar">
        <input class="filter-select" name="name" required maxlength="100" placeholder="Company name" aria-label="Company name">
        <select class="filter-select" name="provider" aria-label="Provider"><option>Greenhouse</option><option>Lever</option><option>Ashby</option><option>SmartRecruiters</option></select>
        <input class="filter-select" name="boardToken" required maxlength="100" placeholder="Board token" aria-label="Board token">
        <button class="button primary">Add board</button>
      </form>
      <p role="status"></p>
      <div id="boards"></div>
    </section>`;

  const message = root.querySelector('[role=status]');
  const form = root.querySelector('form');
  const path = '/jobs/employers';

  async function refresh() {
    const boards = await api(path);
    root.querySelector('#boards').innerHTML = boards.map(board => `
      <div class="dashboard-line">
        <div><strong>${escape(board.name)}</strong> · ${escape(board.provider)} / ${escape(board.boardToken)}
          <small>${board.enabled ? 'Enabled' : 'Disabled'} · Last successful sync: ${board.lastSuccess ? new Date(board.lastSuccess).toLocaleString() : 'Never'}</small>
          ${board.lastAttemptFailed ? '<small>Last sync failed. Previous listings kept.</small>' : ''}
        </div>
        <button class="button" data-board="${board.id}" data-operation="sync" ${board.enabled ? '' : 'disabled'}>Sync now</button>
        <button class="button" data-board="${board.id}" data-operation="enabled" data-enable="${!board.enabled}">${board.enabled ? 'Disable' : 'Enable'}</button>
      </div>`).join('');
  }

  async function update(url, options, success) {
    const buttons = root.querySelectorAll('button:not(:disabled)');
    buttons.forEach(button => button.disabled = true);
    message.textContent = 'Updating…';
    try {
      await api(url, options);
      message.textContent = success;
    } catch (error) {
      message.textContent = error.message;
    } finally {
      buttons.forEach(button => button.disabled = false);
    }
    try { await refresh(); } catch (error) { message.textContent = error.message; }
  }

  form.onsubmit = event => {
    event.preventDefault();
    const body = Object.fromEntries(new FormData(form));
    update(path, { method: 'POST', body: JSON.stringify(body) }, 'Board added. Choose Sync now to fetch jobs.');
  };
  root.querySelector('#boards').onclick = event => {
    const button = event.target.closest('[data-board]');
    if (!button) return;
    const url = path + '/' + button.dataset.board + '/' + button.dataset.operation;
    if (button.dataset.operation === 'sync') {
      update(url, { method: 'POST', signal: AbortSignal.timeout(120000) }, 'Sync complete.');
    } else {
      update(url, { method: 'PUT', body: button.dataset.enable }, 'Board updated.');
    }
  };
  try { await refresh(); } catch (error) {
    message.textContent = error.message;
  }
}
