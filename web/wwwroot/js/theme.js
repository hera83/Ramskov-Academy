// Tema-menuen i topbjælken.
const labels = { system: 'System', light: 'Lys', dark: 'Mørk' };
const button = document.getElementById('themeButton');
const icon = button.querySelector('use');
const menu = document.getElementById('themeMenu');
const options = [...menu.querySelectorAll('.theme-option')];

function show(value) {
  document.documentElement.dataset.theme = value;
  button.title = 'Tema: ' + labels[value];
  button.setAttribute('aria-label', button.title);
  for (const option of options) {
    const chosen = option.dataset.themeValue === value;
    option.setAttribute('aria-checked', String(chosen));
    if (chosen) icon.setAttribute('href', option.querySelector('use').getAttribute('href'));
  }
}

function choose(value) {
  show(value);
  try { localStorage.setItem('ramskov-theme', value); } catch { /* Valget gælder så kun denne side. */ }
}

function open() {
  menu.hidden = false;
  button.setAttribute('aria-expanded', 'true');
  (options.find(x => x.getAttribute('aria-checked') === 'true') || options[0]).focus();
}

function close(refocus = false) {
  menu.hidden = true;
  button.setAttribute('aria-expanded', 'false');
  if (refocus) button.focus();
}

button.addEventListener('click', () => menu.hidden ? open() : close(true));
for (const option of options) {
  option.addEventListener('click', () => { choose(option.dataset.themeValue); close(true); });
}
menu.addEventListener('keydown', e => {
  const index = options.indexOf(document.activeElement);
  if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
    e.preventDefault();
    e.stopPropagation();
    options[(index + (e.key === 'ArrowDown' ? 1 : -1) + options.length) % options.length].focus();
  } else if (e.key === 'Escape') {
    e.preventDefault();
    e.stopPropagation();
    close(true);
  } else if (e.key === 'Tab') {
    close();
  }
});
document.addEventListener('click', e => {
  if (!menu.hidden && !menu.contains(e.target) && !button.contains(e.target)) close();
});

show(document.documentElement.dataset.theme || 'system');
