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
| `ReadTextAsync(CourseFileDto file)` | Læser et tekstdokument. |
| `UpdateFilesAsync(string slug, UpdateCourseFilesDto dto)` | Tilføjer, erstatter, flytter og sletter filer og retter slidernes henvisninger i én ændring. `false`, hvis kurset eller en fil er væk, eller slides er ændret i mellemtiden (`SlidesVersion`). |
| `UpdateSlidesAsync(string slug, UpdateCourseSlidesDto dto)` | Gemmer alle slides, noter, tider og varigheden i én ændring. Et slide uden id er nyt, og et, der mangler på listen, slettes. Returnerer den nye `SlidesVersion`, eller `null`, hvis kurset er væk eller ændret siden `dto.Version`. |
| `UpdateDetailsAsync(string slug, UpdateCourseDetailsDto dto)` | Gemmer titel, beskrivelse, kategori, varighed og billede i én ændring, evt. med en ny billedfil. `false`, hvis kurset er væk, eller oplysningerne er ændret siden `dto.Version`. |
| `SaveBackupAsync(string name, Func<Stream, CancellationToken, Task> write)` | Gemmer en backup i `app_files/Backups/` og returnerer stien. |
| `DeleteOrphanFilesAsync()` | Fjerner filer uden række, som er over en time gamle. |

## Faldgruber
- `SlidesVersion` skifter, hver gang slides, noter eller tider ændres. `SlidesCorrectedAt` er kun sat, når det er sket på kursussiden, og forsvinder, når kurset erstattes.
- `DetailsVersion` er regnet ud fra titel, beskrivelse, kategori, varighed og billede og er ikke en kolonne. En rettelse af slides ændrer den derfor ikke. `DetailsCorrectedAt` er kun sat, når oplysningerne er rettet på kursusoversigten, og forsvinder, når kurset erstattes. En ny varighed skifter også `SlidesVersion`.
- Et nyt billede sletter ikke det gamle, for et slide kan bruge det.
- Slidernes HTML er den oprindelige fra kurset og må aldrig vises uden om `SlideRenderer`.
- En fil får et nyt id, når kurset erstattes. Derfor kan browseren gemme billeder og video længe. Et dokument, der erstattes eller flyttes med `UpdateFilesAsync`, beholder sit id.
- `CorrectedAt` er kun sat på dokumenter, der er uploadet eller rettet på kursussiden. Den forsvinder, når hele kurset erstattes.
- Stierne kontrolleres ikke her. Kalderen skal bruge `CourseFormat.IsValidPath`.
