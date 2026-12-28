// Tegner et slide på et lærred på 1280 x 720, som skaleres som helhed. Samme regler og konstanter som i den gamle app.
const width = 1280;
const height = 720;
const minFit = .4;
const fitSteps = 7;

export function el(tag, className, text) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (text !== undefined) element.textContent = text;
  return element;
}

const observer = new ResizeObserver(entries => { for (const entry of entries) scale(entry.target); });

/** Tilpasser lærredet til rammens størrelse. */
export function scale(frame) {
  const deck = frame.firstElementChild;
  if (deck && frame.clientWidth && frame.clientHeight) {
    deck.style.transform = `scale(${Math.min(frame.clientWidth / width, frame.clientHeight / height)})`;
  }
}

// Formindsker for højt indhold, til alt kan ses. Slides, der passer, røres ikke.
// Indholdet bliver bredere, når det bliver mindre, så teksten ombrydes på ny og forbliver så stor som muligt.
function fitSlide(main) {
  const fit = main.firstElementChild;
  const items = [...fit.querySelectorAll('*')];
  const apply = k => {
    fit.style.width = fit.style.height = k === 1 ? '' : `${100 / k}%`;
    fit.style.transform = k === 1 ? '' : `scale(${k})`;
  };
  const fits = () => {
    const box = main.getBoundingClientRect();
    const slack = box.height / main.clientHeight; // Én pixel på lærredet
    return items.every(item => {
      const r = item.getBoundingClientRect();
      return r.bottom <= box.bottom + slack && r.top >= box.top - slack;
    });
  };

  apply(1);
  if (!main.clientHeight || fits()) return;
  let low = minFit;
  let high = 1;
  for (let i = 0; i < fitSteps; i++) {
    const middle = (low + high) / 2;
    apply(middle);
    if (fits()) low = middle;
    else high = middle;
  }
  apply(low);
}

function content(slide, mini) {
  const fragment = document.importNode(slide.content, true);
  for (const video of fragment.querySelectorAll('video')) {
    if (mini) video.replaceWith(el('div', 'asset-missing', 'Video'));
  }
  for (const media of fragment.querySelectorAll('img, video')) {
    media.addEventListener('error', () => {
      const text = media.localName === 'video' ? 'Video kunne ikke afspilles.' : media.alt || 'Billede mangler';
      media.replaceWith(el('div', 'asset-missing', text));
    }, { once: true });
  }
  return fragment;
}

/** Tegner slide nummer index i rammen. mini viser ordet "Video" i stedet for en afspiller. */
export function renderSlide(frame, course, index, mini = false) {
  const slide = course.slides[index];
  const deck = el('div', 'deck');
  const main = el('div', 'deck-main');
  const fit = el('div', 'deck-fit');
  const footer = el('div', 'deck-footer');
  const number = n => String(n).padStart(2, '0');

  fit.append(content(slide, mini));
  main.append(fit);
  // Medier får først deres størrelse, når de er hentet. Hændelserne bobler ikke, så de fanges på vej ned.
  const refit = () => { if (main.isConnected) fitSlide(main); };
  for (const type of ['load', 'loadedmetadata']) fit.addEventListener(type, refit, true);
  fit.addEventListener('error', () => setTimeout(refit), true);

  footer.append(el('span', '', `${number(index + 1)} / ${number(course.slides.length)}`), el('span', '', 'Ramskov'));
  deck.append(el('div', 'deck-header', course.title), main, footer);
  frame.replaceChildren(deck);
  frame.setAttribute('aria-label', slide.title);
  observer.observe(frame);
  scale(frame);
  fitSlide(main);
}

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
