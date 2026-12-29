// Popuppen på kursusoversigten, hvor en administrator retter billede, titel, beskrivelse, kategori og længde.
import { request } from './api.js';
import { el } from './deck.js';

const $ = id => document.getElementById(id);
const dialog = $('courseEditor');
const form = $('courseForm');
const previewWidth = 800;

let url = '';
let version = '';
let images = [];
/** Billedet, der bliver gemt: stien til et af kursets egne ('' for intet) eller en ny fil. */
let cover = { path: '', file: null };
/** Skifter, når popuppen åbnes, eller et billede vælges, så et sent svar ikke overskriver det nyeste. */
let turn = 0;

function showError(message = '') {
  $('courseStatus').textContent = message;
  $('courseStatus').classList.toggle('hidden', !message);
  if (message) $('courseStatus').scrollIntoView({ block: 'nearest' });
}

function setBusy(busy) {
  $('courseFields').disabled = busy;
  $('courseSave').disabled = busy;
  dialog.setAttribute('aria-busy', String(busy));
}

function setCover(path, file = null, preview = null) {
  turn++;
  cover = { path, file };
  const image = images.find(x => x.path === path);
  if (!preview && image) {
    preview = el('img');
    preview.src = image.url;
    preview.alt = 'Kursets billede';
  }
  $('coverPreview').replaceChildren(preview ?? el('span', 'cover-none', 'Intet billede. Kortet viser kursets forbogstaver.'));
  $('coverRemove').disabled = !path && !file;
  for (const button of $('coverImages').children) button.setAttribute('aria-pressed', String(!file && button.dataset.path === path));
}

// Sidens Content-Security-Policy tillader ikke blob-adresser i et billede, så en ny fil tegnes på et lærred.
async function draw(file) {
  const bitmap = await createImageBitmap(file);
  const canvas = el('canvas');
  const scale = Math.min(1, previewWidth / bitmap.width);
  canvas.width = Math.max(1, Math.round(bitmap.width * scale));
  canvas.height = Math.max(1, Math.round(bitmap.height * scale));
  canvas.getContext('2d').drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  canvas.setAttribute('role', 'img');
  canvas.setAttribute('aria-label', 'Det nye billede');
  bitmap.close();
  return canvas;
}

async function chooseFile(file) {
  const maxBytes = Number($('coverFile').dataset.maxBytes);
  showError();
  if (file.size > maxBytes) {
    showError(`Billedet må højst fylde ${maxBytes / 1024 / 1024} MB.`);
    return;
  }
  const mine = ++turn;
  try {
    const preview = await draw(file);
    if (mine === turn) setCover('', file, preview);
  } catch {
    if (mine === turn) showError('Billedet kan ikke læses. Brug PNG, JPG, WebP eller GIF.');
  }
}

function showImages(visible) {
  $('coverImages').hidden = !visible;
  $('coverChoose').setAttribute('aria-expanded', String(visible));
}

function fillImages() {
  $('coverImages').replaceChildren(...images.map(({ path, url: source }) => {
    const button = el('button');
    const image = el('img');
    button.type = 'button';
    button.dataset.path = path;
    button.title = path.slice(path.lastIndexOf('/') + 1);
    button.setAttribute('aria-label', button.title);
    image.src = source;
    image.alt = '';
    image.loading = 'lazy';
    button.append(image);
    button.addEventListener('click', () => { showError(); setCover(path); });
    return button;
  }));
  $('coverChoose').disabled = !images.length;
}

async function open(address) {
  url = address;
  images = [];
  form.reset();
  showError();
  showImages(false);
  fillImages();
  setCover('');
  $('coverPreview').replaceChildren();
  $('courseMinutesHint').textContent = '';
  setBusy(true);
  dialog.showModal();
  const mine = turn;
  try {
    const course = await request(url);
    if (mine !== turn || !dialog.open) return;
    version = course.version;
    images = course.images;
    $('courseName').value = course.title;
    $('courseDescription').value = course.description;
    $('courseCategory').value = course.category;
    $('courseMinutes').value = course.durationMinutes;
    $('courseMinutesHint').textContent = `Slides fylder ${course.slideMinutes.toLocaleString('da', { maximumFractionDigits: 1 })} min. tilsammen. Forskellen er kursets pause.`;
    fillImages();
    setCover(course.coverPath ?? '');
    setBusy(false);
    $('courseName').focus();
  } catch (error) {
    // Uden kursets oplysninger er der intet at rette, så felterne bliver ved med at være låst.
    if (mine === turn) showError(error.message);
  }
}

async function save() {
  // Låste felter kommer ikke med i FormData, så den laves først.
  const data = new FormData(form);
  data.set('Version', version);
  if (cover.file) data.set('Cover', cover.file);
  else data.set('CoverPath', cover.path);
  showError();
  setBusy(true);
  try {
    await request(url, data, 'text');
    // Rækkefølge, kategorier og kort kan alle være ændret. Søgning og kategori huskes af library.js.
    location.reload();
  } catch (error) {
    setBusy(false);
    showError(error.message);
  }
}

for (const button of document.querySelectorAll('[data-edit-course]')) button.addEventListener('click', () => open(button.dataset.editCourse));
form.addEventListener('submit', e => { e.preventDefault(); save(); });
$('courseCancel').addEventListener('click', () => dialog.close());
$('coverUpload').addEventListener('click', () => $('coverFile').click());
$('coverChoose').addEventListener('click', () => showImages($('coverImages').hidden));
$('coverRemove').addEventListener('click', () => { showError(); setCover(''); });
$('coverFile').addEventListener('change', () => {
  const [file] = $('coverFile').files;
  if (file) chooseFile(file);
  $('coverFile').value = ''; // Så den samme fil kan vælges igen
});
