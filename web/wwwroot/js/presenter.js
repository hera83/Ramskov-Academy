// Underviservisningen på skærm 1: aktuelt og næste slide, noter, ur og tid pr. slide.
import { Audience } from './audience.js';
import { CourseClock } from './clock.js';
import { el, keepVisible, notes, renderSlide } from './deck.js';
import { setLabel } from './icons.js';

const $ = id => document.getElementById(id);
const notesSizeKey = 'ramskov-notes-size';

/**
 * @param course Kurset med titel, varighed og slides.
 * @param go Skifter slide på hele siden. Siden kalder bagefter show().
 * @param onKey Sidens taster, som også skal virke i slidevinduet.
 */
export function createPresenter(course, go, onKey) {
  const root = $('presenter');
  const audience = new Audience(course, onKey);
  let clock = null;
  let timer;
  let index = 0;

  function openAudience() {
    const opened = audience.open();
    $('pBlocked').hidden = opened;
    update();
  }

  function update() {
    const view = clock.view();
    const text = (id, value) => { if ($(id).textContent !== value) $(id).textContent = value; };
    text('pSlideLabel', view.slideLabel);
    text('pSlideTime', view.slideTime);
    text('pSlidePlan', view.slidePlan);
    $('pSlideBox').className = `p-clock ${view.slideTone}`;
    text('pBalance', view.balance);
    text('pBalanceLabel', view.balanceLabel);
    $('pBalanceBox').className = `p-clock ${view.balanceTone}`;
    text('pNow', view.now);
    text('pFinish', view.finish);
    text('pElapsed', view.elapsed);
    text('pBreak', view.pause);
    const isRunning = clock.started && !clock.paused;
    const [play, pause] = $('pRun').children;
    play.toggleAttribute('hidden', isRunning);
    pause.toggleAttribute('hidden', !isRunning);
    setLabel($('pRun'), `${view.run} (P)`);
    setLabel($('pWindow'), audience.isOpen ? 'Vis slidevindue' : 'Åbn slidevindue');
    $('pWindow').classList.toggle('primary', !audience.isOpen);
    view.slides.forEach((slide, i) => {
      const cell = $('pTimes').children[i].firstChild.lastChild;
      if (cell.textContent !== slide.text) cell.textContent = slide.text;
      cell.className = slide.tone;
    });
  }

  function show(i) {
    if (!clock) return;
    index = i;
    clock.goTo(i);
    const slide = course.slides[i];
    const next = course.slides[i + 1];
    renderSlide($('pCurrent'), course, i, true);
    $('pUpcoming').hidden = !next;
    $('pLast').hidden = !!next;
    if (next) renderSlide($('pUpcoming'), course, i + 1, true);
    $('pCount').textContent = `${i + 1} / ${course.slides.length}`;
    $('pNextTitle').textContent = next ? next.title : '';
    $('pTitle').textContent = slide.title;
    $('pNotes').replaceChildren(notes(slide));
    // Et link må aldrig skifte siden ud, mens præsentationen kører.
    for (const link of $('pNotes').querySelectorAll('a')) link.target = '_blank';
    $('pNotes').scrollTop = 0;
    $('pBack').disabled = i === 0;
    $('pForward').disabled = !next;
    const rows = [...$('pTimes').children];
    rows.forEach((row, j) => row.firstChild.setAttribute('aria-current', String(i === j)));
    keepVisible($('pTimes'), rows[i]);
    audience.show(i);
    update();
  }

  // Alt hentes, når præsentationen åbner, så den kan køre videre uden forbindelse til serveren.
  let loaded = [];
  async function preload() {
    const media = course.slides.flatMap(x => [...x.content.querySelectorAll('img, video')]);
    const urls = [...new Set(media.map(x => x.getAttribute('src')))];
    const isImage = new Set(media.filter(x => x.localName === 'img').map(x => x.getAttribute('src')));
    let done = 0;
    const failed = [];
    const status = () => {
      $('pReady').textContent = failed.length
        ? `${failed.length} af ${urls.length} billeder og videoer kunne ikke hentes.`
        : done < urls.length ? `Henter billeder og video: ${done} af ${urls.length} …` : 'Alt er hentet. Præsentationen virker også uden netforbindelse.';
      $('pReady').classList.toggle('bad', failed.length > 0);
    };
    status();
    loaded = [];
    await Promise.all(urls.map(async url => {
      try {
        if (isImage.has(url)) {
          const image = new Image();
          image.src = url;
          await image.decode();
          loaded.push(image); // Holder billedet i hukommelsen
        } else {
          const response = await fetch(url);
          if (!response.ok) throw new Error(response.statusText);
          await response.blob(); // Browseren gemmer hele filen
        }
        done++;
      } catch {
        failed.push(url);
      }
      status();
    }));
  }

  function open() {
    clock = new CourseClock(course.slides.map(x => x.minutes), course.duration);
    $('pTimes').replaceChildren(...course.slides.map((slide, i) => {
      const row = el('li');
      const button = el('button');
      button.type = 'button';
      button.title = slide.title;
      button.append(el('span', '', String(i + 1).padStart(2, '0')), el('span', 't', slide.title), el('span'));
      button.addEventListener('click', () => go(i));
      row.append(button);
      return row;
    }));
    root.hidden = false;
    document.body.style.overflow = 'hidden';
    openAudience(); // Først, mens browseren stadig regner det for et klik
    go(0);
    preload();
    timer = setInterval(update, 250);
  }

  function close() {
    if (!clock) return;
    clearInterval(timer);
    clock = null;
    loaded = [];
    audience.close();
    root.hidden = true;
    $('pCurrent').replaceChildren();
    $('pUpcoming').replaceChildren();
    document.body.style.overflow = '';
    $('start').focus({ preventScroll: true });
  }

  function toggleClock() {
    clock.toggle();
    update();
  }

  let notesSize = 19;
  function setNotesSize(size) {
    notesSize = Math.min(34, Math.max(14, size));
    $('pNotes').style.fontSize = `${notesSize}px`;
    try { localStorage.setItem(notesSizeKey, notesSize); } catch { /* Størrelsen huskes bare ikke */ }
  }
  try { notesSize = Number(localStorage.getItem(notesSizeKey)) || notesSize; } catch { /* Standardstørrelsen */ }
  setNotesSize(notesSize);

  $('pRun').addEventListener('click', toggleClock);
  $('pWindow').addEventListener('click', openAudience);
  $('pBack').addEventListener('click', () => go(index - 1));
  $('pForward').addEventListener('click', () => go(index + 1));
  $('pSmaller').addEventListener('click', () => setNotesSize(notesSize - 2));
  $('pLarger').addEventListener('click', () => setNotesSize(notesSize + 2));
  $('pReset').addEventListener('click', () => {
    if (!clock.started || confirm('Nulstil tiden? Tidligere slides regnes som holdt til tiden, og uret venter på, at du starter det.')) {
      clock.reset();
      update();
    }
  });
  $('pStop').addEventListener('click', () => {
    if (!clock.started || confirm('Afslut præsentationen? Tidsregnskabet bliver ikke gemt.')) close();
  });
  // En klikket knap må ikke beholde fokus. Ellers trykker mellemrum på den igen i stedet for at skifte slide.
  root.addEventListener('click', e => e.target.closest('button, a')?.blur());
  addEventListener('beforeunload', e => { if (clock?.started) e.preventDefault(); });
  addEventListener('pagehide', () => audience.close());

  return {
    get active() { return clock !== null; },
    open,
    show,
    /** Taster, der kun gælder i underviservisningen. Returnerer true, når tasten er brugt. */
    onKey(e) {
      if (!clock) return false;
      if (e.key.toLowerCase() === 'p') toggleClock();
      else if (e.key !== 'F5') return false; // Startknappen på mange fjernbetjeninger sender F5
      e.preventDefault();
      return true;
    },
  };
}
