// Tegner et slide på et lærred på 1280 x 720, som skaleres som helhed. Samme regler og konstanter som i den gamle app.
// Et slide består enten af rammer (class="frame") med faste pladser eller af HTML, der fylder lærredet oppefra.
export const width = 1280;
export const height = 720;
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
  if (!items.length) return;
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
  if (main.clientHeight) shrink(apply, fits);
}

// Finder den største skala, hvor indholdet kan være der.
function shrink(apply, fits) {
  if (fits()) return;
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

/**
 * Sætter en ramme på plads ud fra data-x, data-y, data-w og data-h. Indhold, der er for højt, bliver formindsket.
 * data-scale er rammens egen skala: 0.8 viser alt i den på 80 %.
 */
export function placeFrame(frame) {
  const { x, y, w, h, scale: own, valign } = frame.dataset;
  const size = { w: Number(w) || 1, h: Number(h) || 1 };
  const base = Number(own) || 1;
  const apply = k => {
    frame.style.width = `${size.w / (base * k)}px`;
    frame.style.height = `${size.h / (base * k)}px`;
    frame.style.transform = base * k === 1 ? '' : `scale(${base * k})`;
  };
  frame.style.left = `${Number(x) || 0}px`;
  frame.style.top = `${Number(y) || 0}px`;
  apply(1);
  const only = frame.childElementCount === 1 ? frame.firstElementChild.localName : '';
  if (!frame.clientHeight || !frame.hasChildNodes() || only === 'img' || only === 'video') return;

  shrink(apply, () => {
    const box = frame.getBoundingClientRect();
    const pixel = box.height / frame.offsetHeight;
    const { paddingTop, paddingBottom } = getComputedStyle(frame);
    const room = box.height - (parseFloat(paddingTop) + parseFloat(paddingBottom)) * pixel;
    // Midt og bund flytter teksten op over kanten, så dér er det kun højden, der tæller.
    const { top, bottom } = contentBox(frame);
    const used = bottom - (valign ? top : box.top + parseFloat(paddingTop) * pixel);
    return used <= room + pixel;
  });
}

/** Hvor indholdet i en ramme begynder og slutter på skærmen. */
export function contentBox(frame) {
  const rects = [...frame.childNodes].filter(x => x.nodeType === Node.ELEMENT_NODE || x.data?.trim()).map(x => {
    if (x.nodeType === Node.ELEMENT_NODE) return x.getBoundingClientRect();
    const range = document.createRange();
    range.selectNode(x);
    return range.getBoundingClientRect();
  });
  return { top: Math.min(...rects.map(x => x.top)), bottom: Math.max(...rects.map(x => x.bottom)) };
}

/** Alle data-size bliver til en skriftstørrelse. */
export function setSizes(root) {
  for (const item of root.querySelectorAll('[data-size]')) item.style.fontSize = `${Number(item.dataset.size)}px`;
}

/** Teksten, der står i stedet for et medie. Den husker stien, så editoren ikke mister den. */
function missing(media, text) {
  const box = el('div', 'asset-missing', text);
  if (media.dataset.asset) box.dataset.asset = media.dataset.asset;
  return box;
}

function content(slide, mini) {
  const fragment = document.importNode(slide.content, true);
  for (const video of fragment.querySelectorAll('video')) {
    if (mini) video.replaceWith(missing(video, 'Video'));
  }
  for (const media of fragment.querySelectorAll('img, video')) {
    media.addEventListener('error', () => {
      const text = media.localName === 'video' ? 'Video kunne ikke afspilles.' : media.alt || 'Billede mangler';
      media.replaceWith(missing(media, text));
    }, { once: true });
  }
  setSizes(fragment);
  return fragment;
}

/** Tegner slide nummer index i rammen. mini viser ordet "Video" i stedet for en afspiller. */
export function renderSlide(frame, course, index, mini = false) {
  const slide = course.slides[index];
  const deck = el('div', 'deck');
  const main = el('div', 'deck-main');
  const fit = el('div', 'deck-fit');
  const footer = el('div', 'deck-footer');
  const layer = el('div', 'deck-frames');
  const number = n => String(n).padStart(2, '0');

  fit.append(content(slide, mini));
  layer.append(...fit.querySelectorAll(':scope > .frame'));
  main.append(fit);
  // Medier får først deres størrelse, når de er hentet. Hændelserne bobler ikke, så de fanges på vej ned.
  const refit = () => {
    if (!main.isConnected) return;
    fitSlide(main);
    for (const item of layer.children) placeFrame(item);
  };
  for (const part of [fit, layer]) {
    for (const type of ['load', 'loadedmetadata']) part.addEventListener(type, refit, true);
    part.addEventListener('error', () => setTimeout(refit), true);
  }

  footer.append(el('span', '', `${number(index + 1)} / ${number(course.slides.length)}`), el('span', '', 'Ramskov'));
  deck.append(el('div', 'deck-header', course.title), main, footer, layer);
  frame.replaceChildren(deck);
  frame.setAttribute('aria-label', slide.title);
  observer.observe(frame);
  scale(frame);
  refit();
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
