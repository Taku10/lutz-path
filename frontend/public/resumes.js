const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'})[c]);
let context, version = 0, timer;
export function configureResumes(options) { context = options; }
async function request(path = '', options = {}) {
  const response = await fetch('/api/resumes' + path, {
    ...options, headers: { 'X-LutzPath': '1', ...(options.body instanceof FormData ? {} : {'Content-Type':'application/json'}) },
    signal: AbortSignal.timeout(25000)
  });
  if (!response.ok) { const problem = await response.json().catch(() => ({})); throw new Error(problem.detail || problem.title || 'Resume Service is unavailable. Try again later.'); }
  return response.status === 204 ? null : response.json();
}
const userQuery = user => '?userId=' + user;
const button = (text, action, id = '', primary = false) => `<button class="button${primary ? ' primary' : ''}" type="button" data-resume-action="${action}" data-id="${id}">${esc(text)}</button>`;
const field = (label, html) => `<label class="field"><span>${esc(label)}</span>${html}</label>`;
function dialog(title, body, onSubmit, submit = 'Save') {
  document.querySelector('#resume-editor')?.remove();
  const node = document.createElement('dialog'); node.id = 'resume-editor'; node.className = 'resume-dialog';
  node.setAttribute('aria-labelledby', 'resume-dialog-title');
  node.innerHTML = `<form><div class="dialog-heading"><div><h2 id="resume-dialog-title">${esc(title)}</h2></div><button type="button" class="button" data-close>Close</button></div><div class="form-body">${body}<p role="alert" class="form-error" hidden></p></div>${onSubmit ? `<div class="dialog-footer"><button class="button primary" type="submit">${esc(submit)}</button></div>` : ''}</form>`;
  document.body.append(node); node.querySelector('[data-close]').onclick = () => node.close();
  node.addEventListener('close', () => node.remove());
  if (onSubmit) node.querySelector('form').onsubmit = async event => {
    event.preventDefault();
    const submitButton = node.querySelector('[type=submit]'); submitButton.disabled = true;
    const error = node.querySelector('[role=alert]'); error.hidden = true;
    try { await onSubmit(new FormData(event.target), node); }
    catch (ex) { error.textContent = ex.message; error.hidden = false; }
    finally { submitButton.disabled = false; }
  };
  node.showModal(); return node;
}

export function renderResumes() {
  queueMicrotask(() => mount());
  return `<div class="page-heading"><div><p class="eyebrow">Your documents</p><h1>Resumes</h1><p class="page-description">Manage your original resume and the versions you send to employers.</p></div></div><div id="resume-workspace" aria-live="polite">Loading resumes…</div>`;
}
function resumeSteps(data) {
  const steps = [
    ['Approve a master', data.masters.some(item => item.approved), '#master-library'],
    ['Create a profile', data.profiles.length > 0, '#tailoring-profiles'],
    ['Tailor for a role', data.drafts.length > 0, '#jobs'],
    ['Review and export', data.documents.length > 0, '#tailored-library']
  ];
  const next = steps.findIndex(([, done]) => !done);
  return `<ol class="resume-steps" aria-label="Resume preparation">${steps.map(([label, done, target], i) =>
    `<li><button type="button" data-step="${target}" ${next === i ? 'aria-current="step"' : ''}>
      <span aria-hidden="true">${done ? '✓' : i + 1}</span>${label}${done ? ' <small>Done</small>' : ''}
    </button></li>`).join('')}</ol>`;
}

function configureUpload(root, user) {
  const form = root.querySelector('#resume-upload');
  const file = form.elements.file;
  const submit = form.querySelector('button');
  const error = form.querySelector('[role=alert]');
  function validate(files) {
    const valid = files.length === 1 && files[0].name.toLowerCase().endsWith('.docx') && files[0].size <= 2 * 1024 * 1024;
    error.textContent = valid ? '' : 'Choose one .docx file up to 2 MB.';
    error.hidden = valid;
    if (!valid) file.value = '';
    return valid;
  }
  form.ondragover = event => {
    event.preventDefault();
    form.classList.add('upload-ready');
  };
  form.ondragleave = () => form.classList.remove('upload-ready');
  form.ondrop = event => {
    event.preventDefault();
    form.classList.remove('upload-ready');
    if (validate(event.dataTransfer.files)) file.files = event.dataTransfer.files;
  };
  file.onchange = () => validate(file.files);
  form.onsubmit = async event => {
    event.preventDefault();
    if (!validate(file.files)) return;
    submit.disabled = true;
    submit.textContent = 'Uploading…';
    try {
      const master = await request('/masters' + userQuery(user), {method:'POST', body:new FormData(form)});
      if (!root.isConnected || context.userId() !== user) return;
      await mount();
      if (root.isConnected && context.userId() === user) openMaster(master, user);
    } catch (ex) {
      error.textContent = ex.message;
      error.hidden = false;
    } finally {
      submit.disabled = false;
      submit.textContent = 'Upload master resume';
    }
  };
}

function draftItems(data, user) {
  return `${data.drafts.map(d => `<article><strong>${esc(d.jobTitle)}</strong><p>${esc(d.status)} · ${new Date(d.createdAt).toLocaleString()}</p>${d.error ? `<p class="form-error">${esc(d.error)}</p>` : ''}${button('Open draft','draft',d.id)}${data.documents.filter(doc => doc.draftId === d.id).map(doc => `<div class="resume-document"><a class="button" href="/api/resumes/documents/${doc.id}/download${userQuery(user)}">Word version ${doc.id}</a> ${doc.submitted ? '<span>Marked submitted</span>' : button('Mark submitted','submitted',doc.id)}</div>`).join('')}</article>`).join('') || '<p>Your tailored drafts will appear here.</p>'}`;
}

const generating = data => data.drafts.some(d => ['Queued', 'Generating'].includes(d.status));

// Refresh only drafts so progress updates do not discard a selected file or close profile instructions.
function watchDrafts(root, user, generation) {
  const current = () => root.isConnected && version === generation && context.userId() === user;
  timer = setTimeout(async () => {
    if (!current()) return;
    const heading = root.querySelector('#tailored-library');
    const items = heading.parentElement.querySelector('.resume-items');
    try {
      const data = await request(userQuery(user));
      if (!current()) return;
      heading.querySelector('span').textContent = data.drafts.length;
      const html = draftItems(data, user);
      if (items.innerHTML !== html) items.innerHTML = html;
      if (generating(data)) watchDrafts(root, user, generation);
    } catch {
      if (!current()) return;
      const retry = document.createElement('button');
      retry.className = 'button';
      retry.textContent = 'Draft refresh failed. Try again';
      retry.onclick = () => {
        retry.remove();
        watchDrafts(root, user, generation);
      };
      items.prepend(retry);
    }
  }, 4000);
}

async function mount() {
  clearTimeout(timer);
  const generation = ++version, user = context.userId();
  const root = document.querySelector('#resume-workspace'); if (!root) return;
  if (!user) { root.textContent = 'Create or select a profile first.'; return; }
  try {
    const [data, settings] = await Promise.all([request(userQuery(user)), request('/settings')]);
    if (generation !== version || context.userId() !== user || !root.isConnected) return;
    root.innerHTML = `${resumeSteps(data)}${!settings.configured ? '<div class="resume-notice">Draft generation is unavailable. You can still upload a resume and save tailoring profiles.</div>' : `<div class="resume-notice">AI provider: OpenAI · ${esc(settings.model)}. Generating sends your approved master, job description and instructions to OpenAI.</div>`}
      <div class="detail-grid resume-library"><section class="panel detail-panel"><h2 id="master-library" tabindex="-1">Master resume <span>${data.masters.length}</span></h2><p>Review and approve the text after uploading. Each upload creates a new version.</p><form id="resume-upload"><strong>Drop a file here or browse</strong>${field('Word document (.docx, up to 2 MB)', '<input name="file" type="file" accept=".docx" required>')}<button class="button primary">Upload master resume</button><p role="alert" hidden></p></form><div class="resume-items">${data.masters.map(m => `<article><strong>${esc(m.fileName)}</strong><p>Version ${m.id} · ${m.approved ? 'Approved' : 'Needs review'} · ${new Date(m.createdAt).toLocaleDateString()}</p>${button(m.approved ? 'View master' : 'Review & approve','master',m.id)} <a class="button" href="/api/resumes/masters/${m.id}/download${userQuery(user)}">Original Word file</a></article>`).join('') || '<p>No master uploaded yet.</p>'}</div></section>
      <section class="panel detail-panel"><h2 id="tailoring-profiles" tabindex="-1">Tailoring profiles <span>${data.profiles.length}</span></h2><p>Save instructions you can reuse for similar roles.</p>${button('New tailoring profile','profile')}<div class="resume-items">${data.profiles.map(p => `<article><strong>${esc(p.name)}</strong><details><summary>Writing instructions</summary><p>${esc(p.instructions)}</p></details><small>${p.targetPages} page target · original Word formatting</small>${button('Edit instructions', 'edit-profile', p.id)}</article>`).join('') || '<p>No profiles yet.</p>'}</div></section></div>
      <section class="panel detail-panel"><h2 id="tailored-library" tabindex="-1">Tailored resumes <span>${data.drafts.length}</span></h2><p>Open a role in <a href="#jobs">Tracker</a> and choose Tailor resume. Review each draft before downloading.</p><div class="resume-items">${draftItems(data, user)}</div></section>`;
    configureUpload(root, user);
    for (const step of root.querySelectorAll('[data-step]')) {
      step.onclick = () => {
        const target = step.dataset.step;
        if (target === '#jobs') location.hash = 'jobs';
        else {
          const section = root.querySelector(target);
          section.focus({preventScroll: true});
          section.scrollIntoView({block: 'start'});
        }
      };
    }
    root.onclick = async event => {
      const target = event.target.closest('[data-resume-action]'); if (!target) return;
      const id = Number(target.dataset.id);
      if (target.dataset.resumeAction === 'master') openMaster(data.masters.find(m => m.id === id), user);
      if (target.dataset.resumeAction === 'profile') openProfile(user);
      if (target.dataset.resumeAction === 'edit-profile') openProfile(user, data.profiles.find(p => p.id === id));
      if (target.dataset.resumeAction === 'draft') await openDraft(id, user);
      if (target.dataset.resumeAction === 'submitted') {
        target.disabled = true;
        try { await request(`/documents/${id}/submitted` + userQuery(user), {method:'POST'}); await mount(); }
        catch (ex) { dialog('Could not update document', `<p>${esc(ex.message)}</p>`); target.disabled = false; }
      }
    };
    if (generating(data)) watchDrafts(root, user, generation);
  } catch (ex) { if (generation === version && root.isConnected) { root.innerHTML = `<div class="resume-notice" role="alert">${esc(ex.message)}</div>${button('Try again','reload')}`; root.querySelector('button').onclick = mount; } }
}
function openMaster(master, user) {
  const body = `<p>Check reading order, headings, dates and contact information. This is the factual source for future drafts. Approval freezes this version.</p>${field('Master resume content', `<textarea name="content" rows="20" ${master.approved ? 'readonly' : ''} required minlength="10" maxlength="60000">${esc(master.content)}</textarea>`)}`;
  dialog('Review master resume', body, master.approved ? null : async (form, node) => {
    await request(`/masters/${master.id}/approve` + userQuery(user), {method:'POST', body:JSON.stringify({content:form.get('content')})}); node.close(); await mount();
  }, 'Approve master content');
  document.querySelector('#resume-editor .form-body > p').textContent = 'Review the content without adding, deleting or reordering paragraph lines. The original Word file supplies the formatting. Correct complex layouts in Word and upload again. Approval freezes this version.';
}
function openProfile(user, profile = null) {
  dialog('New tailoring profile', `${field('Profile name','<input name="name" required maxlength="80" placeholder="Software engineering">')}${field('Your tailoring instructions','<textarea name="instructions" required maxlength="20000" rows="8">Use concise language. Preserve names, dates, education and contact details. Emphasize relevant projects and experience. Do not invent skills or metrics.</textarea>')}${field('Page target','<select name="pages"><option value="1">1 page</option><option value="2">2 pages</option></select>')}<input type="hidden" name="font" value="Calibri"><p>Drafts keep the fonts and formatting of your master file. Check page breaks in Word before applying.</p>`, async (form, node) => {
    await request('/profiles' + (profile ? '/' + profile.id : '') + userQuery(user), {method:profile ? 'PUT' : 'POST', body:JSON.stringify({name:form.get('name'),instructions:form.get('instructions'),targetPages:Number(form.get('pages')),font:form.get('font')})}); node.close(); await mount();
  }, 'Save profile');
  const node = document.querySelector('#resume-editor');
  if (profile) {
    node.querySelector('h2').textContent = 'Edit tailoring profile';
    node.querySelector('[name=name]').value = profile.name;
    node.querySelector('[name=instructions]').value = profile.instructions;
    node.querySelector('[name=pages]').value = String(profile.targetPages);
    node.querySelector('[name=font]').value = profile.font;
  }
}
export async function openTailoring(application, job) {
  const user = context.userId();
  try {
    const [data, settings] = await Promise.all([request(userQuery(user)), request('/settings')]);
    if (user !== context.userId()) return;
    const masters = data.masters.filter(m => m.approved);
    if (!masters.length || !data.profiles.length || !settings.configured) {
      dialog('Set up resume tailoring', `<p>${!masters.length ? 'Upload and approve your master resume. ' : ''}${!data.profiles.length ? 'Create a tailoring profile. ' : ''}${!settings.configured ? 'Configure the AI key and model on the server (docs/resumes.md). ' : ''}</p><a class="button primary" href="#resumes" data-setup>Open Resumes</a>`);
      document.querySelector('[data-setup]').onclick = () => document.querySelector('#resume-editor').close(); return;
    }
    const requestId = crypto.randomUUID();
    dialog('Tailor resume · ' + job.company, `<p>${esc(job.title)}</p>${field('Master version',`<select name="master">${masters.map(m=>`<option value="${m.id}">${esc(m.fileName)} · v${m.id}</option>`).join('')}</select>`)}${field('Tailoring profile',`<select name="profile">${data.profiles.map(p=>`<option value="${p.id}">${esc(p.name)}</option>`).join('')}</select>`)}${field('Full job description',`<textarea name="description" rows="12" required minlength="80" maxlength="40000" placeholder="Paste the actual job description, responsibilities and qualifications.">${esc(job.description || '')}</textarea>`)}<p>This sends the selected master, description and profile to OpenAI. Your API account is charged for generation. Review the result before using it.</p>`, async (form, node) => {
      await request('/drafts', {method:'POST', body:JSON.stringify({userId:user,applicationId:application.id,masterId:Number(form.get('master')),profileId:Number(form.get('profile')),requestId,jobDescription:form.get('description')})});
      node.close(); location.hash = 'resumes'; if (document.querySelector('#resume-workspace')) await mount();
    }, 'Generate draft');
  } catch (ex) { dialog('Resume tailoring unavailable', `<p>${esc(ex.message)}</p>`); }
}
async function openDraft(id, user) {
  try {
    const draft = await request(`/drafts/${id}` + userQuery(user));
    const body = `<p>${esc(draft.jobTitle)} · ${esc(draft.status)}</p>${draft.error ? `<p role="alert">${esc(draft.error)}</p>` : ''}${draft.status === 'Ready' ? `${field('Resume content',`<textarea name="content" rows="20" required minlength="10" maxlength="60000">${esc(draft.content)}</textarea>`)}<details><summary>Changes, gaps & source references</summary><pre class="resume-text">${esc(draft.reviewNotes)}</pre></details><label class="resume-confirm"><input name="reviewed" type="checkbox" required> I have reviewed the facts and content before exporting.</label><p>Saving and exporting creates a new Word version. Previous exports stay unchanged.</p>` : '<p>Queued and generating drafts update in the list automatically. Failed drafts require a new generation from the job page.</p>'}<details><summary>Original generation inputs</summary><h3>Master content</h3><pre class="resume-text">${esc(draft.masterSnapshot)}</pre><h3>Job description</h3><pre class="resume-text">${esc(draft.jobDescription)}</pre><h3>Profile snapshot</h3><pre class="resume-text">${esc(draft.profileSnapshot)}</pre></details>`;
    dialog('Review tailored resume', body, draft.status === 'Ready' ? async (form, node) => {
      await request(`/drafts/${id}` + userQuery(user), {method:'PUT',body:JSON.stringify({content:form.get('content')})});
      const doc = await request(`/drafts/${id}/export` + userQuery(user), {method:'POST'});
      node.close(); await mount();
      dialog('Word resume saved', `<p>Your exported version is saved in Resumes. Review its page breaks in Word.</p><a class="button primary" href="/api/resumes/documents/${doc.id}/download${userQuery(user)}">Download Word resume</a>`);
    } : null, 'Save & export Word');
    if (draft.status === 'Ready' && draft.templateParagraphsJson) {
      const paragraphs = JSON.parse(draft.templateParagraphsJson);
      const node = document.querySelector('#resume-editor');
      const content = node.querySelector('[name=content]');
      const originalField = content.closest('label'); originalField.hidden = true;
      const editor = document.createElement('div'); editor.className = 'resume-paragraph-editor';
      const lines = draft.content.split('\n');
      editor.innerHTML = `<p>Word formatting is retained from your master. Edit wording within each paragraph; protected paragraphs stay unchanged. This is a content editor, not a Word layout preview.</p>` + paragraphs.map((p, i) => field(`Paragraph ${p.id}${p.editable ? '' : ' · protected formatting'}`, `<textarea rows="3" data-template-paragraph="${p.id}" ${p.editable ? '' : 'readonly'} required>${esc(lines[i] ?? p.text)}</textarea>${p.editable ? '' : `<small>${esc(p.reason)}</small>`}`)).join('');
      originalField.after(editor);
      editor.addEventListener('input', () => { content.value = [...editor.querySelectorAll('textarea')].map(t => t.value).join('\n'); });
    }
  } catch (ex) { dialog('Could not load draft', `<p>${esc(ex.message)}</p>`); }
}
