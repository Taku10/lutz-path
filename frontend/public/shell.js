const trigger = document.querySelector('#sidebar-avatar');
const options = document.querySelector('#account-options');
const control = trigger.parentElement;

function setOpen(open) {
  options.hidden = !open;
  trigger.setAttribute('aria-expanded', String(open));
}

trigger.addEventListener('click', () => setOpen(options.hidden));
control.addEventListener('keydown', event => {
  if (event.key === 'Escape' && !options.hidden) {
    setOpen(false);
    trigger.focus();
  }
});
document.addEventListener('focusin', event => {
  if (!control.contains(event.target)) setOpen(false);
});
document.addEventListener('click', event => {
  if (!control.contains(event.target)) setOpen(false);
});
options.addEventListener('click', event => {
  if (event.target.closest('a, button')) {
    setOpen(false);
    trigger.focus();
  }
});
