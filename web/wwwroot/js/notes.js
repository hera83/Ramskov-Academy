// Tid og noter til det valgte slide. Administratorer kan rette begge dele, og andre kan se dem.
import { send } from './api.js';
import { notes } from './deck.js';
import { confirmed } from './dialogs.js';

const $ = id => document.getElementById(id);
const number = new Intl.NumberFormat('da-DK', { maximumFractionDigits: 2 });

/**
 * @param course Kurset med slides, varighed og udgave.
 * @param reload Henter kursets slides og noter igen, som de er på serveren.
 */
export function createNotes(course, reload) {
  const changeUrl = $('slides').dataset.change;
  const canEdit = Boolean(changeUrl);
  let slide = null;
  let editing = false;
  let queue = Promise.resolve();

  const isDirty = () => editing && $('notesInput').value !== slide.notes.textContent;

  // Én ændring ad gangen, for hver ændring skal bruge den udgave, den forrige gav.
  function save(action, data) {
    const next = queue.then(async () => {
      const answer = await send(changeUrl.replace('/SaveNotes/', `/${action}/`), { ...data, version: course.version });
      course.version = answer.version;
    });
    queue = next.catch(() => {});
    return next;
  }

  function show(next) {
    slide = next;
    $('notesText').replaceChildren(notes(slide));
    setEditing(false);
    showTime();
  }

  function showTime() {
    if (!canEdit) {
      $('minutesText').textContent = slide.minutes === null ? 'ikke sat' : `${number.format(slide.minutes)} min.`;
      return;
    }

    const sum = course.slides.reduce((total, x) => total + (x.minutes ?? 0), 0);
    $('minutes').value = slide.minutes ?? '';
    $('duration').value = course.duration;
    $('minutesSum').textContent = number.format(sum);
    $('minutesSum').parentElement.classList.toggle('over', sum > course.duration);
    $('courseDuration').textContent = course.duration;
  }

  function timeStatus(text, isError = false) {
    $('timeStatus').textContent = text;
    $('timeStatus').classList.toggle('bad', isError);
  }

  async function saveTime(input, action, name, apply, data) {
    if (!input.validity.valid || (action === 'SaveDuration' && input.value === '')) {
      timeStatus(`Skriv ${action === 'SaveDuration' ? 'et helt tal' : 'et tal'} fra 0 til ${input.max}.`, true);
      return;
    }

    const value = input.value === '' ? null : Number(input.value);
    const undo = apply(value);
    showTime();
    timeStatus('Gemmer …');
    try {
      await save(action, { ...data, [name]: value });
      timeStatus('Tiden er gemt.');
    } catch (error) {
      undo();
      const isStale = error.status === 409;
      // En note, der er ved at blive rettet, må ikke forsvinde.
      const canReload = isStale && !isDirty();
      if (canReload) await reload().catch(() => {});
      showTime();
      timeStatus(!isStale ? error.message : canReload
        ? 'Kurset er ændret et andet sted. Du ser det nu, som det er. Ret tiden igen.'
        : 'Kurset er ændret et andet sted, så tiden er ikke gemt. Kopiér din note, og genindlæs siden.', true);
    }
  }

  function showError(message) {
    $('notesStatus').textContent = message;
    $('notesStatus').classList.toggle('hidden', !message);
  }

  function setEditing(on) {
    editing = on;
    if (!canEdit) return;
    showError('');
    $('notesEdit').hidden = $('notesText').hidden = on;
    $('notesSave').hidden = $('notesCancel').hidden = $('notesInput').hidden = !on;
  }

  const mayLeave = async () => !isDirty() || await confirmed('Kassér ændringerne?', 'Du har rettet i noterne uden at gemme.', 'Kassér', 'danger');

  async function saveNotes() {
    if (!editing || $('notesSave').disabled) return;
    $('notesSave').disabled = true;
    try {
      await save('SaveNotes', { slideId: slide.id, notes: $('notesInput').value });
      editing = false;
      await reload().catch(() => location.reload());
      $('notesEdit').focus({ preventScroll: true });
    } catch (error) {
      showError(error.status === 409 ? 'Kurset er ændret et andet sted, så noten er ikke gemt. Kopiér din tekst, og genindlæs siden.' : error.message);
    } finally {
      $('notesSave').disabled = false;
    }
  }

  if (canEdit) {
    $('minutes').addEventListener('change', () => {
      const target = slide;
      const before = slide.minutes;
      saveTime($('minutes'), 'SaveMinutes', 'minutes', value => { target.minutes = value; return () => { target.minutes = before; }; }, { slideId: slide.id });
    });
    $('duration').addEventListener('change', () => {
      const before = course.duration;
      saveTime($('duration'), 'SaveDuration', 'durationMinutes', value => { course.duration = value; return () => { course.duration = before; }; }, {});
    });
    $('notesEdit').addEventListener('click', () => {
      $('notesInput').value = slide.notes.textContent;
      setEditing(true);
      $('notesInput').focus();
      $('notesInput').setSelectionRange(0, 0);
    });
    $('notesSave').addEventListener('click', saveNotes);
    $('notesCancel').addEventListener('click', async () => { if (await mayLeave()) setEditing(false); });
    $('notesInput').addEventListener('keydown', e => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') { e.preventDefault(); saveNotes(); }
    });
    addEventListener('beforeunload', e => { if (isDirty()) e.preventDefault(); });
  }

  return {
    show,
    get isDirty() { return isDirty(); },
    /** Må siden skifte slide? Spørger, hvis noten er rettet uden at være gemt. */
    mayLeave,
    clearStatus() { if (canEdit) timeStatus(''); },
  };
}
