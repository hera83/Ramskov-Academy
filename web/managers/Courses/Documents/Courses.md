# Courses (manager)

**Formål:** Upload, kontrol, godkendelse, download og sletning af kurser og rettelse af deres dokumenter.
**Brug det når:** en ZIP skal læses, eller et kursus skal ind i eller ud af Academy.
**Brug det ikke til:** at vise kurser (`repositories/Courses/`).
**Bruger:** `ICourseRepository`, `ICourseImportRepository`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetOverviewAsync()` | Ventende uploads og alle kurser. |
| `UploadAsync(uploads, userId)` | Deler hver ZIP op i kurser, kontrollerer dem og gemmer dem som ventende. Ét resultat pr. ZIP. |
| `GetPendingAsync(importId)` | Rapporten og, når kurset findes, hvad en erstatning ændrer. `null`, hvis uploaden er væk. |
| `ImportAsync(importId, replaceExisting, userId)` | Opretter eller erstatter. Erstatter aldrig uden `replaceExisting`. |
| `ImportAllNewAsync(userId)` | Importerer alle ventende uden fejl, som ikke findes. Returnerer antallet. |
| `DiscardAsync(importId)` | Kasserer en ventende upload. |
| `DownloadAsync(slugs)` | ZIP med de valgte kurser, eller alle ved `null`. `null`, hvis der ikke er nogen. |
| `DownloadFolderAsync(slug, folder)` | ZIP med en øvelsesmappe og alle dens undermapper. `null`, hvis den ikke findes. |
| `GetDocumentAsync(fileId)` | Et dokument, dets kursus og de slides, der nævner det. `null`, hvis det ikke findes eller er et billede. |
| `AddDocumentAsync(slug, isExercise, upload, userId)` | Kontrollerer og tilføjer et dokument i `materialer/` eller `oevelser/`. Navnet laves om til et gyldigt. |
| `ReplaceDocumentAsync(fileId, upload, userId)` | Kontrollerer og erstatter indholdet. Navnet bliver. |
| `DeleteDocumentAsync(fileId, userId)` | Sletter et dokument, hvis `CourseFormat.CanDelete` tillader det. |
| `DeleteAsync(slug, userId)` | Sletter et kursus. |
| `CleanupAsync()` | Fjerner uploads over 24 timer og filer uden række. |

## Hjælpeklasser
`CoursePackageSplitter` (ZIP → kursusmapper), `CoursePackageParser` (kontrol, fejl og advarsler), `CoursePackageWriter` (kursus → ZIP), `CourseComparer` (forskelle og rettede dokumenter, der går tabt), `CourseDocumentChecker` (er filen hel og af den rigtige type), `CourseLimits` (grænser).

## Faldgruber
- Filerne i en ZIP kan kun læses, mens `ZipArchive` er åben. `SaveCourseDto.Files` skal derfor bruges inden for samme `using`.
- Nye regler skal også stå i `documents/undervisnings-instructions.md`.
