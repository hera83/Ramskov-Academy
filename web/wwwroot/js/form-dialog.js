// Links med data-form-dialog viser formularen fra linkets side i en popup. Uden JavaScript åbner siden selv.
// data-form-dialog="reload" genindlæser siden bagved, når der er gemt.
import { request } from './api.js';

let opening = false;

/** Boksen med formularen fra en af appens egne sider, eller null, når siden ikke har en. */
const readBox = html => new DOMParser().parseFromString(html, 'text/html').querySelector('.box:has(> form.form)');

/** Gør boksen til popuppens indhold: overskriften og knapperne øverst og felterne under dem. */
function fill(dialog, box) {
  const form = box.querySelector('form');
  const head = document.createElement('div');
  const heading = document.createElement('h2');
  const status = document.createElement('p');
  const fields = document.createElement('div');
  const actions = form.querySelector('.form-actions');
  const save = actions.querySelector('[type=submit]');
  const cancel = actions.querySelector('a');

  heading.id = 'formDialogTitle';
  heading.textContent = box.querySelector('h1').textContent;
  head.className = 'dialog-head';
  head.append(heading, save, cancel);
  actions.remove();
  status.className = 'status error hidden';
  status.setAttribute('role', 'alert');
  fields.className = 'form-dialog-fields';
  fields.append(...form.childNodes);
  form.append(head, status, fields);
  dialog.replaceChildren(form);

  cancel.addEventListener('click', e => { e.preventDefault(); dialog.close(); });
  form.addEventListener('submit', e => { e.preventDefault(); submit(dialog, form, save, status); });
  // Efter en fejl er det første felt med en fejl det, der skal rettes.
  const input = 'input:not([type=hidden])';
  (form.querySelector(`${input}.input-validation-error`) ?? form.querySelector(input))?.focus();
}

async function submit(dialog, form, save, status) {
  if (save.disabled) return;
  status.classList.add('hidden');
  save.disabled = true;
  dialog.setAttribute('aria-busy', 'true');
  try {
    const box = readBox(await request(form.action, new FormData(form), 'text'));
    // Serveren viser formularen igen, når noget skal rettes, og sender ellers videre til en anden side.
    if (box) fill(dialog, box);
    else {
      dialog.close();
      if (dialog.dataset.reload) location.reload();
    }
  } catch (error) {
    status.textContent = error.message;
    status.classList.remove('hidden');
  } finally {
    save.disabled = false;
    dialog.removeAttribute('aria-busy');
  }
}

async function open(link) {
  if (opening) return;
  opening = true;
  try {
    const box = readBox(await request(link.href, null, 'text'));
    if (!box) throw new Error('Siden har ingen formular.');
    const dialog = document.createElement('dialog');
    dialog.className = 'form-dialog';
    dialog.setAttribute('aria-labelledby', 'formDialogTitle');
    if (link.dataset.formDialog === 'reload') dialog.dataset.reload = 'true';
    dialog.addEventListener('close', () => dialog.remove());
    document.body.append(dialog);
    dialog.showModal();
    fill(dialog, box);
  } catch {
    // Siden selv viser, hvad der er galt, fx at man er logget ud.
    location.assign(link.href);
  } finally {
    opening = false;
  }
}

document.addEventListener('click', e => {
  const link = e.target.closest('a[data-form-dialog]');
  if (!link || e.defaultPrevented || e.button || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
  e.preventDefault();
  open(link);
});
