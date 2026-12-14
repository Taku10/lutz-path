import { drawLandscape } from './landscape.js';
drawLandscape(document.querySelector('.landscape'));

const form = document.querySelector('form');
const toggle = document.querySelector('#toggle');
const submit = form.querySelector('button');
const message = form.querySelector('[role=alert]');
let registering = false;

toggle.onclick = () => {
  registering = !registering;
  document.querySelector('.form-hint').textContent = registering ? 'Use at least 12 characters.' :
    'Existing profile? Ask your administrator to activate it before signing in.';
  document.querySelector('#names').hidden = !registering;
  form.elements.firstName.required = form.elements.lastName.required = registering;
  form.elements.password.autocomplete = registering ? 'new-password' : 'current-password';
  form.elements.password.value = '';
  document.querySelector('h1').textContent = submit.textContent = registering ? 'Create account' : 'Sign in';
  toggle.textContent = registering ? 'Back to sign in' : 'Create an account';
  message.textContent = '';
};

form.onsubmit = async event => {
  event.preventDefault();
  submit.disabled = toggle.disabled = true;
  try {
    const response = await fetch('/api/users/account/' + (registering ? 'register' : 'login'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-LutzPath': '1' },
      body: JSON.stringify(Object.fromEntries(new FormData(form)))
    });
    if (response.ok) {
      new BroadcastChannel('lutzpath-account').postMessage('login');
      return location.replace('/' + location.hash);
    }
    const problem = await response.json().catch(() => ({}));
    message.textContent = response.status === 429 ? 'Too many attempts. Try again in a minute.'
      : problem.detail || 'Check your details and try again.';
  } catch {
    message.textContent = 'Could not reach LutzPath. Please try again.';
  } finally {
    submit.disabled = toggle.disabled = false;
  }
};
