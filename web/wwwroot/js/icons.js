// Ikoner fra img/icons.svg til knapper, som JavaScript laver eller skifter.
import { el } from './deck.js';

const svg = 'http://www.w3.org/2000/svg';
const hrefOf = name => `${new URL('../img/icons.svg', import.meta.url).pathname}#${name}`;

function icon(name) {
  const node = document.createElementNS(svg, 'svg');
  const use = document.createElementNS(svg, 'use');
  node.classList.add('icon');
  node.setAttribute('aria-hidden', 'true');
  node.setAttribute('focusable', 'false');
  use.setAttribute('href', hrefOf(name));
  node.append(use);
  return node;
}

/** Navnet på en ikonknap. Det læses op og vises, når musen holdes over knappen. */
export function setLabel(button, label) {
  if (button.title === label) return;
  button.title = label;
  button.setAttribute('aria-label', label);
}

export function setIcon(button, name, label) {
  button.querySelector('use').setAttribute('href', hrefOf(name));
  setLabel(button, label);
}

export function iconButton(name, label, className = '') {
  const button = el('button', `icon-button ${className}`.trim());
  button.type = 'button';
  button.append(icon(name));
  setLabel(button, label);
  return button;
}
