import { showJobs, companyMark } from './job-browser.js';

export async function mountRecommendations(root, user, api, escape, save, limit = 25, trackedUrls = new Map()) {
  if (!user) {
    root.innerHTML = '<p>Create a profile to get job recommendations.</p>';
    return;
  }
  const { skills, interests, preferredLocations, preferredLevel } = user;
  const preferences = { skills, interests, preferredLocations, preferredLevel };
  if (!Object.values(preferences).some(Boolean)) {
    root.innerHTML = '<p>Edit your preferences to get started. Try an interest like Software or a location like Chicago.</p>';
    return;
  }
  root.innerHTML = '<p>Finding matching roles…</p>';
  try {
    const matches = await api('/jobs/recommendations/' + user.id, {
      method: 'POST', body: JSON.stringify(preferences)
    });
    if (!matches.length) {
      root.innerHTML = '<p>No new matches. Try broader preferences or <a href="#discover">browse all jobs</a>.</p>';
      return;
    }
    if (limit === 25) {
      showJobs(root, matches, api, escape, save, trackedUrls);
      return;
    }
    root.innerHTML = matches.slice(0, limit).map(({ job, reasons }, index) => `
      <div class="discovery-row">
        ${companyMark(job.company, escape)}
        <div><a href="${escape(job.jobUrl)}" target="_blank" rel="noopener noreferrer">${escape(job.title)}</a>
          <div>${escape(job.company)} · ${escape(job.location || 'Location unspecified')}</div>
          <div>${escape(reasons.join(' · '))}</div>
        </div>
        <button class="button" data-match="${index}">Save job</button>
      </div>`).join('');
    for (const button of root.querySelectorAll('[data-match]')) {
      button.onclick = async () => {
        button.disabled = true;
        try { await save(matches[button.dataset.match].job, true); }
        finally { button.disabled = false; }
      };
    }
  } catch (error) {
    root.textContent = error.message;
  }
}
