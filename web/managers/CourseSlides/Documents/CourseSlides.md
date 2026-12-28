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

Alle svarer med `ChangedSlidesDto`: udfaldet og slidenes nye udgave.

## Faldgruber
- `version` er `SlidesVersion` fra det, brugeren ser. Er den ikke den nyeste, er udfaldet `Changed`, og intet gemmes. Næste ændring skal bruge udgaven fra svaret.
- Når en fil flyttes i Materialer, og et slide eller en note henviser til den, får slidene også en ny udgave.
