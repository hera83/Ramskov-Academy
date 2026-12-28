# CourseImports (repository)

**Formål:** Uploadede kurser, der venter på, at en administrator godkender dem.
**Brug det når:** opgaven handler om ventende uploads og deres rapport.
**Brug det ikke til:** kurser, der er importeret (`repositories/Courses/`), eller til at kontrollere et kursus (`managers/Courses/`).
**Tabeller/filer:** `CourseImports` + én ZIP pr. kursus i `app_files/CourseImports/`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle ventende kurser med rapport, sorteret efter kursus-ID. |
| `GetByIdAsync(Guid id)` | Ét ventende kursus, eller `null`. |
| `OpenRead(CourseImportDto import)` | Åbner kursets ZIP. Kun for kurser uden fejl. |
| `CreateAsync(CreateCourseImportDto dto)` | Gemmer et ventende kursus. Et ældre med samme ID forsvinder. |
| `DeleteAsync(Guid id)` | Kasserer et ventende kursus med dets fil. |
| `DeleteOlderThanAsync(DateTime createdBeforeUtc)` | Fjerner gamle uploads og filer uden række. |

## Faldgruber
- Et kursus med fejl har ingen fil (`RelativePath` er `null`).
