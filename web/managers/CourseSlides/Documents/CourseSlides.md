# CourseSlides (manager)

**Formål:** Rettelser af kursets slides, noter og tider på kursussiden.
**Brug det når:** en administrator ændrer noget ved et slide eller kursets varighed.
**Brug det ikke til:** hele kurser og ZIP-uploads (`managers/Courses/`) eller dokumenter (`managers/CourseMaterials/`).
**Bruger:** `ICourseRepository`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SaveNotesAsync(slug, slideId, notes, version, userId)` | Gemmer noten til ét slide. |
| `SaveMinutesAsync(slug, slideId, minutes, version, userId)` | Gemmer tiden til ét slide. `null` fjerner den. |
| `SaveDurationAsync(slug, durationMinutes, version, userId)` | Gemmer kursets varighed. |
| `SaveAllAsync(slug, slides, version, userId)` | Gemmer alle slides fra editoren i den givne rækkefølge. Et slide uden `Id` er nyt, og et slide, der mangler, bliver slettet. `Html` = `null` betyder uændret. HTML'en bliver renset. Eksisterende slides beholder deres noter og tider. |
| `AddAssetAsync(slug, upload, userId)` | Lægger et billede eller en video i `assets/` og svarer med `AddedAssetDto` (udfald, fil-id og sti). Findes navnet, får filen et nyt. |

Alle andre end `AddAssetAsync` svarer med `ChangedSlidesDto`: udfaldet og slidenes nye udgave.

## Faldgruber
- `AddAssetAsync` giver ikke slidene en ny udgave, for intet slide er ændret.
- `version` er `SlidesVersion` fra det, brugeren ser. Er den ikke den nyeste, er udfaldet `Changed`, og intet gemmes. Næste ændring skal bruge udgaven fra svaret.
- Når en fil flyttes i Materialer, og et slide eller en note henviser til den, får slidene også en ny udgave.
