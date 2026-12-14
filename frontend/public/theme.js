// Apply the saved choice before rendering either page.
(() => {
  const system = matchMedia('(prefers-color-scheme: dark)');
  let choice = 'system';
  try { choice = localStorage.getItem('lutzpath.theme') || 'system'; } catch {}
  function apply() {
    const dark = choice === 'dark' || (choice === 'system' && system.matches);
    document.documentElement.dataset.theme = dark ? 'dark' : 'light';
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', dark ? '#151619' : '#faf9f6');
  }
  apply();
  system.addEventListener('change', apply);
  document.addEventListener('DOMContentLoaded', () => {
    const picker = document.querySelector('.theme-choice');
    picker.value = choice;
    picker.onchange = () => {
      choice = picker.value;
      try { localStorage.setItem('lutzpath.theme', choice); } catch {}
      apply();
    };
  });
})();
