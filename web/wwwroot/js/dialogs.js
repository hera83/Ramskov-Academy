// Små spørgsmål til brugeren, som venter på et svar.
import { el } from './deck.js';
import { iconButton } from './icons.js';

let last = 0;

/**
 * Viser et spørgsmål og giver { choice, text, option, checked } eller null, når brugeren fortryder.
 * @param {object} question
 * @param {string} question.title
 * @param {string} [question.text]
 * @param {{label: string, value?: string, selectTo?: number}} [question.input] Et tekstfelt, der skal udfyldes.
 * @param {{value: string, label: string, level: number, disabled: boolean}[]} [question.options] En liste, hvor én skal vælges.
 * @param {string} [question.check] Teksten ved en afkrydsning.
 * @param {{value: string, label: string, kind?: string, icon?: string}[]} question.choices Knapperne. Den sidste er standard.
 *   Uden icon vises teksten. Det er til svar, der ikke kan fortrydes, eller som et ikon ikke kan forklare.
 */
export function ask({ title, text, input, options, check, choices }) {
  const dialog = el('dialog', 'ask');
  const form = el('form', 'form');
  const heading = el('h2', '', title);
  heading.id = `ask${++last}`;
  dialog.setAttribute('aria-labelledby', heading.id);
  form.append(heading);
  if (text) form.append(el('p', '', text));

  let field, box;
  if (input) {
    const label = el('label', '', input.label);
    field = el('input');
    field.value = input.value ?? '';
    field.required = true;
    field.maxLength = 100;
    field.id = `${heading.id}Input`;
    label.htmlFor = field.id;
    form.append(label, field);
  }

  if (options) {
    const list = el('div', 'ask-options');
    list.setAttribute('role', 'radiogroup');
    list.setAttribute('aria-labelledby', heading.id);
    for (const option of options) {
      const label = el('label', 'ask-option');
      const radio = el('input');
      radio.type = 'radio';
      radio.name = 'option';
      radio.value = option.value;
      radio.required = true;
      radio.disabled = option.disabled;
      label.style.paddingLeft = `${10 + option.level * 22}px`;
      label.append(radio, el('span', '', option.label));
      list.append(label);
    }
    form.append(list);
  }

  if (check) {
    const label = el('label', 'check');
    box = el('input');
    box.type = 'checkbox';
    label.append(box, el('span', '', check));
    form.append(label);
  }

  const actions = el('div', 'form-actions');
  const cancel = iconButton('cancel', 'Annullér');
  actions.append(cancel);
  choices.forEach((choice, i) => {
    const kind = choice.kind ?? (i === choices.length - 1 ? 'primary' : '');
    const button = choice.icon ? iconButton(choice.icon, choice.label, kind) : el('button', kind, choice.label);
    button.type = 'submit';
    button.value = choice.value;
    actions.append(button);
  });
  form.append(actions);
  dialog.append(form);
  document.body.append(dialog);

  return new Promise(resolve => {
    let answer = null;
    cancel.addEventListener('click', () => dialog.close());
    form.addEventListener('submit', e => {
      e.preventDefault();
      // Enter i feltet bruger den første knap i formularen, som er standard, når der kun er én.
      answer = { choice: e.submitter?.value ?? choices.at(-1).value, text: field?.value.trim(), option: form.elements.option?.value ?? form.querySelector('[name=option]:checked')?.value, checked: box?.checked ?? false };
      dialog.close();
    });
    dialog.addEventListener('close', () => { dialog.remove(); resolve(answer); });
    dialog.showModal();
    if (field) {
      field.focus();
      field.setSelectionRange(0, input.selectTo ?? field.value.length);
    }
  });
}

/** Spørger ja eller nej. */
export const confirmed = async (title, text, label, kind = 'primary') =>
  await ask({ title, text, choices: [{ value: 'yes', label, kind }] }) !== null;
