// Formularer med data-confirm spørger, før de sendes. Med data-confirm-title spørger appens egen popup og ellers browseren.
import { confirmed } from './dialogs.js';

document.addEventListener('submit', async e => {
  const form = e.target;
  const { confirm, confirmTitle, confirmLabel } = e.submitter?.dataset.confirm ? e.submitter.dataset : form.dataset;
  if (!confirm) return;
  if (!confirmTitle) {
    if (!window.confirm(confirm)) e.preventDefault();
    return;
  }
  e.preventDefault();
  // submit() udløser ikke hændelsen igen, så der spørges kun én gang.
  if (await confirmed(confirmTitle, confirm, confirmLabel, 'danger')) form.submit();
});
