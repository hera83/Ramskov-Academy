# Logs (repository)

**Formål:** Søger i appens log.
**Brug det når:** opgaven skal finde eller vise hændelser fra loggen.
**Brug det ikke til:** at skrive i loggen. Det gør Serilog via `ILogger<T>`.
**Tabeller/filer:** `Logs` i `app_dbs/log.db` (kun læsning, ADO.NET)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto search)` | Én side med de nyeste først. Filter på level, tekst og tidsinterval (UTC). Højst 500 pr. side. |

## Faldgruber
- Findes `log.db` ikke, er resultatet tomt.
- Sinken skriver i små portioner, så de nyeste sekunder kan mangle.
