// Formularer med data-confirm spørger, før de sendes.
document.addEventListener('submit', e => {
  const text = e.submitter?.dataset.confirm ?? e.target.dataset.confirm;
  if (text && !window.confirm(text)) e.preventDefault();
});
