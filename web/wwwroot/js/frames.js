// Laver et slide om til rammer med faste pladser, så hver del kan flyttes for sig, og skriver rammer ud som HTML.
// Pladserne måles på det, der er på skærmen, så slidet ser ud som før.
import { placeFrame, setSizes, width } from './deck.js';

const inline = new Set(['strong', 'b', 'em', 'i', 'u', 'span', 'small', 'code', 'br']);
const rows = '.columns, .three-columns, .flow';
const boxes = '.panel, .callout, .accent-line';
const texts = 'p, h2, h3, ul, ol, div, figcaption';
/** Klasser, som indholdet arver fra det, der ligger udenom. */
const inherited = ['compact', 'center', 'muted', 'highlight'];

const isBlank = node => node.nodeType === Node.COMMENT_NODE || (node.nodeType === Node.TEXT_NODE && !node.data.trim());
const isInline = node => node.nodeType === Node.TEXT_NODE || inline.has(node.localName);

/** Et element, der kun lægger andre elementer på plads. */
function isLayout(item) {
  if (!item.matches('section, div, figure') || item.matches(`${boxes}, .arrow, .big-number, .subtitle, .eyebrow, .asset-missing`)) return false;
  return item.matches(`${rows}, .title-slide`) || [...item.children].some(x => !inline.has(x.localName));
}

/** En boks, hvor billeder og kolonner skal kunne flyttes for sig. */
const isGroup = item => item.matches('.panel, .callout') && item.querySelector(`img, video, .asset-missing, ${rows}, .panel, .callout, table, pre`);

/** Løs tekst får sit eget element. Browseren viser det på samme måde. */
export function wrapText(container) {
  let block = null;
  for (const node of [...container.childNodes]) {
    if (!isInline(node) || node.nodeType === Node.COMMENT_NODE) {
      block = null;
    } else if (block) {
      block.append(node);
    } else if (!isBlank(node)) {
      block = document.createElement('div');
      node.before(block);
      block.append(node);
    }
  }
}

/** Finder de dele, der hver skal være en ramme. */
function collect(container, context, found) {
  wrapText(container);
  let group = null;
  for (const item of container.children) {
    const classes = [...new Set([...context.classes, ...inherited.filter(x => item.classList.contains(x))])];
    const inFlow = context.inFlow || item.matches('.flow');
    if (isLayout(item)) {
      group = null;
      collect(item, { ...context, classes, inFlow, isCover: context.isCover || item.matches('.title-slide') }, found);
    } else if (isGroup(item)) {
      group = null;
      if (inFlow && item.matches('.panel') && !classes.includes('center')) classes.push('center');
      found.push({ items: [item], background: true });
      collect(item, { ...context, classes, inFlow, panel: item.matches('.panel') }, found);
    } else {
      const isText = item.matches(texts) && !item.matches(`${boxes}, .eyebrow, .arrow, .asset-missing`);
      if (isText && group && !context.panel && !container.matches(rows)) {
        group.items.push(item);
        continue;
      }

      const next = { items: [item], ...context, inFlow };
      found.push(next);
      group = isText ? next : null;
    }
  }
}

// To decimaler: en tabel eller en linje, der lige akkurat passer, må ikke blive brudt et andet sted.
const down = n => Math.floor(n * 100) / 100;
const up = n => Math.ceil(n * 100) / 100;

/** Pladsen på lærredet, uanset hvor stort slidet er på skærmen. */
function measure(items, deck) {
  const box = deck.getBoundingClientRect();
  const pixel = box.width / width;
  const rects = items.map(x => x.getBoundingClientRect());
  const x = down((Math.min(...rects.map(r => r.left)) - box.left) / pixel);
  const y = down((Math.min(...rects.map(r => r.top)) - box.top) / pixel);
  return {
    x, y,
    w: up((Math.max(...rects.map(r => r.right)) - box.left) / pixel - x),
    h: up((Math.max(...rects.map(r => r.bottom)) - box.top) / pixel - y),
  };
}

export function createFrame(place, classes = [], content = []) {
  const frame = document.createElement('div');
  frame.className = ['frame', ...classes].join(' ');
  move(frame, place);
  frame.append(...content);
  return frame;
}

/** Giver rammen en ny plads. */
export function move(frame, place) {
  for (const [name, value] of Object.entries(place)) frame.dataset[name] = String(Math.round(value * 100) / 100);
}

function build({ items, background, classes = [], isCover, inFlow, panel, place }, scale) {
  const [item] = items;
  let frame;
  if (item.matches(boxes)) {
    frame = createFrame(place, [...new Set([...item.classList, ...classes])]);
    if (inFlow && item.matches('.panel')) frame.classList.add('center');
    if (!background) {
      wrapText(item);
      frame.append(...item.childNodes);
    }
  } else {
    if (isCover && item.matches('h1')) item.classList.add('front-title');
    if (item.matches('blockquote')) wrapText(item);
    // Teksten står ikke længere inde i boksen, så den får boksens størrelse og farve med.
    if (panel) {
      for (const p of items.filter(x => x.matches('p'))) p.dataset.size = '25';
      for (const h of items.filter(x => x.matches('h3'))) h.classList.add('highlight');
    }
    frame = createFrame(place, classes, items);
  }

  if (scale < .9999) frame.dataset.scale = scale.toFixed(4);
  return frame;
}

/** Laver alt på slidet, der ikke er rammer, om til rammer. Billederne skal være hentet, og slidet skal kunne ses. */
export function toFrames(deck) {
  const fit = deck.querySelector('.deck-fit');
  const layer = deck.querySelector('.deck-frames');
  if ([...fit.childNodes].every(isBlank)) return layer;

  const found = [];
  collect(fit, { classes: [], isCover: false, inFlow: false, panel: false }, found);
  const scale = fit.getBoundingClientRect().width / fit.offsetWidth / (deck.getBoundingClientRect().width / width);
  // Alt måles, før noget flyttes.
  for (const part of found) part.place = measure(part.items, deck);
  layer.prepend(...found.map(x => build(x, scale)));
  fit.replaceChildren();
  fit.removeAttribute('style');
  setSizes(layer);
  for (const frame of layer.children) placeFrame(frame);
  return layer;
}

const attributes = ['class', 'colspan', 'rowspan', 'alt', 'src', 'data-asset', 'data-size'];
const frameAttributes = ['data-x', 'data-y', 'data-w', 'data-h', 'data-scale', 'data-valign'];

/** Rammerne som HTML uden det, der kun hører til visningen. */
export function serialize(frames) {
  return [...frames].map(original => {
    const frame = original.cloneNode(true);
    for (const box of frame.querySelectorAll('.asset-missing[data-asset]')) {
      const isVideo = /\.(mp4|webm)$/i.test(box.dataset.asset);
      const media = document.createElement(isVideo ? 'video' : 'img');
      media.dataset.asset = box.dataset.asset;
      if (!isVideo) media.alt = box.textContent;
      box.replaceWith(media);
    }

    for (const item of [frame, ...frame.querySelectorAll('*')]) {
      for (const { name } of [...item.attributes]) {
        if (!attributes.includes(name) && !(item === frame && frameAttributes.includes(name))) item.removeAttribute(name);
      }
      if (!item.className) item.removeAttribute('class');
    }
    return frame.outerHTML;
  }).join('\n');
}
