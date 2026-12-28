// Et dokument, der er for stort, afvises, før det bliver sendt.
const form = document.getElementById('documentForm');
const input = form.querySelector('input[type=file]');
const button = form.querySelector('button');
const max = Number(input.dataset.maxBytes);

input.addEventListener('change', () => {
  const file = input.files[0];
  input.setCustomValidity(file?.size > max ? `Filen fylder ${Math.ceil(file.size / 1024 / 1024)} MB. Et dokument må højst fylde ${max / 1024 / 1024} MB.` : '');
  input.reportValidity();
});
form.addEventListener('submit', () => { button.disabled = true; });
// Siden kan komme tilbage fra browserens hukommelse med knappen slået fra.
addEventListener('pageshow', () => { button.disabled = false; });
