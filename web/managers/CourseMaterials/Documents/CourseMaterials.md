# CourseMaterials (manager)

**Formål:** Kursets dokumenter som filer og mapper i `kursister/` og `underviser/`: upload, omdøb, flyt, erstat, ret og slet.
**Brug det når:** en bruger ændrer eller henter materialer på kursussiden.
**Brug det ikke til:** hele kurser og ZIP-uploads (`managers/Courses/`) eller visning (`repositories/Courses/`).
**Bruger:** `ICourseRepository`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `DownloadAsync(slug, paths)` | ZIP med de valgte filer og mapper. `null`, hvis noget ikke findes, eller der ingen filer er. |
| `UploadAsync(slug, folder, upload, conflict, userId)` | Ny fil. Word bliver til Markdown. Findes navnet, afgør `conflict`, om der spørges, erstattes eller beholdes begge. |
| `ReplaceAsync(slug, path, upload, userId)` | Nyt indhold. Id og navn bliver. En Word-fil kan erstatte et Markdown-dokument. |
| `SaveTextAsync(fileId, text, version, userId)` | Gemmer et Markdown-dokument. `Changed`, hvis det er rettet siden `version`. |
| `CreateFolderAsync(slug, parent, name, userId)` | Ny tom mappe. |
| `RenameAsync(slug, path, name, userId)` | Nyt navn til en fil eller mappe. Filtypen kan ikke ændres. |
| `MoveAsync(slug, paths, folder, userId)` | Flytter filer og mapper, også mellem Kursister og Underviser. |
| `DeleteAsync(slug, paths, userId)` | Sletter filer og mapper med alt indhold. |

Alle ændringer svarer med `ChangedMaterialDto`: udfaldet og stien, som den er bagefter.

## Faldgruber
- Når en sti ændres, retter manageren henvisningerne på slides, i noter og i de andre dokumenter i samme ændring. Et dokument, hvor kun et link er rettet, tæller ikke som rettet (`CorrectedAt`).
- Et navn, formatet ikke tillader, bliver lavet om: `Øvelse 6.md` → `oevelse-6.md`. Et gyldigt navn bliver, som det er.
- Word-filer i en mappe med arbejdsfiler beholdes ved siden af Markdown-udgaven, ligesom i `CourseUpgrader`.
- Billeder fra et Word-dokument ligger i `assets/dokumenter/` og slettes sammen med det sidste dokument, der bruger dem.
- `kursister` og `underviser` kan ikke selv omdøbes, flyttes eller slettes.
