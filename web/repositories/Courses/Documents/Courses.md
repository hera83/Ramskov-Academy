# Courses (repository)

**Formål:** Kurser med slides, noter og filer. Hvert kursus er selvstændigt og deler intet med andre.
**Brug det når:** opgaven skal vise, gemme eller slette et kursus eller en af dets filer.
**Brug det ikke til:** at læse eller kontrollere en ZIP. Det gør `managers/Courses/`.
**Tabeller/filer:** `Courses`, `CourseSlides`, `CourseFiles` + filer i `app_files/Courses/`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle kurser uden slides og noter, sorteret efter ID. |
| `GetBySlugAsync(string slug)` | Ét kursus med alle slides og filer, eller `null`. |
| `GetFileAsync(Guid fileId)` | Én fils metadata, eller `null`. |
| `GetAbsolutePath(CourseFileDto file)` | Filens sti på disken. |
| `OpenRead(CourseFileDto file)` | Åbner filen. |
| `CreateAsync(SaveCourseDto dto)` | Opretter et kursus. `false`, hvis ID'et findes. |
| `ReplaceAsync(SaveCourseDto dto)` | Erstatter alt i et kursus. `false`, hvis det ikke findes. |
| `DeleteAsync(string slug)` | Sletter kurset og dets filer. `false`, hvis det ikke findes. |
| `DeleteOrphanFilesAsync()` | Fjerner filer uden række, som er over en time gamle. |

## Faldgruber
- Slidernes HTML er den oprindelige fra kurset og må aldrig vises uden om `SlideRenderer`.
- En fil får et nyt id, når kurset erstattes. Derfor kan browseren gemme den længe.
- Stierne kontrolleres ikke her. Kalderen skal bruge `CourseFormat.IsValidPath`.
