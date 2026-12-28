// Kursusoversigten: søgning og kategorier. Alle kort er på siden i forvejen.
const search = document.getElementById('search');
if (search) {
  const storageKey = 'ramskov-library';
  const lower = text => text.toLocaleLowerCase('da');
  const filters = [...document.querySelectorAll('.filter')];
  const cards = [...document.querySelectorAll('.course-card')].map(element => ({
    element,
    category: element.dataset.category,
    text: lower(['h2', '.card-body p', '.category'].map(x => element.querySelector(x).textContent).join(' ')),
  }));
  let category = '';

  const update = () => {
    const query = lower(search.value).trim();
    let count = 0;
    for (const card of cards) {
      const visible = (!category || card.category === category) && card.text.includes(query);
      card.element.hidden = !visible;
      if (visible) count++;
    }
    for (const button of filters) button.setAttribute('aria-pressed', String(button.dataset.category === category));
    document.getElementById('results').textContent = `${count} ${count === 1 ? 'kursus' : 'kurser'}`;
    document.getElementById('noMatch').hidden = count > 0;
    try { sessionStorage.setItem(storageKey, JSON.stringify({ query: search.value, category })); } catch { /* valget huskes bare ikke */ }
  };

  search.addEventListener('input', update);
  for (const button of filters) button.addEventListener('click', () => { category = button.dataset.category; update(); });

  // Valget huskes i fanen, så oversigten ser ud som før, når man kommer tilbage fra et kursus.
  const restore = () => {
    try {
      const saved = JSON.parse(sessionStorage.getItem(storageKey)) ?? {};
      search.value = saved.query ?? '';
      category = filters.some(x => x.dataset.category === saved.category) ? saved.category : '';
    } catch { /* start forfra */ }
    update();
  };
  addEventListener('pageshow', restore);
  restore();
}
