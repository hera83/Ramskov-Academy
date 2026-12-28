// Upload: størrelsen kontrolleres, før noget bliver sendt.
const form = document.getElementById('uploadForm');
const files = document.getElementById('files');
const status = document.getElementById('uploadStatus');

const show = (text, kind) => {
  status.textContent = text;
  status.className = `status ${kind}`;
};

const problem = () => {
  const list = [...files.files];
  const wrong = list.find(x => !/\.zip$/i.test(x.name));
  if (wrong) return `${wrong.name} er ikke en ZIP-fil.`;
  const size = list.reduce((sum, x) => sum + x.size, 0);
  return size > Number(form.dataset.maxBytes)
    ? `Filerne fylder ${Math.ceil(size / 1024 / 1024)} MB. Grænsen er ${form.dataset.maxSize} pr. upload. Del dem i flere uploads.`
    : '';
};

files.addEventListener('change', () => {
  const text = problem();
  if (text) show(text, 'error');
  else status.className = 'status hidden';
});
form.addEventListener('submit', e => {
  const text = problem();
  if (text) {
    e.preventDefault();
    show(text, 'error');
    return;
  }
  show('Uploader og kontrollerer. Det kan tage et øjeblik …', '');
  form.querySelector('button').disabled = true;
});
// Siden kan komme tilbage fra browserens hukommelse med knappen slået fra.
addEventListener('pageshow', () => { form.querySelector('button').disabled = false; });

// Valg af kurser til download
const all = document.getElementById('selectAll');
if (all) {
  const boxes = [...document.querySelectorAll('input[name=courses]')];
  const button = document.getElementById('downloadSelected');
  const update = () => {
    const count = boxes.filter(x => x.checked).length;
    button.disabled = count === 0;
    all.checked = count === boxes.length;
    all.indeterminate = count > 0 && count < boxes.length;
  };
  all.classList.remove('hidden');
  all.addEventListener('change', () => { boxes.forEach(x => { x.checked = all.checked; }); update(); });
  boxes.forEach(x => x.addEventListener('change', update));
  addEventListener('pageshow', update);
  update();
}
