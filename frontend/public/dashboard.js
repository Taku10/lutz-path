import { drawLandscape } from './landscape.js';

export function applicationStats(applications) {
  const submitted = applications.filter(a => !['Saved', 'NotApplied'].includes(a.status));
  const total = submitted.length;
  const interviews = submitted.filter(a => a.status === 'Interview').length;
  const offers = submitted.filter(a => a.status === 'Offer').length;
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
  root.innerHTML = `
    <div class="home-intro">
      <div><span>${now.toLocaleDateString('en-US', {weekday:'long', month:'long', day:'numeric'})}</span>
      <h1>${greeting}${user ? ', ' + escape(user.firstName) : ''}.</h1>
      <span>${pending.length ? pending.length + (pending.length === 1 ? ' reminder' : ' reminders') + ' to review.' : 'No pending reminders.'}</span></div>
      <svg class="landscape" aria-hidden="true" viewBox="0 0 480 165"><circle cx="300" cy="82" r="49" fill="#ffbc78"/></svg>
    </div>
    <section class="panel">
      <h2 class="sr-only">Application progress</h2>
      <div class="dashboard-stats">
        <div>Submitted<strong>${stats.total}</strong></div>
        <div>Interview stage<strong>${stats.interviews} · ${stats.interviewShare}</strong></div>
        <div>Offers<strong>${stats.offers} · ${stats.offerShare}</strong></div>
        <div>Saved jobs<strong>${applications.filter(a => a.status === 'Saved').length}</strong></div>
      </div>
      <p class="form-hint">Percentages show the current share of submitted applications.</p>
    </section>
    <div class="home-grid">
      <section class="panel"><h2>Application activity</h2>
        <small>By application date · Last 8 weeks</small>
        ${peak ? `<div class="week-chart">${weeks.map(w => `
          <div><b>${w.count}</b><svg aria-hidden="true"><rect width="100%" y="${100 - w.count / peak * 100}%" height="${w.count / peak * 100}%" rx="4"/></svg><small>${w.label}</small></div>`).join('')}</div>`
          : '<p>Add an application date to see your weekly progress.</p><a href="#applications">View applications →</a>'}
      </section>
      <section class="panel"><h2>Coming up</h2>
        ${pending.slice(0,3).map(r => `<div class="dashboard-line"><div><strong>${escape(r.title)}</strong>
          <small>${new Date(r.dueDate) < now ? 'Overdue · ' : ''}${new Date(r.dueDate).toLocaleString(undefined,{dateStyle:'medium', timeStyle:'short'})}</small></div></div>`).join('') ||
          '<p>Add a reminder for your next interview or follow-up.</p>'}
        <a href="#reminders">View reminders →</a>
      </section>
    </div>
    <section class="panel"><h2>Picked for you</h2><div class="discovery-results" id="home-matches"></div>
      <a href="#recommended">View recommendations →</a></section>
    <section class="panel" id="open-jobs">Loading jobs…</section>
    <section class="panel" ${admin ? '' : 'hidden'}>
      <h2>Employer boards</h2>
      <p class="form-hint">Changes apply to everyone. Enter a board token such as zoox, then choose Sync now.</p>
      <form class="discovery-filters toolbar">
        <input class="filter-select" name="name" required maxlength="100" placeholder="Company name" aria-label="Company name">
        <select class="filter-select" name="provider" aria-label="Provider"><option>Greenhouse</option><option>Lever</option><option>Ashby</option></select>
        <input class="filter-select" name="boardToken" required maxlength="100" placeholder="Board token" aria-label="Board token">
        <button class="button primary">Add board</button>
      </form>
      <p role="status"></p>
      <div id="boards"></div>
    </section>`;

  drawLandscape(root.querySelector('.landscape'));
  const message = root.querySelector('[role=status]');
  const form = root.querySelector('form');
  const path = '/jobs/employers';

  async function refresh() {
    const [jobs, boards] = await Promise.all([api('/jobs/dashboard'), admin ? api(path) : []]);
    root.querySelector('#open-jobs').innerHTML = `<h2>${jobs.total} open jobs</h2>` +
      jobs.byCompany.map(item => `<div class="dashboard-line"><div>${escape(item.company)}</div><strong>${item.count}</strong></div>`).join('');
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
    root.querySelector('#open-jobs').textContent = error.message;
  }
}
