// Kursets materialer som i en filmappe: Kursister og Underviser side om side med mapper, markering, træk og slip og upload.
import { request } from './api.js';
import { el } from './deck.js';
import { ask, confirmed } from './dialogs.js';
import './document.js';
import { iconButton } from './icons.js';

const $ = id => document.getElementById(id);
const dialog = $('materials');
const canEdit = Boolean(dialog.dataset.change);
const maxBytes = Number(dialog.dataset.maxBytes);
const fileUrl = id => dialog.dataset.file.replace('00000000-0000-0000-0000-000000000000', id);
const changeUrl = action => dialog.dataset.change.replace('/Upload/', `/${action}/`);
const nameOf = path => path.slice(path.lastIndexOf('/') + 1);
const parentOf = path => path.slice(0, Math.max(0, path.lastIndexOf('/')));
const isIn = (path, folder) => path === folder || path.startsWith(folder + '/');
const byName = new Intl.Collator('da', { numeric: true, sensitivity: 'base' });
const date = new Intl.DateTimeFormat('da-DK', { day: 'numeric', month: 'short', year: 'numeric' });
const dateTime = new Intl.DateTimeFormat('da-DK', { dateStyle: 'long', timeStyle: 'short' });

const sections = [
  { root: 'kursister', title: 'Kursister', hint: 'Til kursisterne: handouts, øvelser og filer, de skal arbejde i.' },
  { root: 'underviser', title: 'Underviser', hint: 'Kun til dig, der holder kurset. Her kan være løsningsforslag, så del det ikke ud.' },
].map(x => ({ ...x, folder: x.root, selected: new Set(), sort: 'name', descending: false }));
const titleOf = path => sections.find(x => x.root === path)?.title ?? nameOf(path);

let data = { folders: [], files: [] };
let dragged = null;
let busy = false;
let changed = false;

function say(text, kind = '') {
  const status = $('materialsStatus');
  status.textContent = text;
  status.className = `status ${text ? kind : 'hidden'}`;
}

/** En knap, hvor teksten er selve indholdet: et navn, en sti, en kolonne eller et punkt i en menu. */
function textButton(text, action, className) {
  const node = el('button', className, text);
  node.type = 'button';
  node.addEventListener('click', action);
  return node;
}

function button(icon, label, action, className = 'small') {
  const node = iconButton(icon, label, className);
  node.addEventListener('click', action);
  return node;
}

// Listen
const itemsIn = folder => [
  ...data.folders.filter(x => parentOf(x) === folder).map(path => ({ path, isFolder: true, count: data.files.filter(x => isIn(x.path, path)).length })),
  ...data.files.filter(x => parentOf(x.path) === folder),
];

function sorted(section) {
  const compare = {
    name: (a, b) => byName.compare(nameOf(a.path), nameOf(b.path)),
    changedAt: (a, b) => (a.changedAt ?? '').localeCompare(b.changedAt ?? ''),
    sizeBytes: (a, b) => (a.sizeBytes ?? 0) - (b.sizeBytes ?? 0),
  };
  const direction = section.descending ? -1 : 1;
  return itemsIn(section.folder).sort((a, b) =>
    Boolean(b.isFolder) - Boolean(a.isFolder) || direction * compare[section.sort](a, b) || compare.name(a, b));
}

function update(materials) {
  changed ||= data.files.length > 0 && JSON.stringify(data) !== JSON.stringify(materials);
  data = materials;
  for (const section of sections) {
    while (section.folder !== section.root && !data.folders.includes(section.folder)) section.folder = parentOf(section.folder);
    const paths = new Set(itemsIn(section.folder).map(x => x.path));
    section.selected = new Set([...section.selected].filter(x => paths.has(x)));
    render(section);
  }
}

async function load() {
  try {
    update(await request(dialog.dataset.list));
  } catch (error) {
    say(error.message, 'error');
  }
}

function render(section) {
  const focused = section.node?.contains(document.activeElement) ? document.activeElement.dataset.focus ?? '' : null;
  const node = el('section', 'box material-group');
  const title = el('h3', '', section.title);
  title.id = `materials-${section.root}`;
  node.dataset.root = section.root;
  node.setAttribute('aria-labelledby', title.id);
  node.append(title, el('p', 'hint', section.hint), toolbar(section), crumbs(section), list(section));
  dropTarget(node, () => section.folder);
  if (section.node) section.node.replaceWith(node); else $('materialsSections').append(node);
  section.node = node;
  if (focused !== null) (node.querySelector(`[data-focus="${CSS.escape(focused)}"]`) ?? node.querySelector('.crumbs [aria-current]')).focus();
}

function toolbar(section) {
  const bar = el('div', 'material-tools');
  const paths = [...section.selected];
  if (paths.length) {
    bar.append(el('strong', '', `${paths.length} valgt`), button('download', 'Download', () => download(paths)));
    if (canEdit) {
      if (paths.length === 1) bar.append(button('rename', 'Omdøb', () => rename(paths[0])));
      bar.append(button('move', 'Flyt', () => move(paths)), button('delete', 'Slet', () => remove(paths), 'small danger'));
    }
    bar.append(button('deselect', 'Fjern markering', () => { section.selected.clear(); render(section); }));
  } else if (canEdit) {
    bar.append(
      button('upload', 'Upload', async () => upload(section.folder, await pick(true))),
      button('folder-add', 'Ny mappe', () => createFolder(section.folder)));
    bar.append(el('span', 'hint drag-hint', 'eller træk filer hertil'));
  }
  return bar;
}

function crumbs(section) {
  const nav = el('nav', 'crumbs');
  nav.setAttribute('aria-label', `Mappe i ${section.title}`);
  const parts = section.folder.split('/');
  parts.forEach((_, i) => {
    const path = parts.slice(0, i + 1).join('/');
    if (i) nav.append(el('span', 'muted', '›'));
    const crumb = textButton(titleOf(path), () => go(section, path), 'link');
    crumb.dataset.focus = `crumb:${path}`;
    if (i === parts.length - 1) crumb.setAttribute('aria-current', 'true');
    dropTarget(crumb, () => path);
    nav.append(crumb);
  });
  return nav;
}

function go(section, folder) {
  section.folder = folder;
  section.selected.clear();
  render(section);
  section.node.querySelector('.crumbs [aria-current]').focus();
}

function list(section) {
  const items = sorted(section);
  if (!items.length) {
    return el('p', 'empty', canEdit ? 'Mappen er tom. Træk filer hertil, eller klik på Upload (pil op).' : section.folder === section.root ? 'Der er ingen filer her.' : 'Mappen er tom.');
  }

  const table = el('table', 'file-list');
  const head = el('tr');
  const all = checkbox('Vælg alle', section.selected.size === items.length, on => {
    section.selected = new Set(on ? items.map(x => x.path) : []);
    render(section);
  });
  all.dataset.focus = 'all';
  all.indeterminate = section.selected.size > 0 && section.selected.size < items.length;
  head.append(cell('th', 'pick', all));
  for (const [key, text, className] of [['name', 'Navn', 'name'], ['changedAt', 'Ændret', 'changed'], ['sizeBytes', 'Størrelse', 'size']]) {
    const isSorted = section.sort === key;
    const sort = textButton(`${text}${isSorted ? section.descending ? ' ↓' : ' ↑' : ''}`, () => {
      section.descending = isSorted && !section.descending;
      section.sort = key;
      render(section);
    }, 'link');
    sort.dataset.focus = `sort:${key}`;
    const th = cell('th', className, sort);
    if (isSorted) th.setAttribute('aria-sort', section.descending ? 'descending' : 'ascending');
    head.append(th);
  }
  head.append(cell('th', 'more', el('span', 'sr-only', 'Handlinger')));
  const thead = el('thead');
  const tbody = el('tbody');
  thead.append(head);
  tbody.append(...items.map(x => row(section, x)));
  table.append(thead, tbody);
  return table;
}

function cell(tag, className, ...content) {
  const node = el(tag, className);
  node.append(...content);
  return node;
}

function checkbox(label, checked, onChange) {
  const box = el('input');
  box.type = 'checkbox';
  box.checked = checked;
  box.setAttribute('aria-label', label);
  box.addEventListener('change', () => onChange(box.checked));
  return box;
}

function row(section, item) {
  const name = nameOf(item.path);
  const node = el('tr');
  node.dataset.path = item.path;
  node.classList.toggle('selected', section.selected.has(item.path));
  const select = on => {
    if (on) section.selected.add(item.path); else section.selected.delete(item.path);
    render(section);
  };
  const box = checkbox(`Vælg ${name}`, section.selected.has(item.path), select);
  box.dataset.focus = `pick:${item.path}`;

  let open;
  if (item.isFolder) {
    open = textButton(name, () => go(section, item.path), 'link');
  } else {
    open = el('a', '', name);
    open.href = fileUrl(item.id);
    open.draggable = false;
    if (item.isDocument) open.dataset.document = item.id;
  }
  open.dataset.focus = `open:${item.path}`;

  const extension = item.isFolder ? '' : name.slice(name.lastIndexOf('.') + 1).toLowerCase();
  const icon = el('span', 'file-icon', extension.slice(0, 4));
  icon.dataset.kind = item.isFolder ? 'folder' : extension;
  icon.setAttribute('aria-hidden', 'true');
  const changed = cell('td', 'changed', item.changedAt ? date.format(new Date(item.changedAt)) : '');
  if (item.changedAt) changed.title = dateTime.format(new Date(item.changedAt));
  const more = button('more', `Handlinger for ${name}`, () => menu(more, section, item), 'small quiet');
  more.setAttribute('aria-haspopup', 'menu');
  more.dataset.focus = `more:${item.path}`;
  node.append(cell('td', 'pick', box), cell('td', 'name', cell('div', 'file-name', icon, open)), changed,
    cell('td', 'size', item.isFolder ? `${item.count} ${item.count === 1 ? 'fil' : 'filer'}` : item.size), cell('td', 'more', more));

  // Et klik på rækken uden for navnet markerer den, ligesom i OneDrive.
  node.addEventListener('click', e => { if (!e.target.closest('a, button, input')) select(!section.selected.has(item.path)); });
  if (canEdit) {
    node.draggable = true;
    node.addEventListener('dragstart', e => {
      dragged = section.selected.has(item.path) ? [...section.selected] : [item.path];
      e.dataTransfer.effectAllowed = 'move';
      e.dataTransfer.setData('text/plain', dragged.map(nameOf).join('\n'));
    });
    node.addEventListener('dragend', () => { dragged = null; });
    if (item.isFolder) dropTarget(node, () => item.path);
  }
  return node;
}

// Menuen ved en fil eller mappe
function menu(anchor, section, item) {
  const node = el('div', 'row-menu');
  node.popover = 'auto';
  node.setAttribute('role', 'menu');
  const add = (text, action, className = '') => {
    const option = textButton(text, () => { node.hidePopover(); action(); }, className);
    option.setAttribute('role', 'menuitem');
    node.append(option);
  };
  if (item.isFolder) add('Åbn', () => go(section, item.path));
  else if (item.isDocument) add('Åbn', () => section.node.querySelector(`[data-document="${item.id}"]`).click());
  add('Download', () => download([item.path]));
  if (canEdit) {
    add('Omdøb', () => rename(item.path));
    add('Flyt', () => move([item.path]));
    if (!item.isFolder) add('Erstat', () => replace(item));
    add('Slet', () => remove([item.path]), 'danger');
  }

  dialog.append(node);
  node.showPopover();
  const at = anchor.getBoundingClientRect();
  const size = node.getBoundingClientRect();
  node.style.left = `${Math.max(8, at.right - size.width)}px`;
  node.style.top = `${at.bottom + size.height + 8 > innerHeight ? Math.max(8, at.top - size.height - 4) : at.bottom + 4}px`;
  const options = [...node.children];
  options[0].focus();
  node.addEventListener('keydown', e => {
    const i = options.indexOf(document.activeElement);
    const next = { ArrowDown: i + 1, ArrowUp: i - 1, Home: 0, End: options.length - 1 }[e.key];
    if (next === undefined) return;
    e.preventDefault();
    options.at(next % options.length).focus();
  });
  node.addEventListener('toggle', e => { if (e.newState === 'closed') node.remove(); });
}

// Træk og slip: filer fra computeren bliver uploadet, og egne filer bliver flyttet.
function dropTarget(node, folder) {
  if (!canEdit) return;
  const accepts = e => dragged ? !dragged.some(x => isIn(folder(), x) || parentOf(x) === folder()) : e.dataTransfer.types.includes('Files');
  node.addEventListener('dragover', e => {
    if (!accepts(e)) return;
    e.preventDefault();
    e.stopPropagation();
    e.dataTransfer.dropEffect = dragged ? 'move' : 'copy';
    dialog.querySelectorAll('.drop').forEach(x => { if (x !== node) x.classList.remove('drop'); });
    node.classList.add('drop');
  });
  node.addEventListener('dragleave', e => { if (!node.contains(e.relatedTarget)) node.classList.remove('drop'); });
  node.addEventListener('drop', e => {
    node.classList.remove('drop');
    if (!accepts(e)) return;
    e.preventDefault();
    e.stopPropagation();
    if (dragged) {
      change('Move', { paths: dragged, folder: folder() });
      return;
    }

    const entries = [...e.dataTransfer.items].filter(x => x.kind === 'file');
    const files = entries.filter(x => !x.webkitGetAsEntry?.()?.isDirectory).map(x => x.getAsFile());
    if (files.length < entries.length) say('En mappe kan ikke trækkes ind. Opret mappen her, og træk dens filer ind i den.', 'warn');
    if (files.length) upload(folder(), files);
  });
}

// Handlinger. Én ad gangen, så to ændringer ikke kommer på tværs af hinanden.
async function run(work) {
  if (busy) return;
  busy = true;
  dialog.setAttribute('aria-busy', 'true');
  try {
    await work();
  } catch (error) {
    say(error.message, 'error');
    if (error.status === 404 || error.code === 'Changed') await load();
  } finally {
    busy = false;
    dialog.removeAttribute('aria-busy');
  }
}

const change = (action, values) => run(async () => {
  const answer = await request(changeUrl(action), values);
  update(answer.materials);
  say(answer.message, 'good');
});

function pick(multiple) {
  const input = el('input');
  input.type = 'file';
  input.multiple = multiple;
  return new Promise(resolve => {
    input.addEventListener('change', () => resolve([...input.files]));
    input.addEventListener('cancel', () => resolve([]));
    input.click();
  });
}

const upload = (folder, files) => run(async () => {
  if (!files.length) return;
  const done = [];
  const failed = [];
  let sameForAll = null;
  for (const [i, file] of files.entries()) {
    say(`Uploader ${files.length > 1 ? `${i + 1} af ${files.length}: ` : ''}${file.name} …`);
    if (file.size > maxBytes) {
      failed.push(`${file.name}: Filen er for stor. Et dokument må højst fylde ${Math.floor(maxBytes / 1024 / 1024)} MB.`);
      continue;
    }

    let conflict = sameForAll ?? 'Ask';
    for (;;) {
      try {
        const answer = await request(changeUrl('Upload'), { folder, file, conflict });
        update(answer.materials);
        done.push(answer.message);
        break;
      } catch (error) {
        if (error.code !== 'AlreadyExists' || conflict !== 'Ask') {
          failed.push(`${file.name}: ${error.message}`);
          break;
        }

        const answer = await ask({
          title: 'Filen findes allerede',
          text: `${error.message} Vil du erstatte den eller beholde begge?`,
          check: files.length - i > 1 ? 'Gør det samme med resten' : null,
          choices: [{ value: 'KeepBoth', label: 'Behold begge' }, { value: 'Replace', label: 'Erstat' }],
        });
        if (!answer) break;
        conflict = answer.choice;
        if (answer.checked) sameForAll = conflict;
      }
    }
  }

  const summary = done.length > 3 ? [`${done.length} filer er uploadet.`] : done;
  say([...summary, ...failed].join(' '), failed.length ? 'error' : 'good');
});

async function createFolder(folder) {
  const answer = await ask({ title: 'Ny mappe', input: { label: `Navn på mappen i ${titleOf(folder)}` }, choices: [{ value: 'ok', label: 'Opret', icon: 'check' }] });
  if (answer) change('CreateFolder', { folder, name: answer.text });
}

async function rename(path) {
  const isFolder = data.folders.includes(path);
  const name = nameOf(path);
  const extension = isFolder ? '' : name.slice(name.lastIndexOf('.'));
  const answer = await ask({
    title: `Omdøb ${isFolder ? 'mappen' : 'filen'}`,
    input: { label: 'Navn', value: name, selectTo: name.length - extension.length },
    choices: [{ value: 'ok', label: 'Omdøb', icon: 'check' }],
  });
  if (!answer || answer.text === name) return;
  const text = answer.text.toLowerCase().endsWith(extension.toLowerCase()) ? answer.text : answer.text + extension;
  change('Rename', { path, name: text });
}

async function move(paths) {
  const options = sections.flatMap(({ root }) => [root, ...data.folders.filter(x => isIn(x, root)).sort(byName.compare)]).map(path => ({
    value: path,
    label: titleOf(path),
    level: path.split('/').length - 1,
    disabled: paths.some(x => isIn(path, x) || parentOf(x) === path),
  }));
  const answer = await ask({
    title: paths.length === 1 ? `Flyt ${nameOf(paths[0])}` : `Flyt ${paths.length} elementer`,
    text: 'Links på slides, i noter og i dokumenter følger med.',
    options,
    choices: [{ value: 'ok', label: 'Flyt hertil', icon: 'check' }],
  });
  if (answer) change('Move', { paths, folder: answer.option });
}

const replace = async item => {
  const [file] = await pick(false);
  if (!file) return;
  if (file.size > maxBytes) say(`Filen er for stor. Et dokument må højst fylde ${Math.floor(maxBytes / 1024 / 1024)} MB.`, 'error');
  else change('Replace', { path: item.path, file });
};

async function remove(paths) {
  const files = data.files.filter(x => paths.some(path => isIn(x.path, path))).length;
  const what = paths.length === 1 ? nameOf(paths[0]) : `${paths.length} elementer`;
  const inside = data.folders.some(x => paths.includes(x)) ? ` I alt ${files} ${files === 1 ? 'fil' : 'filer'}.` : '';
  if (await confirmed(`Slet ${what}?`, `Det kan ikke fortrydes.${inside}`, 'Slet', 'danger')) change('Delete', { paths });
}

function download(paths) {
  const file = paths.length === 1 && data.files.find(x => x.path === paths[0]);
  if (file) {
    const link = el('a');
    link.href = fileUrl(file.id);
    link.download = '';
    link.click();
    return;
  }

  if (!data.files.some(x => paths.some(path => isIn(x.path, path)))) {
    say('Mappen er tom, så der er ikke noget at hente.', 'warn');
    return;
  }

  const form = $('materialsDownload');
  form.querySelectorAll('[name=paths]').forEach(x => x.remove());
  for (const path of paths) {
    const input = el('input');
    input.type = 'hidden';
    input.name = 'paths';
    input.value = path;
    form.append(input);
  }
  form.requestSubmit();
}

// Panelet
function open() {
  if (dialog.open) return;
  say('');
  dialog.showModal();
  load();
}

$('openMaterials').addEventListener('click', open);
dialog.querySelector('[data-close]').addEventListener('click', () => dialog.close());
dialog.addEventListener('close', () => {
  // Når en fil bliver flyttet, kan noter og slides have fået nye henvisninger.
  if (changed) document.dispatchEvent(new Event('course-changed'));
  changed = false;
  if (location.hash === '#materialer') history.replaceState(null, '', location.pathname + location.search);
});
// En fil, der rammer ved siden af, må ikke få browseren til at forlade siden.
for (const name of ['dragover', 'drop']) dialog.addEventListener(name, e => { if (!dragged) { e.preventDefault(); if (name === 'dragover') e.dataTransfer.dropEffect = 'none'; } });
document.addEventListener('materials-changed', () => { if (dialog.open) load(); });
const fromHash = () => { if (location.hash === '#materialer') open(); };
window.addEventListener('hashchange', fromHash);
fromHash();
