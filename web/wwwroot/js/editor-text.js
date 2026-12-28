// Tekst i en ramme: typografi, størrelse, farve, justering, lister og tabeller.
// Browseren står for selve skrivningen (contenteditable), og normalize() rydder op efter den.
import { setSizes } from './deck.js';
import { wrapText } from './frames.js';

const blockSelector = 'p, h1, h2, h3, div, li, td, th, pre, figcaption';
const inlineSelector = 'span, strong, em, i, u, small, code';
const colors = ['ink', 'highlight', 'muted', 'good', 'warn', 'bad'];
const aligns = ['left', 'center', 'right'];

/** Typografierne i værktøjslinjen: element og klasse. */
export const styles = {
  front: ['h1', 'front-title'], title: ['h1', ''], heading: ['h2', ''], subheading: ['h3', ''],
  text: ['p', ''], subtitle: ['p', 'subtitle'], label: ['p', 'eyebrow'], number: ['div', 'big-number'],
};
const styleClasses = Object.values(styles).map(x => x[1]).filter(Boolean);

/** De inderste tekstblokke i rammen. */
const blocksOf = frame => [...frame.querySelectorAll(blockSelector)].filter(x => !x.querySelector(blockSelector));

/** Almindelig tekst i en fremhævet boks er mindre end et afsnit og ligger derfor i en div. */
const plainTag = frame => frame.matches('.callout') ? 'div' : 'p';

function selection(frame) {
  const current = getSelection();
  return current.rangeCount && frame.contains(current.getRangeAt(0).commonAncestorContainer) ? current.getRangeAt(0) : null;
}

function select(start, startOffset, end = start, endOffset = startOffset) {
  getSelection().setBaseAndExtent(start, startOffset, end, endOffset);
}

export const selectAll = frame => getSelection().selectAllChildren(frame);

// Markøren som blok og antal tegn, så den kan findes igen, når HTML'en er skrevet om.

function toPoint(frame, node, offset) {
  const blocks = blocksOf(frame);
  const index = blocks.findIndex(x => x.contains(node));
  const range = document.createRange();
  range.selectNodeContents(blocks[index] ?? frame);
  range.setEnd(node, offset);
  return [index, range.toString().length];
}

function fromPoint(frame, [index, length]) {
  const block = blocksOf(frame)[index] ?? frame;
  const walker = document.createTreeWalker(block, NodeFilter.SHOW_TEXT);
  let left = length;
  while (walker.nextNode()) {
    if (left <= walker.currentNode.length) return [walker.currentNode, left];
    left -= walker.currentNode.length;
  }
  return [block, 0];
}

export function getCaret(frame) {
  const range = selection(frame);
  return range && [toPoint(frame, range.startContainer, range.startOffset), toPoint(frame, range.endContainer, range.endOffset)];
}

export function setCaret(frame, [start, end]) {
  select(...fromPoint(frame, start), ...fromPoint(frame, end));
}

const unwrap = item => item.replaceWith(...item.childNodes);

function rename(item, tag) {
  const next = document.createElement(tag);
  for (const { name, value } of item.attributes) next.setAttribute(name, value);
  next.append(...item.childNodes);
  item.replaceWith(next);
  return next;
}

/** Fjerner det, browseren efterlader, så HTML'en kun har det, formatet kender. */
export function normalize(frame) {
  for (const item of frame.querySelectorAll('[style]')) item.removeAttribute('style');
  for (const item of frame.querySelectorAll('font')) unwrap(item);
  for (const item of frame.querySelectorAll('b')) rename(item, 'strong');
  for (const item of frame.querySelectorAll('span')) {
    if (!item.className && !item.dataset.size) unwrap(item);
  }
  for (const item of [...frame.querySelectorAll(inlineSelector)].reverse()) {
    if (!item.textContent && !item.querySelector('br, img, video')) item.remove();
  }
  for (const item of frame.querySelectorAll('ul, ol')) {
    if (!item.children.length) item.remove();
  }

  // Gælder størrelsen eller farven hele afsnittet, hører den til på afsnittet. Så passer linjeafstand og punkttegn også.
  for (const block of blocksOf(frame)) {
    for (let only = block.firstChild; block.childNodes.length === 1 && only.localName === 'span'; only = block.firstChild) {
      if (only.dataset.size) block.dataset.size = only.dataset.size;
      const color = colors.find(x => only.classList.contains(x));
      if (color) setOne(block, colors, color);
      unwrap(only);
    }
  }
  frame.normalize();
  if (!frame.querySelector(':scope > :is(img, video, .asset-missing)')) wrapText(frame);
  setSizes(frame);
}

function setOne(item, all, value) {
  item.classList.remove(...all);
  if (value) item.classList.add(value);
  if (!item.className) item.removeAttribute('class');
}

/**
 * Udfører en ændring på det markerede, eller på alt i rammen, når der ikke skrives i den.
 * Teksten flyttes, men bliver ikke lavet om, så markeringen kan sættes igen bagefter.
 */
function change(frame, action) {
  const isEditing = frame.isContentEditable;
  if (!isEditing) {
    frame.contentEditable = 'true';
    selectAll(frame);
  }

  const range = selection(frame);
  if (range) {
    const caret = getCaret(frame);
    action(range);
    normalize(frame);
    if (isEditing) setCaret(frame, caret);
  }

  if (!isEditing) {
    frame.removeAttribute('contenteditable');
    getSelection().removeAllRanges();
  }
}

/** Afsnittene, som markeringen rører. */
function touched(frame, range) {
  const blocks = blocksOf(frame).filter(x => range.intersectsNode(x));
  // Et tredobbelt klik slutter i begyndelsen af næste afsnit.
  if (blocks.length > 1) {
    const tail = document.createRange();
    tail.selectNodeContents(blocks.at(-1));
    tail.setEnd(range.endContainer, range.endOffset);
    if (!tail.toString()) blocks.pop();
  }
  return blocks;
}

/** Tager et punkt ud af sin liste og deler listen, hvis punktet står i midten. */
function lift(item, tag) {
  const list = item.parentElement;
  const rest = list.cloneNode(false);
  while (item.nextSibling) rest.append(item.nextSibling);
  list.after(item);
  if (rest.children.length) item.after(rest);
  if (!list.children.length) list.remove();
  return rename(item, tag);
}

export function setStyle(frame, name) {
  const [tag, className] = styles[name];
  change(frame, range => {
    for (let block of touched(frame, range)) {
      if (block.closest('table')) continue;
      const target = name === 'text' ? plainTag(frame) : tag;
      block = block.matches('li') ? lift(block, target) : rename(block, target);
      delete block.dataset.size;
      setOne(block, styleClasses, className);
    }
  });
}

export function toggleList(frame, tag) {
  change(frame, range => {
    const blocks = touched(frame, range).filter(x => !x.closest('table'));
    if (blocks.length && blocks.every(x => x.matches('li') && x.parentElement.localName === tag)) {
      for (const block of blocks) lift(block, plainTag(frame));
      return;
    }

    let list = null;
    for (const block of blocks) {
      if (block.matches('li')) {
        if (block.parentElement.localName !== tag) rename(block.parentElement, tag);
        list = null;
        continue;
      }
      if (!list || list.nextSibling !== block) {
        list = document.createElement(tag);
        block.before(list);
      }
      setOne(block, styleClasses, '');
      list.append(block);
      rename(block, 'li');
    }
  });
}

export function setAlign(frame, align) {
  if (frame.isContentEditable) {
    change(frame, range => { for (const block of touched(frame, range)) setOne(block, aligns, align); });
    return;
  }
  for (const block of blocksOf(frame)) setOne(block, aligns, '');
  setOne(frame, aligns, align === 'left' ? '' : align);
}

/**
 * bold, italic eller underline. Browseren kan skrive en advarsel om style-src i konsollen,
 * når den fjerner fed. Den prøver sig med en style-attribut, som ikke må være der alligevel.
 */
export function toggle(frame, command) {
  if (frame.isContentEditable && selection(frame)?.collapsed) {
    document.execCommand(command); // Gælder det, der bliver skrevet nu
    return;
  }
  change(frame, () => {
    document.execCommand('styleWithCSS', false, 'false');
    document.execCommand(command);
  });
}

// Browseren deler teksten rigtigt op i <font>, og de bliver bagefter til vores egne elementer.
function mark(frame, command, value, clean, finish) {
  change(frame, range => {
    if (range.collapsed) {
      const [block] = touched(frame, range);
      if (!block) return;
      range = document.createRange();
      range.selectNodeContents(block);
      getSelection().removeAllRanges();
      getSelection().addRange(range);
    }

    for (const item of frame.querySelectorAll('[style]')) item.removeAttribute('style');
    document.execCommand('styleWithCSS', false, 'false');
    document.execCommand(command, false, value);
    for (const font of frame.querySelectorAll('font')) {
      for (const item of font.querySelectorAll('*')) clean(item);
      const span = rename(font, 'span');
      for (const { name } of [...span.attributes]) span.removeAttribute(name);
      finish(span);
    }
  });
}

/** Skriftstørrelsen i pixels på lærredet, eller null for typografiens egen. */
export function setSize(frame, size) {
  if (size === null) {
    change(frame, range => {
      for (const item of frame.querySelectorAll('[data-size]')) {
        if (range.intersectsNode(item)) delete item.dataset.size;
      }
    });
    return;
  }
  mark(frame, 'fontSize', '7', x => delete x.dataset.size, x => { x.dataset.size = String(size); });
}

export function setColor(frame, color) {
  mark(frame, 'foreColor', '#010203', x => setOne(x, colors, ''), x => { x.className = color; });
}

/** Elementet om det første tegn i markeringen. Browseren kan sætte begyndelsen sidst i teksten før. */
function firstElement(range, block) {
  const { startContainer: node, startOffset: offset, collapsed } = range;
  if (node.nodeType !== Node.TEXT_NODE) return block;
  if (collapsed || offset < node.length) return node.parentElement;
  const walker = document.createTreeWalker(block, NodeFilter.SHOW_TEXT);
  walker.currentNode = node;
  return (walker.nextNode() ?? node).parentElement;
}

/** Hvad værktøjslinjen skal vise for det markerede. */
export function describe(frame) {
  const range = frame.isContentEditable ? selection(frame) : null;
  const blocks = range ? touched(frame, range) : blocksOf(frame);
  const block = blocks[0];
  if (!block) return null;

  const isAllInside = !range && block.firstElementChild?.matches(inlineSelector) && block.firstElementChild.textContent === block.textContent;
  const start = range ? firstElement(range, block) : isAllInside ? block.firstElementChild : block;
  const at = names => names.find(x => start.closest(`.${x}`) && frame.contains(start.closest(`.${x}`)));
  const css = getComputedStyle(start);
  return {
    style: Object.keys(styles).find(x => block.localName === styles[x][0] && styleClasses.every(c => block.classList.contains(c) === (c === styles[x][1])))
      ?? (block.matches('div') ? 'text' : ''),
    size: Math.round(parseFloat(css.fontSize)),
    color: at(colors) ?? 'ink',
    align: { center: 'center', right: 'right', end: 'right' }[css.textAlign] ?? 'left',
    bold: Number(css.fontWeight) >= 600,
    /** Overskrifter er altid fede. */
    alwaysBold: Number(css.fontWeight) >= 600 && !start.closest('strong, b'),
    italic: css.fontStyle === 'italic',
    underline: Boolean(start.closest('u')),
    list: block.matches('li') ? block.parentElement.localName : '',
    cell: range && block.matches('td, th') ? block : null,
  };
}

// Tabeller

function newCell(like) {
  const cell = document.createElement(like.localName);
  cell.append(document.createElement('br'));
  return cell;
}

/** Tilføjer eller sletter en række eller kolonne ved cellen og giver den celle, markøren skal stå i. */
export function changeTable(cell, action) {
  const row = cell.parentElement;
  const table = cell.closest('table');
  const index = cell.cellIndex;
  if (action === 'addRow') {
    const next = document.createElement('tr');
    for (const like of row.cells) next.append(newCell(row.parentElement.matches('thead') ? document.createElement('td') : like));
    if (row.parentElement.matches('thead') && table.tBodies[0]) table.tBodies[0].prepend(next);
    else row.after(next);
    return next.cells[index];
  }
  if (action === 'addColumn') {
    for (const each of table.rows) (each.cells[index] ?? each.lastElementChild).after(newCell(each.cells[index] ?? each.lastElementChild));
    return row.cells[index + 1];
  }
  if (action === 'deleteRow') {
    if (table.rows.length === 1) return cell;
    const next = table.rows[row.rowIndex + 1] ?? table.rows[row.rowIndex - 1];
    row.remove();
    return next.cells[Math.min(index, next.cells.length - 1)];
  }
  if (row.cells.length === 1) return cell;
  for (const each of [...table.rows]) each.cells[index]?.remove();
  return row.cells[Math.min(index, row.cells.length - 1)];
}

/** Næste eller forrige celle, eller en ny række efter den sidste. */
export function nextCell(cell, back) {
  const cells = [...cell.closest('table').querySelectorAll('th, td')];
  const next = cells[cells.indexOf(cell) + (back ? -1 : 1)];
  return next ?? (back ? cell : changeTable(cell, 'addRow').parentElement.cells[0]);
}

export const placeCaret = item => { getSelection().selectAllChildren(item); getSelection().collapseToEnd(); };
