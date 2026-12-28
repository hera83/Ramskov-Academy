// Kursussiden: miniaturer, det aktuelle slide, noter, taster og fuld skærm på én skærm.
import { el, renderSlide } from './deck.js';

const $ = id => document.getElementById(id);
const course = {
  title: $('courseTitle').textContent,
  slides: [...$('slides').children].map(x => ({
    title: x.dataset.title,
    minutes: x.dataset.minutes ? Number(x.dataset.minutes) : null,
    content: x.children[0].content,
    notes: x.children[1].content,
  })),
};
const count = course.slides.length;
let index = 0;
let presenting = false;

/** Noten til et slide med klikbare links. */
export function notes(slide) {
  return slide.notes.textContent.trim() ? document.importNode(slide.notes, true) : 'Ingen noter til dette slide.';
}

/** Ruller kun beholderen og aldrig selve siden. */
export function keepVisible(scroller, item) {
  const box = scroller.getBoundingClientRect();
  const r = item.getBoundingClientRect();
  scroller.scrollTop += r.top < box.top ? r.top - box.top : Math.max(0, r.bottom - box.bottom);
  scroller.scrollLeft += r.left < box.left ? r.left - box.left : Math.max(0, r.right - box.right);
}

const thumbs = course.slides.map((slide, i) => {
  const button = el('button', 'thumb');
  const frame = el('div', 'slide-frame mini');
  const label = el('span', 'thumb-label');
  label.append(el('span', '', String(i + 1).padStart(2, '0')), el('span', '', slide.title));
  button.type = 'button';
  button.append(frame, label);
  button.setAttribute('aria-label', `Slide ${i + 1}: ${slide.title}`);
  button.addEventListener('click', () => show(i));
  $('thumbs').append(button);
  renderSlide(frame, course, i, true);
  return button;
});

function show(i) {
  if (i < 0 || i >= count) return;
  index = i;
  renderSlide($('preview'), course, i);
  $('position').textContent = $('presentPosition').textContent = `${i + 1} / ${count}`;
  $('notesText').replaceChildren(notes(course.slides[i]));
  $('prev').disabled = $('presentPrev').disabled = i === 0;
  $('next').disabled = $('presentNext').disabled = i === count - 1;
  thumbs.forEach((thumb, j) => thumb.setAttribute('aria-current', String(i === j)));
  if (presenting) {
    renderSlide($('presentSlide'), course, i);
  } else {
    keepVisible($('thumbs'), thumbs[i]);
    keepVisible($('thumbs').parentElement, thumbs[i]);
  }
}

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
  if (e.altKey || e.ctrlKey || e.metaKey || !$('themeMenu').hidden || target.matches('input, textarea, select, video')) return;
  const onControl = target.matches('button, summary');
  if (e.key === 'Escape') {
    if (presenting) { e.preventDefault(); endPresentation(); }
    return;
  }

  const next = {
    ArrowRight: index + 1, ArrowDown: index + 1, PageDown: index + 1, ' ': onControl ? undefined : index + 1,
    ArrowLeft: index - 1, ArrowUp: index - 1, PageUp: index - 1, Backspace: index - 1,
    Home: 0, End: count - 1,
  }[e.key];
  if (next === undefined) return;
  e.preventDefault();
  show(next);
}

document.addEventListener('keydown', onKey);
document.addEventListener('fullscreenchange', () => { if (!document.fullscreenElement) endPresentation(); });
$('prev').addEventListener('click', () => show(index - 1));
$('next').addEventListener('click', () => show(index + 1));
$('full').addEventListener('click', startPresentation);
$('presentPrev').addEventListener('click', () => show(index - 1));
$('presentNext').addEventListener('click', () => show(index + 1));
$('presentEnd').addEventListener('click', endPresentation);
$('presentation').addEventListener('pointermove', showToolbar);
$('presentation').addEventListener('click', showToolbar);
$('toggleNotes').addEventListener('click', () => {
  const visible = $('notes').hidden;
  $('notes').hidden = !visible;
  $('toggleNotes').textContent = visible ? 'Skjul noter' : 'Vis noter';
  $('toggleNotes').setAttribute('aria-expanded', String(visible));
});

show(0);
