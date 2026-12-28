// Et Markdown-dokument i en popup: læs, print, download og for administratorer rediger.
// Alle links med data-document åbner her, både i materialerne, i noter og inde i et dokument.
import { request } from './api.js';
import { el } from './deck.js';
import { confirmed } from './dialogs.js';
import { iconButton } from './icons.js';

const $ = id => document.getElementById(id);
const dialog = $('document');
const none = '00000000-0000-0000-0000-000000000000';
const canEdit = Boolean(dialog.dataset.save);
const urlOf = (name, id) => dialog.dataset[name].replace(none, id);
let current = null;
let history = [];
let editing = false;

const isDirty = () => editing && $('documentText').value !== current.text;

function showError(message) {
  $('documentStatus').textContent = message;
  $('documentStatus').classList.toggle('hidden', !message);
}

function setEditing(on) {
  editing = on;
  if (!canEdit) return;
  $('documentEditor').hidden = !on;
  $('documentBody').hidden = on;
  $('documentEdit').hidden = $('documentPrint').hidden = $('documentDownload').hidden = on;
  $('documentSave').hidden = $('documentCancel').hidden = !on;
  // Krydset annullerer først rettelsen og lukker derefter dokumentet.
  dialog.querySelector('[data-close]').hidden = on;
}

function show(data) {
  current = data;
  $('documentTitle').textContent = data.fileName;
  $('documentDownload').href = urlOf('file', data.id);
  // HTML fra MarkdownRenderer, som selv har fjernet alt, der ikke er tilladt.
  $('documentBody').innerHTML = data.html;
  $('documentBack').hidden = history.length === 0;
  setEditing(false);
}

const mayLeave = async () => !isDirty() || await confirmed('Kassér ændringerne?', 'Du har rettet i dokumentet uden at gemme.', 'Kassér', 'danger');

async function open(id) {
  if (!await mayLeave()) return;
  const before = dialog.open ? current?.id : null;
  if (!dialog.open) {
    history = [];
    current = null;
    $('documentTitle').textContent = 'Henter …';
    $('documentBody').replaceChildren();
    setEditing(false);
    dialog.showModal();
  }

  showError('');
  try {
    const data = await request(urlOf('url', id));
    if (before && before !== id) history.push(before);
    show(data);
    dialog.scrollTop = $('documentBody').scrollTop = 0;
    $('documentBody').focus();
  } catch (error) {
    if (!current) $('documentTitle').textContent = 'Dokumentet kan ikke vises';
    showError(error.message);
  }
}

async function close() {
  if (!await mayLeave()) return;
  setEditing(false);
  dialog.close();
}

async function back() {
  if (!await mayLeave()) return;
  const id = history.pop();
  try {
    show(await request(urlOf('url', id)));
    showError('');
  } catch (error) {
    showError(error.message);
  }
}

async function save() {
  $('documentSave').disabled = true;
  showError('');
  try {
    show(await request(urlOf('save', current.id), { text: $('documentText').value, version: current.version }));
    $('documentEdit').focus();
    document.dispatchEvent(new Event('materials-changed'));
  } catch (error) {
    showError(error.message);
  } finally {
    $('documentSave').disabled = false;
  }
}

/** Printer kun dokumentet og altid i lyse farver. */
async function print() {
  const area = el('div', 'doc');
  area.id = 'printArea';
  area.append(...[...$('documentBody').childNodes].map(x => x.cloneNode(true)));
  document.body.append(area);
  await Promise.all([...area.querySelectorAll('img')].map(x => x.decode().catch(() => {})));

  const title = document.title;
  document.title = current.fileName.replace(/\.md$/i, '');
  document.documentElement.classList.add('printing');
  window.addEventListener('afterprint', () => {
    document.documentElement.classList.remove('printing');
    document.title = title;
    area.remove();
  }, { once: true });
  window.print();
}

// Knapperne over teksten. Hver linje i markeringen får tegnet foran, eller markeringen får tegn omkring sig.
const tools = [
  ['heading', 'Overskrift', { line: () => '## ' }],
  ['bold', 'Fed', { around: '**' }],
  ['italic', 'Kursiv', { around: '*' }],
  ['bullets', 'Punktopstilling', { line: () => '- ' }],
  ['numbers', 'Nummereret liste', { line: i => `${i + 1}. ` }],
  ['checklist', 'Tjekliste', { line: () => '- [ ] ' }],
  ['table', 'Tabel', { text: '\n| Kolonne 1 | Kolonne 2 |\n| --- | --- |\n|  |  |\n' }],
];

function insert({ line, around, text }) {
  const area = $('documentText');
  let { selectionStart: start, selectionEnd: end, value } = area;
  if (line) {
    start = value.lastIndexOf('\n', start - 1) + 1;
    text = value.slice(start, end).split('\n').map((x, i) => line(i) + x).join('\n');
  } else if (around) {
    text = around + (value.slice(start, end) || 'tekst') + around;
  }

  area.focus();
  area.setSelectionRange(start, end);
  // insertText bevarer Fortryd i feltet, og det gør setRangeText ikke.
  if (!document.execCommand('insertText', false, text)) area.setRangeText(text, start, end, 'end');
  if (around) area.setSelectionRange(start + around.length, start + text.length - around.length);
}

if (canEdit) {
  for (const [icon, name, tool] of tools) {
    const button = iconButton(icon, name, 'small');
    button.addEventListener('click', () => insert(tool));
    $('documentTools').append(button);
  }

  $('documentEdit').addEventListener('click', () => {
    $('documentText').value = current.text;
    // Feltet laver linjeskift om, så det er feltets egen udgave, der sammenlignes med.
    current.text = $('documentText').value;
    setEditing(true);
    $('documentText').focus();
    $('documentText').setSelectionRange(0, 0);
  });
  $('documentSave').addEventListener('click', save);
  $('documentCancel').addEventListener('click', async () => { if (await mayLeave()) { setEditing(false); showError(''); } });
  window.addEventListener('beforeunload', e => { if (isDirty()) e.preventDefault(); });
}

$('documentPrint').addEventListener('click', print);
$('documentBack').addEventListener('click', back);
dialog.querySelector('[data-close]').addEventListener('click', close);
dialog.addEventListener('cancel', e => { e.preventDefault(); close(); });
dialog.addEventListener('keydown', e => {
  const command = e.ctrlKey || e.metaKey;
  if (e.key === 'Escape') { e.preventDefault(); close(); }
  else if (command && e.key.toLowerCase() === 's' && editing) { e.preventDefault(); save(); }
  else if (command && e.key.toLowerCase() === 'p' && !editing && current) { e.preventDefault(); print(); }
});
document.addEventListener('click', e => {
  const link = e.target.closest?.('a[data-document]');
  if (!link || e.ctrlKey || e.metaKey || e.shiftKey) return;
  e.preventDefault();
  open(link.dataset.document);
});
