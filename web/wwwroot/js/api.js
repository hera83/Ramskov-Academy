// Kald til serveren uden at genindlæse siden. Fejl bliver til en besked på dansk, som kan vises direkte.
export class ApiError extends Error {
  constructor(status, code, message) {
    super(message);
    this.status = status;
    /** Udfaldet fra serveren, fx AlreadyExists. */
    this.code = code;
  }
}

const known = {
  400: 'Serveren kunne ikke læse det, der blev sendt. Genindlæs siden, og prøv igen.',
  401: 'Du er logget ud. Log ind i en ny fane, og prøv igen her.',
  403: 'Du har ikke længere adgang til det.',
  404: 'Det findes ikke længere.',
  413: 'Det er for stort til at blive uploadet.',
};

/** Sender data som JSON. */
export const send = (url, data) => request(url, JSON.stringify(data));

/** GET uden data og ellers POST med JSON, FormData eller et objekt, hvor en liste bliver til flere felter med samme navn. */
export async function request(url, data, type = 'json') {
  const headers = { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' };
  const options = { headers };
  if (data) {
    options.method = 'POST';
    options.body = typeof data === 'string' || data instanceof FormData ? data : toForm(data);
    if (typeof data === 'string') headers['Content-Type'] = 'application/json';
    headers.RequestVerificationToken = document.querySelector('input[name=__RequestVerificationToken]').value;
  }

  let response;
  try {
    response = await fetch(url, options);
  } catch {
    throw new ApiError(0, 'Offline', 'Der er ingen forbindelse til serveren. Prøv igen om lidt.');
  }

  if (response.ok && type === 'text') return response.text();
  const isJson = /[/+]json/.test(response.headers.get('Content-Type') ?? '');
  const body = isJson ? await response.json() : null;
  if (response.ok && isJson) return body;
  throw new ApiError(response.status, body?.title ?? '', body?.detail ?? known[response.status] ?? 'Noget gik galt på serveren. Prøv igen om lidt.');
}

function toForm(data) {
  const form = new FormData();
  for (const [name, value] of Object.entries(data)) {
    for (const item of [value].flat()) form.append(name, item);
  }
  return form;
}
