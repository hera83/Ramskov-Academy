// Uret i underviservisningen: planlagt og brugt tid pr. slide, pauser og tidsbalance.
// Modulet ved intet om siden. Alle tider er i millisekunder.
const sum = values => values.reduce((a, b) => a + b, 0);

/** 1:05, −0:30 eller +2:00. Der rundes op til hele sekunder. */
export function timeText(ms, sign = false) {
  const total = Math.ceil(ms / 1000);
  const seconds = Math.abs(total);
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor(seconds / 60) % 60;
  const two = n => String(n).padStart(2, '0');
  const prefix = total < 0 ? '−' : sign && total > 0 ? '+' : '';
  return `${prefix}${hours ? `${hours}:${two(minutes)}` : minutes}:${two(seconds % 60)}`;
}

export class CourseClock {
  /**
   * @param {(number|null)[]} minutes Planlagte minutter pr. slide, eller null, når noten ikke har en tid.
   * @param {number} durationMinutes Kursets samlede varighed.
   */
  constructor(minutes, durationMinutes, now = Date.now) {
    // Slides uden tid deler resten af kurset. Har alle slides en tid, er resten planlagt pause.
    const missing = minutes.filter(x => x === null).length;
    const rest = Math.max(0, durationMinutes - sum(minutes.map(x => x ?? 0)));
    this.planned = minutes.map(x => (x ?? rest / missing) * 60000);
    this.breakPlan = missing ? 0 : rest * 60000;
    this.now = now;
    this.index = 0;
    this.last = now();
    this.reset();
  }

  reset() {
    this.started = false;
    this.paused = false;
    this.used = this.planned.map(() => 0);
    this.breakUsed = 0;
  }

  /** Lægger tiden siden sidst til det aktuelle slide eller til pausen. */
  tick() {
    const now = this.now();
    const passed = Math.max(0, now - this.last);
    this.last = now;
    if (!this.started) return;
    if (this.paused) this.breakUsed += passed;
    else this.used[this.index] += passed;
  }

  /** Starter eller fortsætter. Startes uret midt i kurset, regnes de tidligere slides som holdt til tiden. */
  run() {
    this.tick();
    if (!this.started) for (let i = 0; i < this.index; i++) this.used[i] = this.planned[i];
    this.started = true;
    this.paused = false;
  }

  /** Start, pause eller fortsæt. */
  toggle() {
    if (!this.started || this.paused) {
      this.run();
    } else {
      this.tick();
      this.paused = true;
    }
  }

  /** Skifter slide. Næste slide starter uret, og ethvert skift afslutter en pause. */
  goTo(index) {
    this.tick();
    if (this.started ? index !== this.index : index === this.index + 1) this.run();
    this.index = index;
  }

  /** Overskredet tid tæller med det samme. Sparet tid tæller først, når slidet er passeret. */
  balanceOf(i) {
    if (!this.started) return 0;
    const saved = this.planned[i] - this.used[i];
    return i < this.index ? saved : Math.min(0, saved);
  }

  get balance() {
    return sum(this.planned.map((_, i) => this.balanceOf(i))) + Math.min(0, this.breakPlan - this.breakUsed);
  }

  /** Resten af de planlagte tider og den ubrugte pause. */
  get remaining() {
    return sum(this.planned.map((x, i) => i < this.index ? 0 : Math.max(0, x - this.used[i]))) + Math.max(0, this.breakPlan - this.breakUsed);
  }

  /** Alt, der vises i underviservisningen lige nu. */
  view() {
    this.tick();
    const { started, paused, planned, used, index, breakPlan, breakUsed } = this;
    const left = paused ? breakPlan - breakUsed : planned[index] - used[index];
    const over = Math.ceil(left / 1000) < 0;
    const balance = Math.ceil(this.balance / 1000);
    const clock = ms => new Date(ms).toLocaleTimeString('da-DK', { hour: '2-digit', minute: '2-digit' });
    return {
      slideLabel: paused ? (over ? 'Pause – overskredet' : 'Pause') : over ? 'Overskredet tid' : 'Tid tilbage på slidet',
      slideTime: timeText(left),
      slidePlan: started ? `Planlagt: ${timeText(paused ? breakPlan : planned[index])}` : 'Uret er ikke startet',
      slideTone: over ? 'bad' : started && left <= Math.min(30000, planned[index] * .25) ? 'warn' : '',
      balance: timeText(this.balance, true),
      balanceLabel: balance < 0 ? 'Bagud – skal hentes ind' : balance > 0 ? 'Foran planen' : 'På planen',
      balanceTone: balance < 0 ? 'bad' : balance > 0 ? 'good' : '',
      now: clock(this.now()),
      finish: clock(this.now() + this.remaining),
      elapsed: `${timeText(sum(used) + breakUsed)} af ${timeText(sum(planned) + breakPlan)}`,
      pause: `${timeText(breakUsed)} af ${timeText(breakPlan)}`,
      run: !started ? '▶ Start uret' : paused ? '▶ Fortsæt' : '⏸ Pause',
      // Pr. slide: balancen, når slidet er passeret eller overskredet, ellers den planlagte tid
      slides: planned.map((plan, i) => {
        const saved = this.balanceOf(i);
        const seconds = Math.ceil(saved / 1000);
        return seconds && (i < index || seconds < 0)
          ? { text: timeText(saved, true), tone: seconds < 0 ? 'bad' : 'good' }
          : { text: timeText(plan), tone: '' };
      }),
    };
  }
}
