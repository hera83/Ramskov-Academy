// Editoren: slides, fortryd, værktøjslinjen og Gem. Selve lærredet ligger i editor-canvas.js og teksten i editor-text.js.
import { ApiError, request, send } from './api.js';
import { el, height, keepVisible, renderSlide, width } from './deck.js';
import { ask, confirmed } from './dialogs.js';
import { createCanvas, isMedia, isText } from './editor-canvas.js';
import * as text from './editor-text.js';
import { move } from './frames.js';

const $ = id => document.getElementById(id);
const maxHistory = 100;
const groupTime = 800;

const frame = (x, y, w, h, content, classes = '', more = '') =>
  `<div class="frame${classes && ` ${classes}`}" data-x="${x}" data-y="${y}" data-w="${w}" data-h="${h}"${more}>${content}</div>`;
const heading = frame(68, 94, 1144, 61, '<h1>Titel</h1>') + frame(68, 178, 84, 5, '', 'accent-line');
const list = '<ul><li>Første punkt</li><li>Andet punkt</li><li>Tredje punkt</li></ul>';
const column = '<h3>Overskrift</h3><p>Tekst</p>';

/** De samme layouts står i AI-instruksen (documents/undervisnings-instructions.md). */
const layouts = {
  'Titel og tekst': heading + frame(68, 208, 1144, 420, list),
  'To kolonner': heading + frame(68, 208, 555, 420, column, 'panel') + frame(657, 208, 555, 420, column, 'panel'),
  'Tekst og billede': heading + frame(68, 208, 555, 420, list) + frame(657, 208, 555, 420, '<p>Indsæt et billede her</p>', 'panel center', ' data-valign="middle"'),
  Forside: frame(68, 212, 1144, 27, '<p class="eyebrow">Emne</p>') + frame(68, 259, 1080, 162, '<h1 class="front-title">Titel på kurset</h1>', '', ' data-valign="middle"')
    + frame(68, 444, 84, 5, '', 'accent-line') + frame(68, 474, 1000, 48, '<p class="subtitle">Undertitel</p>'),
  Tom: '',
};

function parse(html) {
  const template = document.createElement('template');
  template.innerHTML = html;
  return template.content;
}

/**
 * @param course Kurset på siden med slides og udgave.
 * @param reload Henter kurset igen, når det er gemt.
 */
export function createEditor(course, reload) {
  const { save: saveUrl, assets: assetsUrl, addAsset: addAssetUrl } = $('editor').dataset;
  const canvas = createCanvas({ stage: $('eStage'), canvas: $('eCanvas'), overlay: $('eOverlay') }, { change: commit, select: showTools });

  // Et slide er { key, title, html, original, notes, minutes }. html er null, til slidet er rettet.
  let slides = [];
  let key = 0;
  let lastKey = 0;
  /** Slidets id på serveren, og det indhold, serveren har. */
  let ids = new Map();
  let savedHtml = new Map();
  let savedState = '';
  let history = [];
  let position = 0;
  let shown = '';
  let shownHeading = '';
  let group = '';
  let groupUntil = 0;
  let clipboard = null;
  let busy = false;
  let thumbs = new Map();
  let thumbTimer;
  let onClosed = null;

  const current = () => slides.find(x => x.key === key);
  const indexOf = k => slides.findIndex(x => x.key === k);
  const contentOf = slide => slide.html === null ? slide.original : parse(slide.html);
  const state = () => JSON.stringify(slides.map(x => [x.key, x.title, x.html]));
  const isDirty = () => $('editor').open && state() !== savedState;
  const view = () => ({ title: course.title, slides: slides.map(x => ({ title: x.title, get content() { return contentOf(x); } })) });

  function status(message = '', kind = '') {
    $('eStatus').textContent = message;
    $('eStatus').className = `e-status ${kind}`;
  }

  // Slides fra serveren

  const fromCourse = slide => ({ key: ++lastKey, title: slide.title, html: null, original: slide.content, notes: slide.notes.textContent, minutes: slide.minutes });

  async function open(index) {
    slides = course.slides.map(fromCourse);
    ids = new Map(slides.map((x, i) => [x.key, course.slides[i].id]));
    savedHtml = new Map(slides.map(x => [x.key, null]));
    savedState = state();
    history = [];
    position = -1;
    group = '';
    key = slides[index].key;
    status();
    $('editor').showModal();
    drawThumbs();
    await showSlide();
    record();
    $('eStage').focus({ preventScroll: true });
    return new Promise(resolve => { onClosed = resolve; });
  }

  const headingText = () => $('eCanvas').querySelector('.deck-frames h1')?.innerText.replace(/\s+/g, ' ').trim() ?? '';

  async function showSlide(selection) {
    $('eTitle').value = current().title;
    markThumb();
    if (!await canvas.show(view(), indexOf(key), selection)) return;
    shown = canvas.html();
    shownHeading = headingText();
    showTools();
  }

  /** Skifter til et andet slide og husker det, der er ved at blive skrevet. */
  function go(next) {
    if (next === undefined || next === key) return;
    canvas.stopEdit();
    key = next;
    group = '';
    showSlide();
  }

  // Ændringer og fortryd

  /** Gemmer det, der er på lærredet, i slidet. */
  function commit(name = '') {
    if (!canvas.isReady) return;
    const html = canvas.html();
    if (html === shown) return;
    shown = html;
    const slide = current();
    slide.html = html;
    // Navnet følger titlen på slidet, så længe de er ens.
    const now = headingText();
    if (slide.title === shownHeading && now) {
      slide.title = now.slice(0, $('eTitle').maxLength);
      $('eTitle').value = slide.title;
    }
    shownHeading = now;
    record(name);
  }

  function record(name = '') {
    const next = { slides: slides.map(x => ({ ...x })), key, state: canvas.state, json: state() };
    if (next.json === history[position]?.json) return;
    const isSame = name && name === group && Date.now() < groupUntil && position > 0;
    if (!isSame) position++;
    history.splice(position, Infinity, next);
    if (history.length > maxHistory) {
      history.shift();
      position--;
    }
    group = name;
    groupUntil = Date.now() + groupTime;
    status();
    showHistory();
    clearTimeout(thumbTimer);
    thumbTimer = setTimeout(drawThumbs, 150);
  }

  function showHistory() {
    $('eUndo').disabled = position < 1;
    $('eRedo').disabled = position >= history.length - 1;
  }

  async function travel(step) {
    canvas.stopEdit();
    const from = history[position];
    const to = history[position + step];
    if (!to) return;
    position += step;
    group = '';
    slides = to.slides.map(x => ({ ...x }));
    // Vis det slide, hvor ændringen skete.
    const changedKey = step < 0 ? from.key : to.key;
    key = indexOf(changedKey) < 0 ? to.key : changedKey;
    status();
    showHistory();
    drawThumbs();
    await showSlide(key === to.key ? to.state : undefined);
  }

  // Listen med slides

  function createThumb(slide) {
    const button = el('button', 'thumb');
    const label = el('span', 'thumb-label');
    label.append(el('span'), el('span'));
    button.type = 'button';
    button.draggable = true;
    button.append(el('div', 'slide-frame mini'), label);
    button.addEventListener('click', () => go(slide.key));
    button.addEventListener('dragstart', e => { go(slide.key); e.dataTransfer.effectAllowed = 'move'; e.dataTransfer.setData('text/plain', slide.title); dragged = slide.key; });
    button.addEventListener('dragend', () => { dragged = null; });
    button.addEventListener('dragover', e => {
      if (dragged === null) return;
      e.preventDefault();
      const box = button.getBoundingClientRect();
      const isAfter = e.clientY > box.top + box.height / 2;
      button.classList.toggle('drop-after', isAfter);
      button.classList.toggle('drop-before', !isAfter);
    });
    button.addEventListener('dragleave', () => button.classList.remove('drop-after', 'drop-before'));
    button.addEventListener('drop', e => {
      if (dragged === null) return;
      e.preventDefault();
      const isAfter = button.classList.contains('drop-after');
      button.classList.remove('drop-after', 'drop-before');
      if (dragged === slide.key) return;
      const [moving] = slides.splice(indexOf(dragged), 1);
      slides.splice(indexOf(slide.key) + (isAfter ? 1 : 0), 0, moving);
      changedList();
    });
    return { button };
  }
  let dragged = null;

  /** Tegner kun de slides, der er ændret. */
  function drawThumbs() {
    const all = view();
    const next = new Map();
    const order = slides.map((slide, i) => {
      const thumb = thumbs.get(slide.key) ?? createThumb(slide);
      next.set(slide.key, thumb);
      return { slide, i, thumb };
    });
    thumbs = next;
    const buttons = order.map(x => x.thumb.button);
    const list = $('eThumbs');
    if (buttons.length !== list.children.length || buttons.some((x, i) => x !== list.children[i])) list.replaceChildren(...buttons);
    for (const { slide, i, thumb } of order) {
      const look = JSON.stringify([slide.html, slide.html === null ? slide.key : 0, i, slides.length]);
      const [number, title] = thumb.button.lastChild.children;
      number.textContent = String(i + 1).padStart(2, '0');
      title.textContent = slide.title;
      thumb.button.setAttribute('aria-label', `Slide ${i + 1}: ${slide.title}`);
      if (thumb.look === look && thumb.original === slide.original) continue;
      thumb.look = look;
      thumb.original = slide.original;
      renderSlide(thumb.button.firstChild, all, i, true);
    }
    markThumb();
  }

  function markThumb() {
    for (const [k, { button }] of thumbs) button.setAttribute('aria-current', String(k === key));
    const thumb = thumbs.get(key);
    if (thumb) keepVisible($('eThumbs'), thumb.button);
    const index = indexOf(key);
    for (const button of document.querySelectorAll('[data-slide]')) {
      const { slide } = button.dataset;
      button.disabled = (slide === 'up' && index === 0) || (slide === 'down' && index === slides.length - 1) || (slide === 'delete' && slides.length === 1);
    }
  }

  /** Slidenes rækkefølge eller antal er ændret. */
  function changedList() {
    drawThumbs();
    record();
  }

  async function insertSlide(slide) {
    canvas.stopEdit();
    slides.splice(indexOf(key) + 1, 0, slide);
    key = slide.key;
    drawThumbs();
    record();
    await showSlide();
  }

  const slideActions = {
    up: () => moveSlide(-1),
    down: () => moveSlide(1),
    duplicate() {
      canvas.stopEdit();
      insertSlide({ ...current(), key: ++lastKey });
    },
    delete() {
      canvas.stopEdit();
      const index = indexOf(key);
      slides.splice(index, 1);
      key = slides[Math.min(index, slides.length - 1)].key;
      drawThumbs();
      showSlide();
      record();
    },
  };

  function moveSlide(step) {
    canvas.stopEdit();
    const index = indexOf(key);
    const [slide] = slides.splice(index, 1);
    slides.splice(index + step, 0, slide);
    changedList();
  }

  function chooseLayout() {
    const dialog = el('dialog', 'e-assets');
    const head = el('div', 'dialog-head');
    const close = el('button', '', '✕');
    const choices = el('div', 'e-asset-list');
    const buttons = Object.entries(layouts).map(([name, html]) => {
      const button = el('button');
      button.type = 'button';
      button.append(el('div', 'slide-frame mini'), el('span', '', name));
      button.addEventListener('click', () => {
        dialog.close();
        insertSlide({ key: ++lastKey, title: { Tom: 'Nyt slide', Forside: 'Titel på kurset' }[name] ?? 'Titel', html, original: null, notes: '', minutes: null }).then(() => {
          const title = canvas.frames.find(x => x.querySelector('h1'));
          if (title) canvas.edit(title, { all: true });
        });
      });
      return button;
    });
    close.type = 'button';
    close.setAttribute('aria-label', 'Luk');
    close.addEventListener('click', () => dialog.close());
    head.append(el('h2', '', 'Vælg et layout'), close);
    choices.append(...buttons);
    dialog.append(head, choices);
    dialog.setAttribute('aria-label', 'Vælg et layout');
    dialog.addEventListener('close', () => dialog.remove());
    document.body.append(dialog);
    dialog.showModal();
    buttons.forEach((button, i) => renderSlide(button.firstChild, { title: course.title, slides: [{ title: '', content: parse(Object.values(layouts)[i]) }] }, 0, true));
    buttons[0].focus();
  }

  // Værktøjslinjen

  const textFrames = () => canvas.selected.filter(isText);

  function showTools() {
    const { selected, editing } = canvas;
    const texts = textFrames();
    const media = selected.length === 1 && isMedia(selected[0]) ? selected[0].firstElementChild : null;
    const now = texts.length ? text.describe(texts[0]) : null;
    $('eText').disabled = !now;
    $('eFrame').disabled = !selected.length;
    $('eStyle').value = now?.style ?? '';
    if (document.activeElement !== $('eSize')) $('eSize').value = now?.size ?? '';
    $('eColor').value = now?.color ?? 'ink';
    const press = (selector, isOn) => { for (const button of document.querySelectorAll(selector)) button.setAttribute('aria-pressed', String(Boolean(isOn(button)))); };
    press('[data-toggle]', x => now?.[x.dataset.toggle]);
    document.querySelector('[data-toggle=bold]').disabled = Boolean(now?.alwaysBold);
    press('[data-align]', x => now && now.align === x.dataset.align);
    press('[data-list]', x => now?.list === x.dataset.list);

    $('eBox').disabled = $('eValign').disabled = !texts.length;
    $('eBox').value = ['panel', 'callout'].find(x => texts[0]?.classList.contains(x)) ?? '';
    $('eValign').value = texts[0]?.dataset.valign ?? '';
    $('eTable').hidden = !(editing && now?.cell);
    $('eMedia').hidden = !media;
    if (media && document.activeElement !== $('eAlt')) {
      $('eAlt').value = media.alt ?? '';
      $('eAlt').hidden = media.localName === 'video';
    }
  }

  const format = action => canvas.apply(action, textFrames());

  function setSize() {
    const { value, validity } = $('eSize');
    if (validity.valid) format(x => text.setSize(x, value === '' ? null : Number(value)));
  }

  function setBox(name) {
    format(x => {
      x.classList.remove('panel', 'callout');
      if (name) x.classList.add(name);
    });
  }

  function setValign(value) {
    format(x => {
      if (value) x.dataset.valign = value;
      else delete x.dataset.valign;
    });
  }

  const frameActions = {
    front: () => canvas.reorder(true), back: () => canvas.reorder(false),
    duplicate: canvas.duplicate, delete: canvas.remove,
  };

  // Indsæt

  const nodes = html => [...parse(html).childNodes];
  const row = (tag, names) => `<tr>${names.map(x => `<${tag}>${x}</${tag}>`).join('')}</tr>`;
  const inserts = {
    text: () => write(canvas.add({ x: 390, y: 320, w: 500, h: 42 }, [], nodes('<p>Skriv din tekst</p>'))),
    panel: () => write(canvas.add({ x: 440, y: 250, w: 400, h: 200 }, ['panel'], nodes('<p>Skriv din tekst</p>'))),
    callout: () => write(canvas.add({ x: 340, y: 320, w: 600, h: 76 }, ['callout'], nodes('<div>Skriv din tekst</div>'))),
    code: () => write(canvas.add({ x: 340, y: 300, w: 600, h: 78 }, [], nodes('<pre>Skriv din kode</pre>'))),
    table: () => canvas.add({ x: 240, y: 230, w: 800, h: 180 }, [], nodes(`<table><thead>${row('th', ['Kolonne 1', 'Kolonne 2', 'Kolonne 3'])}</thead><tbody>${row('td', ['Tekst', 'Tekst', 'Tekst']).repeat(2)}</tbody></table>`)),
    arrow: () => canvas.add({ x: 615, y: 329, w: 50, h: 62 }, ['center'], nodes('<div class="arrow">→</div>')),
    line: () => canvas.add({ x: 490, y: 358, w: 300, h: 5 }, ['accent-line'], []),
    image: () => chooseAsset(),
  };

  function write(added) {
    canvas.edit(added, { all: true });
  }

  // Billeder

  const assetName = path => path.split('/').at(-1);

  function createMedia({ path, url, isVideo }, alt = '') {
    const media = el(isVideo ? 'video' : 'img');
    media.dataset.asset = path;
    media.src = url;
    if (isVideo) media.controls = true;
    else media.alt = alt;
    return media;
  }

  /** Størrelsen, når den er hentet, eller null, når browseren ikke kan vise filen. */
  const sizeOf = media => new Promise(done => {
    if (media.localName === 'video') {
      media.preload = 'metadata';
      media.onloadedmetadata = () => done([media.videoWidth || 640, media.videoHeight || 360]);
    } else {
      media.onload = () => done([media.naturalWidth || 400, media.naturalHeight || 300]);
    }
    media.onerror = () => done(null);
  });

  async function addMedia(asset, { target = null, point = null } = {}) {
    const slide = key;
    const media = createMedia(asset, target?.firstElementChild.alt ?? '');
    const size = await sizeOf(media);
    if (!size) throw new Error(`${assetName(asset.path)} kan ikke vises i browseren.`);
    if (slide !== key || !canvas.isReady) return; // Der er skiftet slide imens
    if (target?.isConnected) {
      canvas.apply(x => {
        // Billedet beholder sin midte og bredde.
        const { y, w, h } = x.dataset;
        const next = Number(w) * size[1] / size[0];
        x.replaceChildren(media);
        move(x, { h: next, y: Number(y) + (Number(h) - next) / 2 });
      }, [target]);
      canvas.select([target]);
      return;
    }
    const scale = Math.min(1, 620 / size[0], 420 / size[1]);
    const w = size[0] * scale;
    const h = size[1] * scale;
    const middle = point ?? { x: width / 2, y: height / 2 };
    canvas.add({ x: middle.x - w / 2, y: middle.y - h / 2, w, h }, [], [media]);
  }

  async function upload(files, options) {
    status('Uploader …');
    try {
      for (const file of files) {
        const form = new FormData();
        form.append('file', file, file.name);
        await addMedia(await request(addAssetUrl, form), options);
      }
      status();
      return true;
    } catch (error) {
      status(error.message, 'bad');
      return false;
    }
  }

  function chooseAsset(target = null) {
    canvas.stopEdit();
    $('eStage').focus({ preventScroll: true }); // Hertil går fokus, når vinduet lukkes
    const dialog = $('assets');
    const showError = message => {
      $('assetsStatus').textContent = message;
      $('assetsStatus').classList.toggle('hidden', !message);
    };
    showError('');
    $('assetsList').replaceChildren(el('p', 'hint', 'Henter …'));
    $('assetsFile').value = '';
    $('assetsFile').onchange = async () => {
      const files = [...$('assetsFile').files];
      if (!files.length) return;
      $('assetsUpload').disabled = true;
      const done = await upload(files.slice(0, target ? 1 : files.length), { target });
      $('assetsUpload').disabled = false;
      if (done) dialog.close();
      else showError($('eStatus').textContent);
    };
    dialog.showModal();

    request(assetsUrl).then(assets => {
      $('assetsList').replaceChildren(...assets.map(asset => {
        const button = el('button');
        button.type = 'button';
        if (asset.isVideo) {
          button.append(el('span', 'asset-video', 'Video'));
        } else {
          const image = el('img');
          image.loading = 'lazy';
          image.alt = '';
          image.src = asset.url;
          button.append(image);
        }
        button.append(el('span', '', assetName(asset.path)));
        button.addEventListener('click', () => { addMedia(asset, { target }).then(() => dialog.close(), error => showError(error.message)); });
        return button;
      }));
      if (!assets.length) $('assetsList').replaceChildren(el('p', 'hint', 'Kurset har ingen billeder endnu. Hent et fra computeren.'));
    }, error => { $('assetsList').replaceChildren(); showError(error.message); });
  }

  // Udklipsholderen

  const isField = target => target.matches?.('input, select, textarea');

  function onCopy(e) {
    if (canvas.editing || isField(e.target) || !canvas.selected.length) return;
    e.preventDefault();
    const items = canvas.frames.filter(x => canvas.selected.includes(x));
    clipboard = { items: canvas.copies(items, 0), text: items.map(x => x.innerText.trim()).filter(Boolean).join('\n') || 'Ramme', key };
    e.clipboardData.setData('text/plain', clipboard.text);
    if (e.type === 'cut') canvas.remove();
  }

  function onPaste(e) {
    if (isField(e.target) || busy || !canvas.isReady) return;
    e.preventDefault();
    const files = [...e.clipboardData.files].filter(x => /^(image|video)\//.test(x.type));
    const plain = e.clipboardData.getData('text/plain').replace(/\r\n/g, '\n');
    if (canvas.editing) {
      if (plain) document.execCommand('insertText', false, plain);
      else if (files.length) upload(files);
    } else if (clipboard && plain === clipboard.text.replace(/\r\n/g, '\n')) {
      // På et andet slide er pladsen den samme.
      canvas.insert(canvas.copies(clipboard.items, clipboard.key === key ? 22 : 0));
    } else if (files.length) {
      upload(files);
    } else if (plain.trim()) {
      canvas.add({ x: 290, y: 260, w: 700, h: 42 }, [], plain.trim().split(/\n+/).map(x => el('p', '', x)));
    }
  }

  // Gem og luk

  function setBusy(on) {
    busy = on;
    for (const part of $('editor').children) part.inert = on;
  }

  async function save() {
    if (busy) return false;
    canvas.stopEdit();
    if (!isDirty()) {
      status('Alt er gemt.', 'good');
      return true;
    }

    const selection = canvas.state;
    setBusy(true);
    status('Gemmer …');
    try {
      await sendSlides();
      await reload();
      // Serveren har slides i samme rækkefølge.
      ids = new Map(slides.map((x, i) => [x.key, course.slides[i].id]));
      savedHtml = new Map(slides.map(x => [x.key, x.html]));
      savedState = state();
      status('Slides er gemt.', 'good');
      return true;
    } catch (error) {
      status(error instanceof ApiError ? error.message : 'Noget gik galt. Prøv igen.', 'bad');
      return false;
    } finally {
      setBusy(false);
      $('eStage').focus({ preventScroll: true });
      if (selection.selected.length && !canvas.selected.length) canvas.select(selection.selected.map(i => canvas.frames[i]).filter(Boolean));
    }
  }

  async function sendSlides() {
    try {
      const answer = await send(saveUrl, {
        version: course.version,
        slides: slides.map(x => {
          const id = ids.get(x.key) ?? null;
          const isSaved = id && savedHtml.get(x.key) === x.html;
          return { id, title: x.title, html: isSaved ? null : x.html ?? sourceOf(x.original), notes: x.notes, minutes: x.minutes };
        }),
      });
      course.version = answer.version;
    } catch (error) {
      if (error.status !== 409) throw error;
      const isSure = await confirmed('Kurset er ændret et andet sted', 'En anden har gemt ændringer, mens du rettede. Gemmer du, erstatter dine slides de slides, som I begge har rettet. Noter og tider bliver ikke ændret.', 'Gem mine slides');
      if (!isSure) throw new ApiError(409, 'Changed', 'Dine ændringer er ikke gemt.');
      await merge();
      await sendSlides();
    }
  }

  /** Henter den andens udgave. Slides, den anden har tilføjet, kommer med, og slettede slides, som stadig er her, bliver nye. */
  async function merge() {
    const known = new Map([...ids].map(([k, id]) => [id, k]));
    await reload();
    const onServer = new Set(course.slides.map(x => x.id));
    for (const [k, id] of ids) if (!onServer.has(id)) ids.delete(k);
    let before = null;
    for (const slide of course.slides) {
      if (known.has(slide.id)) {
        if (indexOf(known.get(slide.id)) >= 0) before = known.get(slide.id);
        continue;
      }
      const added = fromCourse(slide);
      slides.splice(before === null ? 0 : indexOf(before) + 1, 0, added);
      ids.set(added.key, slide.id);
      savedHtml.set(added.key, null);
      before = added.key;
    }
    drawThumbs();
    record();
  }

  const sourceOf = fragment => { const box = el('div'); box.append(document.importNode(fragment, true)); return box.innerHTML; };

  async function close() {
    if (busy) return;
    canvas.stopEdit();
    if (isDirty()) {
      const answer = await ask({
        title: 'Vil du gemme dine ændringer?', text: 'Slides er ændret, men ikke gemt.',
        choices: [{ value: 'drop', label: 'Kassér', kind: 'danger' }, { value: 'save', label: 'Gem', kind: 'primary' }],
      });
      if (!answer || (answer.choice === 'save' && !await save())) return;
    }
    const slide = ids.get(key);
    clearTimeout(thumbTimer);
    $('editor').close();
    // Frigiver billeder og video, som ellers bliver ved med at fylde.
    $('eCanvas').replaceChildren();
    $('eThumbs').replaceChildren();
    thumbs = new Map();
    history = [];
    onClosed(slide);
  }

  // Taster

  function onKey(e) {
    if (e.key === 'Escape') e.preventDefault(); // Dialogen må ikke lukke uden at spørge
    if (busy || e.isComposing) return;
    const letter = (e.ctrlKey || e.metaKey) && !e.altKey ? e.key.toLowerCase() : '';
    if (letter === 's') {
      e.preventDefault();
      if (isField(e.target)) e.target.blur();
      save();
      return;
    }
    if (isField(e.target)) {
      if (e.key === 'Enter' && !e.target.matches('select')) { e.preventDefault(); e.target.blur(); if (!canvas.editing) $('eStage').focus({ preventScroll: true }); }
      return;
    }
    if (letter === 'z' || letter === 'y') {
      e.preventDefault();
      travel(letter === 'y' || e.shiftKey ? 1 : -1);
      return;
    }
    const command = { b: 'bold', i: 'italic', u: 'underline' }[letter];
    if (command) {
      e.preventDefault();
      if (textFrames().length && !document.querySelector(`[data-toggle=${command}]`).disabled) format(x => text.toggle(x, command));
      return;
    }
    if (!$('eStage').contains(e.target) && !(e.key === 'Escape')) return;
    if (canvas.onKey(e)) {
      e.preventDefault();
      return;
    }
    if (!canvas.editing && (e.key === 'PageDown' || e.key === 'PageUp')) {
      e.preventDefault();
      go(slides[indexOf(key) + (e.key === 'PageDown' ? 1 : -1)]?.key);
    }
  }

  const editor = $('editor');
  const onButtons = (name, action) => {
    for (const button of editor.querySelectorAll(`[data-${name}]`)) button.addEventListener('click', () => action(button.dataset[name]));
  };
  // Knapperne må ikke tage markeringen i teksten.
  for (const bar of editor.querySelectorAll('.e-bar')) {
    bar.addEventListener('mousedown', e => { if (e.target.closest('button')) e.preventDefault(); });
  }
  onButtons('insert', name => { if (canvas.isReady) inserts[name](); });
  onButtons('toggle', name => format(x => text.toggle(x, name)));
  onButtons('align', name => format(x => text.setAlign(x, name)));
  onButtons('list', name => format(x => text.toggleList(x, name)));
  onButtons('frame', name => frameActions[name]());
  onButtons('slide', name => slideActions[name]());
  onButtons('table', name => canvas.apply(x => {
    const cell = text.describe(x)?.cell;
    if (cell) text.placeCaret(text.changeTable(cell, name));
  }));
  $('eStyle').addEventListener('change', () => format(x => text.setStyle(x, $('eStyle').value)));
  $('eColor').addEventListener('change', () => format(x => text.setColor(x, $('eColor').value)));
  $('eSize').addEventListener('change', setSize);
  $('eBox').addEventListener('change', () => setBox($('eBox').value));
  $('eValign').addEventListener('change', () => setValign($('eValign').value));
  $('eAlt').addEventListener('input', () => canvas.apply(x => { x.firstElementChild.alt = $('eAlt').value; }, canvas.selected, 'alt'));
  $('eReplace').addEventListener('click', () => chooseAsset(canvas.selected[0]));
  $('eNew').addEventListener('click', chooseLayout);
  $('eUndo').addEventListener('click', () => travel(-1));
  $('eRedo').addEventListener('click', () => travel(1));
  $('eSave').addEventListener('click', save);
  $('eClose').addEventListener('click', close);
  $('eTitle').addEventListener('input', () => {
    const title = $('eTitle').value.trim();
    if (!title) return;
    current().title = title;
    record('title');
  });
  $('eTitle').addEventListener('blur', () => { $('eTitle').value = current()?.title ?? ''; });
  $('assetsUpload').addEventListener('click', () => $('assetsFile').click());
  $('assetsClose').addEventListener('click', () => $('assets').close());
  editor.addEventListener('keydown', onKey);
  editor.addEventListener('cancel', e => { if (e.target === editor) { e.preventDefault(); close(); } });
  editor.addEventListener('copy', onCopy);
  editor.addEventListener('cut', onCopy);
  editor.addEventListener('paste', onPaste);
  $('eStage').addEventListener('dragover', e => { if (e.dataTransfer.types.includes('Files')) e.preventDefault(); });
  editor.addEventListener('drop', e => {
    if (!e.dataTransfer.files.length) return;
    e.preventDefault(); // Ellers åbner browseren filen i stedet for siden
    if ($('eStage').contains(e.target) && canvas.isReady && !busy) upload([...e.dataTransfer.files], { point: canvas.toPoint(e) });
  });
  addEventListener('beforeunload', e => { if (isDirty()) e.preventDefault(); });

  return { open };
}
