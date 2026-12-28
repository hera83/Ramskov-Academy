// Kursussiden: miniaturer, det aktuelle slide, taster og fuld skærm på én skærm.
// Noter og tid ligger i notes.js og underviservisningen med to skærme i presenter.js.
import { request } from './api.js';
import { el, keepVisible, renderSlide } from './deck.js';
import { setIcon } from './icons.js';
import './materials.js';
import { createNotes } from './notes.js';
import { createPresenter } from './presenter.js';

const $ = id => document.getElementById(id);
const course = { title: '', duration: 0, version: '', slides: [] };
let thumbs = [];
let index = 0;
let presenting = false;

/** Læser kurset fra siden eller fra en ny udgave af den. */
function read(page) {
  const data = page.getElementById('slides');
  course.title = page.getElementById('courseTitle').textContent;
  course.duration = Number(data.dataset.duration);
  course.version = data.dataset.version;
  course.slides = [...data.children].map(x => ({
    id: x.dataset.id,
    title: x.dataset.title,
    minutes: x.dataset.minutes ? Number(x.dataset.minutes) : null,
    content: x.children[0].content,
    notes: x.children[1].content,
  }));
}

function drawThumbs() {
  thumbs = course.slides.map((slide, i) => {
    const button = el('button', 'thumb');
    const frame = el('div', 'slide-frame mini');
    const label = el('span', 'thumb-label');
    label.append(el('span', '', String(i + 1).padStart(2, '0')), el('span', '', slide.title));
    button.type = 'button';
    button.append(frame, label);
    button.setAttribute('aria-label', `Slide ${i + 1}: ${slide.title}`);
    button.addEventListener('click', () => go(i));
    return button;
  });
  $('thumbs').replaceChildren(...thumbs);
  thumbs.forEach((thumb, i) => renderSlide(thumb.firstChild, course, i, true));
  $('slideCount').textContent = thumbs.length;
  $('courseCount').textContent = `${thumbs.length} ${thumbs.length === 1 ? 'slide' : 'slides'}`;
}

/** Henter kurset igen, når noget på det er ændret, uden at genindlæse siden. */
async function reload() {
  const slide = course.slides[index]?.id;
  read(new DOMParser().parseFromString(await request(location.pathname, null, 'text'), 'text/html'));
  drawThumbs();
  const same = course.slides.findIndex(x => x.id === slide);
  show(same < 0 ? Math.min(index, course.slides.length - 1) : same);
}

function show(i) {
  const count = course.slides.length;
  if (i < 0 || i >= count) return;
  if (i !== index) noteView.clearStatus();
  index = i;
  renderSlide($('preview'), course, i);
  $('position').textContent = $('presentPosition').textContent = `${i + 1} / ${count}`;
  noteView.show(course.slides[i]);
  $('prev').disabled = $('presentPrev').disabled = i === 0;
  $('next').disabled = $('presentNext').disabled = i === count - 1;
  thumbs.forEach((thumb, j) => thumb.setAttribute('aria-current', String(i === j)));
  if (presenting) {
    renderSlide($('presentSlide'), course, i);
  } else {
    keepVisible($('thumbs'), thumbs[i]);
    keepVisible($('thumbs').parentElement, thumbs[i]);
  }
  presenter.show(i);
}

/** Skifter slide, men spørger først, hvis noten er rettet uden at være gemt. */
function go(i) {
  if (!noteView.isDirty) show(i);
  else if (i !== index) noteView.mayLeave().then(may => { if (may) show(i); });
}

const whenSaved = action => async () => { if (await noteView.mayLeave()) { show(index); action(); } };

// Fuld skærm
let toolbarTimer;
function showToolbar() {
  $('presentToolbar').classList.add('visible');
  clearTimeout(toolbarTimer);
  toolbarTimer = setTimeout(() => $('presentToolbar').classList.remove('visible'), 2200);
}

async function startPresentation() {
  presenting = true;
  $('presentation').hidden = false;
  $('presentation').focus();
  document.body.style.overflow = 'hidden';
  show(index);
  showToolbar();
  try {
    await $('presentation').requestFullscreen();
  } catch { /* Uden fuld skærm dækker præsentationen stadig hele vinduet. */ }
}

function endPresentation() {
  if (!presenting) return;
  presenting = false;
  clearTimeout(toolbarTimer);
  $('presentation').hidden = true;
  $('presentSlide').replaceChildren();
  document.body.style.overflow = '';
  if (document.fullscreenElement) document.exitFullscreen().catch(() => {});
  show(index);
  $('full').focus({ preventScroll: true });
}

function onKey(e) {
  const target = e.target;
  // Tasterne hører til den åbne dialog, men slidevinduet på den anden skærm kan stadig skifte slide.
  if (target.ownerDocument === document && document.querySelector('dialog[open]')) return;
  if (e.altKey || e.ctrlKey || e.metaKey || !$('themeMenu').hidden || target.matches('input, textarea, select, video')) return;
  if (presenter.onKey(e)) return;
  const onControl = target.matches('button, summary');
  if (e.key === 'Escape') {
    if (presenting) { e.preventDefault(); endPresentation(); }
    return;
  }

  const next = {
    ArrowRight: index + 1, ArrowDown: index + 1, PageDown: index + 1, ' ': onControl ? undefined : index + 1,
    ArrowLeft: index - 1, ArrowUp: index - 1, PageUp: index - 1, Backspace: index - 1,
    Home: 0, End: course.slides.length - 1,
  }[e.key];
  if (next === undefined) return;
  e.preventDefault();
  go(next);
}

read(document);
const noteView = createNotes(course, reload);
const presenter = createPresenter(course, show, onKey);
$('start').addEventListener('click', () => { if (noteView.isDirty) whenSaved(presenter.open)(); else presenter.open(); });
document.addEventListener('keydown', onKey);
document.addEventListener('fullscreenchange', () => { if (!document.fullscreenElement) endPresentation(); });
$('prev').addEventListener('click', () => go(index - 1));
$('next').addEventListener('click', () => go(index + 1));
$('full').addEventListener('click', () => { if (noteView.isDirty) whenSaved(startPresentation)(); else startPresentation(); });
$('presentPrev').addEventListener('click', () => show(index - 1));
$('presentNext').addEventListener('click', () => show(index + 1));
$('presentEnd').addEventListener('click', endPresentation);
$('presentation').addEventListener('pointermove', showToolbar);
$('presentation').addEventListener('click', showToolbar);
$('toggleNotes').addEventListener('click', () => {
  const visible = $('notes').hidden;
  $('notes').hidden = !visible;
  setIcon($('toggleNotes'), visible ? 'notes-off' : 'notes', visible ? 'Skjul noter' : 'Vis noter');
  $('toggleNotes').setAttribute('aria-expanded', String(visible));
});
// Editoren fylder en del og hentes først, når den bliver brugt.
let editor;
$('openEditor')?.addEventListener('click', whenSaved(async () => {
  editor ??= (await import('./editor.js')).createEditor(course, reload);
  const last = await editor.open(index);
  const same = course.slides.findIndex(x => x.id === last);
  show(same < 0 ? Math.min(index, course.slides.length - 1) : same);
}));
// En note, der er ved at blive rettet, må ikke forsvinde. Så hentes kurset, når den er gemt.
document.addEventListener('course-changed', () => { if (!noteView.isDirty) reload().catch(() => {}); });

drawThumbs();
show(0);
// Knappen Rediger i Kursusadministration åbner editoren med det samme.
if (location.hash === '#rediger') {
  history.replaceState(null, '', location.pathname);
  $('openEditor')?.click();
}
