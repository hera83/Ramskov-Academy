# Courses (repository)

**Formål:** Kurser med slides, noter og filer. Hvert kursus er selvstændigt og deler intet med andre.
**Brug det når:** opgaven skal vise, gemme eller slette et kursus eller en af dets filer.
**Brug det ikke til:** at læse eller kontrollere en ZIP. Det gør `managers/Courses/`.
**Tabeller/filer:** `Courses`, `CourseSlides`, `CourseFiles` + filer i `app_files/Courses/`. Backup før en opgradering i `app_files/Backups/`, uden række i databasen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle kurser uden slides og noter, sorteret efter ID. |
| `GetBySlugAsync(string slug)` | Ét kursus med alle slides og filer, eller `null`. |
| `GetFileAsync(Guid fileId)` | Én fils metadata, eller `null`. |
| `GetByFileIdAsync(Guid fileId)` | Kurset, som filen hører til, eller `null`. |
| `GetAbsolutePath(CourseFileDto file)` | Filens sti på disken. |
| `OpenRead(CourseFileDto file)` | Åbner filen. |
| `CreateAsync(SaveCourseDto dto)` | Opretter et kursus. `false`, hvis ID'et findes. |
| `ReplaceAsync(SaveCourseDto dto)` | Erstatter alt i et kursus. `false`, hvis det ikke findes. |
| `DeleteAsync(string slug)` | Sletter kurset og dets filer. `false`, hvis det ikke findes. |
| `AddFileAsync(string slug, SaveCourseFileDto file)` | Tilføjer én fil. `null`, hvis kurset mangler, eller stien findes. |
| `ReplaceFileAsync(Guid fileId, Func<Stream> openRead)` | Nyt indhold i én fil, som beholder id og sti. `null`, hvis den ikke findes. |
| `DeleteFileAsync(Guid fileId)` | Sletter én fil. `false`, hvis den ikke findes. |
| `SaveBackupAsync(string name, Func<Stream, CancellationToken, Task> write)` | Gemmer en backup i `app_files/Backups/` og returnerer stien. |
| `DeleteOrphanFilesAsync()` | Fjerner filer uden række, som er over en time gamle. |

## Faldgruber
- Slidernes HTML er den oprindelige fra kurset og må aldrig vises uden om `SlideRenderer`.
- En fil får et nyt id, når kurset erstattes. Derfor kan browseren gemme billeder og video længe. Et dokument, der erstattes med `ReplaceFileAsync`, beholder sit id.
- `CorrectedAt` er kun sat på dokumenter, der er uploadet på kursussiden. Den forsvinder, når hele kurset erstattes.
- Stierne kontrolleres ikke her. Kalderen skal bruge `CourseFormat.IsValidPath`.
