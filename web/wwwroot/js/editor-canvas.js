// Lærredet i editoren: vælg, flyt og skalér rammer, og skriv i dem.
// Alle mål er i slidets egne enheder (1280 x 720), uanset hvor stort det er på skærmen.
import { el, height, placeFrame, renderSlide, width } from './deck.js';
import { getCaret, nextCell, normalize, placeCaret, selectAll, setCaret } from './editor-text.js';
import { createFrame, move, serialize, toFrames } from './frames.js';

const margin = 68;
const snapDistance = 6;
const minSize = 10;
const mediaTimeout = 8000;
const directions = { nw: [-1, -1], n: [0, -1], ne: [1, -1], e: [1, 0], se: [1, 1], s: [0, 1], sw: [-1, 1], w: [-1, 0] };

export const isMedia = frame => frame.childElementCount === 1 && frame.firstElementChild.matches('img, video, .asset-missing');
export const isText = frame => !isMedia(frame) && !frame.matches('.accent-line');
const isBox = frame => frame.matches('.panel, .callout');
const placeOf = frame => ({ x: Number(frame.dataset.x), y: Number(frame.dataset.y), w: Number(frame.dataset.w), h: Number(frame.dataset.h) });
const newBlock = frame => { const block = el(frame.matches('.callout') ? 'div' : 'p'); block.append(el('br')); return block; };

/** Venter på billeder og video, for deres størrelse bestemmer, hvor resten af slidet står. */
async function mediaReady(root) {
  const waiting = [...root.querySelectorAll('img, video')].filter(x => x.localName === 'img' ? !x.complete : x.readyState < 1);
  if (waiting.length) {
    await Promise.race([
      Promise.all(waiting.map(x => new Promise(done => { for (const type of ['load', 'loadedmetadata', 'error']) x.addEventListener(type, done, { once: true }); }))),
      new Promise(done => { setTimeout(done, mediaTimeout); }),
    ]);
  }
  // deck.js tilpasser slidet lige efter hændelsen.
  await new Promise(done => { setTimeout(done); });
}

/**
 * @param parts.stage Det, der tager imod mus og taster.
 * @param parts.canvas Rammen, som slidet tegnes i.
 * @param parts.overlay Laget med markeringer oven på slidet.
 * @param events.change Noget på slidet er ændret. Får en gruppe, så mange små ændringer bliver til én.
 * @param events.select Markeringen er ændret.
 */
export function createCanvas({ stage, canvas, overlay }, events) {
  let layer = null;
  let selected = [];
  let editing = null;
  let before = '';
  let firstBlock = null;
  let caret = null;
  let guides = [];
  let marquee = null;
  let turn = 0;

  const deck = () => canvas.firstElementChild;
  const frames = () => layer ? [...layer.children] : [];

  function toPoint(e) {
    const box = deck().getBoundingClientRect();
    return { x: (e.clientX - box.left) / box.width * width, y: (e.clientY - box.top) / box.height * height };
  }

  // Markeringer

  function mark(className, { x, y, w, h }) {
    const box = el('div', className);
    box.style.left = `${x / width * 100}%`;
    box.style.top = `${y / height * 100}%`;
    box.style.width = `${w / width * 100}%`;
    box.style.height = `${h / height * 100}%`;
    return box;
  }

  function draw() {
    overlay.style.left = `${canvas.offsetLeft}px`;
    overlay.style.top = `${canvas.offsetTop}px`;
    overlay.style.width = `${canvas.offsetWidth}px`;
    overlay.style.height = `${canvas.offsetHeight}px`;
    const boxes = selected.map(frame => mark(`e-selected${frame === editing ? ' editing' : ''}`, placeOf(frame)));
    if (editing) boxes[0]?.append(el('div', 'e-grip'));
    if (boxes.length === 1) {
      for (const [name, [dx, dy]] of Object.entries(directions)) {
        const handle = el('div', 'e-handle');
        handle.dataset.handle = name;
        handle.style.left = `${(dx + 1) * 50}%`;
        handle.style.top = `${(dy + 1) * 50}%`;
        handle.style.cursor = `${name}-resize`;
        boxes[0].append(handle);
      }
    }
    overlay.replaceChildren(...boxes, ...guides, ...(marquee ? [mark('e-marquee', marquee)] : []));
  }

  function select(items) {
    selected = items;
    draw();
    events.select();
  }

  // Tekst

  function ensureBlock(frame) {
    if (frame.querySelector('p, div, h1, h2, h3, li, td, th, pre')) return;
    const block = firstBlock?.cloneNode(false) ?? newBlock(frame);
    block.replaceChildren(...frame.childNodes);
    if (!block.textContent) block.replaceChildren(el('br'));
    frame.replaceChildren(block);
    placeCaret(block);
  }

  function edit(frame, { all = false, at = null, point = null } = {}) {
    if (editing === frame) return;
    stopEdit();
    before = frame.innerHTML;
    frame.contentEditable = 'true';
    frame.spellcheck = false;
    editing = frame;
    frame.focus({ preventScroll: true });
    document.execCommand('defaultParagraphSeparator', false, frame.matches('.callout') ? 'div' : 'p');
    ensureBlock(frame);
    const block = frame.querySelector('p, div, h1, h2, h3');
    firstBlock = block?.closest('table') ? null : block?.cloneNode(false) ?? null;

    const position = point && (document.caretPositionFromPoint?.(point.x, point.y) ?? null);
    const range = point && !position ? document.caretRangeFromPoint?.(point.x, point.y) : null;
    const node = position?.offsetNode ?? range?.startContainer;
    if (all) selectAll(frame);
    else if (at) setCaret(frame, at);
    else if (node && frame.contains(node)) getSelection().setBaseAndExtent(node, position?.offset ?? range.startOffset, node, position?.offset ?? range.startOffset);
    else placeCaret(frame);
    select([frame]);
  }

  /** Slutter med at skrive og rydder op i teksten. En tom tekstramme bliver fjernet. */
  function stopEdit() {
    if (!editing) return;
    const frame = editing;
    const isEmpty = !frame.textContent.trim() && !frame.querySelector('img, video, table');
    editing = caret = firstBlock = null;
    if (frame.contains(document.activeElement)) stage.focus({ preventScroll: true });
    frame.removeAttribute('contenteditable');
    frame.removeAttribute('spellcheck');
    getSelection().removeAllRanges();
    if (isEmpty && !isBox(frame)) {
      frame.remove();
      selected = selected.filter(x => x !== frame);
    } else if (isEmpty) {
      frame.replaceChildren();
    } else if (frame.innerHTML !== before) {
      normalize(frame);
      placeFrame(frame);
    }
    draw();
    events.change('text');
    events.select();
  }

  /** Gør rammen så høj, at teksten kan være der. Først når slidet er fyldt, bliver teksten mindre. */
  function grow(frame) {
    if (!isText(frame) || !frame.childElementCount) return;
    const scale = Number(frame.dataset.scale) || 1;
    const { y, w, h } = placeOf(frame);
    frame.style.width = `${w / scale}px`;
    frame.style.height = 'auto';
    frame.style.transform = '';
    const needed = frame.offsetHeight * scale;
    if (needed > h + 1.5) move(frame, { h: Math.max(h, Math.min(needed, height - 14 - y)) });
    placeFrame(frame);
  }

  function onInput() {
    if (!editing) return;
    ensureBlock(editing);
    grow(editing);
    draw();
    events.change('text');
  }

  /** Udfører en ændring på rammerne og gemmer den som én, der kan fortrydes. */
  function apply(action, items = selected, group = '') {
    if (editing) {
      editing.focus({ preventScroll: true });
      if (caret) setCaret(editing, caret);
    }
    for (const frame of items) {
      action(frame);
      if (frame.isConnected) grow(frame);
    }
    draw();
    events.change(group);
    events.select();
  }

  // Flyt og skalér

  /** Finder den linje, der er tættest på en af kanterne. */
  function snap(edges, lines) {
    let best = null;
    for (const edge of edges) {
      for (const line of lines) {
        const delta = line - edge;
        if (Math.abs(delta) <= snapDistance && (!best || Math.abs(delta) < Math.abs(best.delta))) best = { delta, line };
      }
    }
    return best;
  }

  function snapLines() {
    const x = [margin, width / 2, width - margin];
    const y = [height / 2];
    for (const frame of frames().filter(f => !selected.includes(f))) {
      const p = placeOf(frame);
      x.push(p.x, p.x + p.w / 2, p.x + p.w);
      y.push(p.y, p.y + p.h / 2, p.y + p.h);
    }
    return { x, y };
  }

  const showGuides = (x, y) => {
    guides = [];
    if (x) guides.push(mark('e-guide', { x: x.line, y: 0, w: 1, h: height }));
    if (y) guides.push(mark('e-guide', { x: 0, y: y.line, w: width, h: 1 }));
  };

  /** Følger musen, til knappen slippes. Et lille ryk er et klik og ikke en flytning. */
  function track(start, onMove, onEnd) {
    let moved = false;
    stage.setPointerCapture(start.pointerId);
    const from = toPoint(start);
    const moving = e => {
      if (!moved && Math.hypot(e.clientX - start.clientX, e.clientY - start.clientY) < 3) return;
      moved = true;
      const to = toPoint(e);
      onMove(to.x - from.x, to.y - from.y, e, to);
      draw();
    };
    const end = e => {
      stage.removeEventListener('pointermove', moving);
      stage.removeEventListener('pointerup', end);
      stage.removeEventListener('pointercancel', end);
      guides = [];
      marquee = null;
      draw();
      onEnd(moved, e);
    };
    stage.addEventListener('pointermove', moving);
    stage.addEventListener('pointerup', end);
    stage.addEventListener('pointercancel', end);
  }

  function startMove(e, onClick) {
    const items = selected.map(frame => [frame, placeOf(frame)]);
    const lines = snapLines();
    const places = items.map(x => x[1]);
    const left = Math.min(...places.map(p => p.x));
    const top = Math.min(...places.map(p => p.y));
    const right = Math.max(...places.map(p => p.x + p.w));
    const bottom = Math.max(...places.map(p => p.y + p.h));
    track(e, (dx, dy, now) => {
      if (now.shiftKey) {
        if (Math.abs(dx) > Math.abs(dy)) dy = 0;
        else dx = 0;
      }
      const x = !now.altKey && (dx || !now.shiftKey) ? snap([left + dx, (left + right) / 2 + dx, right + dx], lines.x) : null;
      const y = !now.altKey && (dy || !now.shiftKey) ? snap([top + dy, (top + bottom) / 2 + dy, bottom + dy], lines.y) : null;
      showGuides(x, y);
      for (const [frame, place] of items) {
        move(frame, { x: place.x + dx + (x?.delta ?? 0), y: place.y + dy + (y?.delta ?? 0) });
        placeFrame(frame);
      }
    }, (moved, end) => { if (moved) events.change(); else onClick?.(end); });
  }

  function startResize(e, [sx, sy]) {
    const [frame] = selected;
    const place = placeOf(frame);
    const lines = snapLines();
    const minW = Math.min(minSize, place.w);
    const minH = Math.min(minSize, place.h);
    track(e, (dx, dy, now) => {
      const keep = sx && sy && isMedia(frame) !== now.shiftKey;
      const free = !now.altKey && !keep;
      const x = sx && free ? snap([(sx > 0 ? place.x + place.w : place.x) + dx], lines.x) : null;
      const y = sy && free ? snap([(sy > 0 ? place.y + place.h : place.y) + dy], lines.y) : null;
      showGuides(x, y);
      let w = Math.max(minW, place.w + sx * (dx + (x?.delta ?? 0)));
      let h = Math.max(minH, place.h + sy * (dy + (y?.delta ?? 0)));
      if (keep) {
        const k = Math.max(w / place.w, h / place.h);
        w = place.w * k;
        h = place.h * k;
      }
      move(frame, { x: sx < 0 ? place.x + place.w - w : place.x, y: sy < 0 ? place.y + place.h - h : place.y, w, h });
      placeFrame(frame);
    }, moved => { if (moved) events.change(); });
  }

  function startMarquee(e, kept) {
    const from = toPoint(e);
    track(e, (dx, dy, now, to) => {
      marquee = { x: Math.min(from.x, to.x), y: Math.min(from.y, to.y), w: Math.abs(dx), h: Math.abs(dy) };
      selected = [...new Set([...kept, ...frames().filter(frame => {
        const p = placeOf(frame);
        return p.x >= marquee.x && p.y >= marquee.y && p.x + p.w <= marquee.x + marquee.w && p.y + p.h <= marquee.y + marquee.h;
      })])];
    }, () => events.select());
  }

  function onPointerDown(e) {
    if (e.button !== 0 || !layer) return;
    const { handle } = e.target.dataset;
    if (handle) {
      e.preventDefault();
      startResize(e, directions[handle]);
      return;
    }
    if (e.target.matches('.e-grip')) {
      e.preventDefault();
      startMove(e);
      return;
    }

    let frame = e.target.closest('.frame');
    if (frame && frame === editing) return; // Browseren flytter markøren
    e.preventDefault();
    stopEdit();
    stage.focus({ preventScroll: true });
    if (!frame?.isConnected) frame = null;
    const isMulti = e.shiftKey || e.ctrlKey || e.metaKey;
    if (!frame) {
      const kept = isMulti ? selected : [];
      select(kept);
      startMarquee(e, kept);
    } else if (isMulti) {
      select(selected.includes(frame) ? selected.filter(x => x !== frame) : [...selected, frame]);
    } else {
      const wasAlone = selected.length === 1 && selected[0] === frame;
      const wasSelected = selected.includes(frame);
      if (!wasSelected) select([frame]);
      startMove(e, end => {
        if (wasAlone && isText(frame)) edit(frame, { point: { x: end.clientX, y: end.clientY } });
        else if (wasSelected && !wasAlone) select([frame]);
      });
    }
  }

  function onDoubleClick(e) {
    const frame = e.target.closest?.('.frame');
    if (frame && frame !== editing && layer?.contains(frame) && isText(frame)) edit(frame, { point: { x: e.clientX, y: e.clientY } });
  }

  // Taster

  /** Taster på lærredet. Giver true, når tasten er brugt. */
  function onKey(e) {
    if (!layer) return false;
    if (editing) {
      if (e.key === 'Escape') {
        const frame = editing;
        stopEdit();
        select(frame.isConnected ? [frame] : []);
        return true;
      }
      if (e.key === 'Tab') {
        const start = getSelection().anchorNode;
        const cell = (start?.nodeType === Node.TEXT_NODE ? start.parentElement : start)?.closest?.('td, th');
        if (cell) {
          placeCaret(nextCell(cell, e.shiftKey));
          onInput();
        }
        return true;
      }
      return false;
    }

    const all = frames();
    if (e.ctrlKey || e.metaKey) {
      if (e.key.toLowerCase() === 'a') { select(all); return true; }
      if (e.key.toLowerCase() === 'd') { duplicate(); return true; }
      return false;
    }
    if (e.key === 'Tab') {
      const next = all[selected.length ? all.indexOf(selected.at(-1)) + (e.shiftKey ? -1 : 1) : e.shiftKey ? all.length - 1 : 0];
      select(next ? [next] : []);
      return Boolean(next); // Efter den sidste ramme går Tab videre til resten af siden.
    }
    if (!selected.length) return false;
    if (e.key === 'Escape') { select([]); return true; }
    if (e.key === 'Delete' || e.key === 'Backspace') { remove(); return true; }
    if (e.key === 'Enter' || e.key === 'F2') {
      if (selected.length === 1 && isText(selected[0])) edit(selected[0]);
      return true;
    }
    const step = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] }[e.key];
    if (!step) return false;
    const size = e.shiftKey ? 10 : 1;
    for (const frame of selected) {
      const { x, y } = placeOf(frame);
      move(frame, { x: x + step[0] * size, y: y + step[1] * size });
      placeFrame(frame);
    }
    draw();
    events.change('nudge');
    return true;
  }

  // Rammer

  function insert(items) {
    stopEdit();
    layer.append(...items);
    items.forEach(grow);
    stage.focus({ preventScroll: true });
    select(items);
    events.change();
  }

  /** Lægger en ny ramme på slidet, lidt forskudt, hvis der allerede er en på pladsen. */
  function add(place, classes, content) {
    const next = { ...place };
    while (frames().some(f => Math.abs(Number(f.dataset.x) - next.x) < 2 && Math.abs(Number(f.dataset.y) - next.y) < 2)) {
      next.x += 22;
      next.y += 22;
    }
    const frame = createFrame(next, classes, content);
    insert([frame]);
    return frame;
  }

  function copies(items, offset) {
    return items.map(x => {
      const copy = x.cloneNode(true);
      copy.removeAttribute('contenteditable');
      move(copy, { x: Number(x.dataset.x) + offset, y: Number(x.dataset.y) + offset });
      return copy;
    });
  }

  function duplicate() {
    stopEdit();
    if (selected.length) insert(copies(selected, 22));
  }

  function remove() {
    const items = selected;
    stopEdit();
    for (const frame of items) frame.remove();
    select([]);
    events.change();
  }

  /** Rækkefølgen er, hvad der ligger forrest. */
  function reorder(toFront) {
    const items = frames().filter(x => selected.includes(x));
    if (toFront) layer.append(...items);
    else layer.prepend(...items);
    events.change();
  }

  /** Viser et slide som rammer. Giver false, hvis et andet slide blev valgt imens. */
  async function show(course, index, state = {}) {
    const mine = ++turn;
    stage.classList.remove('busy');
    stopEdit();
    layer = null;
    select([]);
    renderSlide(canvas, course, index);
    const isOld = canvas.querySelector('.deck-fit').textContent.trim() || canvas.querySelector('.deck-fit > *');
    if (isOld) {
      stage.classList.add('busy');
      await mediaReady(canvas);
      if (mine !== turn) return false;
      stage.classList.remove('busy');
    }
    layer = toFrames(deck());
    const all = frames();
    select((state.selected ?? []).map(i => all[i]).filter(Boolean));
    if (state.caret && selected.length === 1) edit(selected[0], { at: state.caret });
    return true;
  }

  stage.addEventListener('pointerdown', onPointerDown);
  stage.addEventListener('dblclick', onDoubleClick);
  canvas.addEventListener('input', onInput);
  canvas.addEventListener('beforeinput', e => {
    // Fortryd ligger i editoren, og HTML fra andre steder må ikke komme med.
    if (/^history|FromDrop$|^format/.test(e.inputType)) e.preventDefault();
  });
  canvas.addEventListener('dragstart', e => e.preventDefault());
  document.addEventListener('selectionchange', () => {
    if (!editing) return;
    const now = getCaret(editing);
    if (now) {
      caret = now;
      events.select();
    }
  });
  new ResizeObserver(draw).observe(stage);

  return {
    show, select, edit, stopEdit, onKey, apply, insert, add, copies, duplicate, remove, reorder, draw,
    /** Slidet som HTML. */
    html: () => serialize(frames()),
    get isReady() { return layer !== null; },
    get frames() { return frames(); },
    get selected() { return selected; },
    get editing() { return editing; },
    /** Markeringen, så den kan sættes igen efter Fortryd. */
    get state() {
      const all = frames();
      return { selected: selected.map(x => all.indexOf(x)), caret: editing ? getCaret(editing) ?? caret : null };
    },
    toPoint,
  };
}
