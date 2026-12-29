# Courses (manager)

**Formål:** Upload, kontrol, godkendelse, download og sletning af hele kurser og rettelse af kursets oplysninger.
**Brug det når:** en ZIP skal læses, eller et kursus skal ind i eller ud af Academy.
**Brug det ikke til:** at vise kurser (`repositories/Courses/`) eller ændre enkelte dokumenter (`managers/CourseMaterials/`).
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
| `DeleteAsync(slug, userId)` | Sletter et kursus. |
| `UpdateDetailsAsync(slug, details, userId)` | Gemmer billede, titel, beskrivelse, kategori og varighed. Billedet er en ny fil (`Cover`), en sti til et af kursets billeder (`CoverPath`) eller intet. Svarer med `EditCourseDetailsResult`. `Changed` betyder, at oplysningerne er rettet siden `Version`. |
| `UpgradeAllAsync()` | Opgraderer alle kurser i et ældre format. Kører ved opstart. Kurset gemmes først som ZIP i `app_files/Backups/`. En fejl logges, og kurset prøves igen ved næste opstart. |
| `CleanupAsync()` | Fjerner uploads over 24 timer og filer uden række. |

## Hjælpeklasser
`CoursePackageSplitter` (ZIP → kursusmapper), `CoursePackageParser` (kontrol, fejl og advarsler), `CourseUpgrader` (format 1 → 2: stier, tid og Word → Markdown), `CoursePackageWriter` (kursus eller filer → ZIP), `CourseComparer` (forskelle og de rettelser fra Academy, der kan gå tabt: `LostDocuments`, `LostSlidesCorrectedAt` og `LostDetailsCorrectedAt`), `CourseDocumentChecker` (er filen hel og af den rigtige type), `CourseLimits` (grænser), `CourseAssetPath` (en ledig sti i `assets/` til et nyt billede eller en video, bruges også af `CourseSlideManager`).

## Faldgruber
- Filerne i en ZIP kan kun læses, mens `ZipArchive` er åben. `SaveCourseDto.Files` skal derfor bruges inden for samme `using`.
- `CourseUpgrader` ændrer det `SaveCourseDto`, den får. Den bruges både af parseren og ved opstart, så et kursus bliver ens på begge måder.
- Word-filer inde i en mappe under `kursister/oevelser/` er arbejdsfiler. De får en Markdown-udgave, men originalen bliver også, fordi en øvelse kan handle om Word.
- Nye regler skal også stå i `documents/undervisnings-instructions.md`. Dens eksempler bliver importeret af `CourseAdminTests` og vist af `.tests/browser/instructions.test.mjs`.
