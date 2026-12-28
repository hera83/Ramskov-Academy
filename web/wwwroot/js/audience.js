// Slidevinduet til skærm 2: et tomt vindue, som kursussiden selv tegner slides i.
// Det henter ingen side fra serveren og virker derfor også, hvis forbindelsen forsvinder.
import { el, renderSlide, scale } from './deck.js';

export class Audience {
  #window = null;

  constructor(course, onKey) {
    this.course = course;
    this.onKey = onKey;
    this.index = 0;
  }

  get isOpen() { return !!this.#window && !this.#window.closed; }

  show(index) {
    this.index = index;
    const frame = this.isOpen && this.#window.document.querySelector('.slide-frame');
    if (frame) renderSlide(frame, this.course, index);
  }

  /** Åbner vinduet eller henter det frem. Skal kaldes direkte fra et klik. Returnerer false, hvis browseren blokerer det. */
  open() {
    if (this.isOpen) {
      this.#window.focus();
      return true;
    }

    const w = window.open('', 'ramskov-slides', 'popup,width=1280,height=760');
    if (!w) return false;
    this.#window = w;

    const d = w.document;
    const stage = el('div', 'presentation');
    const hint = el('div', 'audience-hint', 'Træk vinduet til skærm 2, og klik her for fuld skærm');
    d.documentElement.lang = 'da';
    d.documentElement.dataset.theme = document.documentElement.dataset.theme;
    d.title = this.course.title;
    // Reglerne kopieres fra siden, så vinduet også kan åbnes igen uden forbindelse til serveren.
    const styles = new w.CSSStyleSheet();
    styles.replaceSync([...document.styleSheets].flatMap(x => [...x.cssRules]).map(x => x.cssText).join('\n'));
    d.adoptedStyleSheets = [styles];
    stage.append(el('div', 'slide-frame'));
    d.body.replaceChildren(stage, hint);

    d.onkeydown = this.onKey;
    d.onclick = e => {
      if (!d.fullscreenElement && !e.target.closest('video')) d.documentElement.requestFullscreen().catch(() => {});
    };
    w.onresize = () => scale(d.querySelector('.slide-frame'));
    this.show(this.index);
    this.#moveToSecondScreen(w, hint);
    return true;
  }

  close() {
    if (this.isOpen) this.#window.close();
    this.#window = null;
  }

  // En hjælp, hvis browseren tillader det. Den spørger én gang. Ellers trækkes vinduet på plads med musen.
  async #moveToSecondScreen(w, hint) {
    try {
      if (!window.screen.isExtended || !window.getScreenDetails) return;
      const details = await window.getScreenDetails();
      const other = details.screens.find(x => x !== details.currentScreen);
      if (!other || w.closed) return;
      w.moveTo(other.availLeft, other.availTop);
      w.resizeTo(other.availWidth, other.availHeight);
      hint.textContent = 'Klik her for fuld skærm';
    } catch { /* Ingen tilladelse */ }
  }
}
