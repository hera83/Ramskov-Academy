# Ramskov | Academy

En lukket hjemmeside til undervisere. Et kursus er en ZIP-fil med slides, noter, materialer og øvelser. Academy viser kurset, og underviseren holder det med slides på én skærm og noter, næste slide og ur på en anden.

- **Alle brugere** kan se og holde kurser og hente materialer.
- **Administratorer** kan uploade, erstatte, downloade og slette kurser. De kan også rette slides, noter, tider og dokumenter direkte på siden.
- **Root** kan det hele og styrer desuden brugerne. Root-koden står i konfigurationen.

Repositoriet har ingen kurser. På siden **Kursusadministration** kan du hente en vejledning til kursusformatet, som du kan give til en AI-chat. Slides er HTML, og dokumenterne er Markdown.

Academy er bygget med ASP.NET Core (.NET 10) og gemmer alt i SQLite og på disken. Den kræver ingen andre tjenester.

## Start på egen pc

Du skal bruge [.NET 10 SDK](https://dotnet.microsoft.com/download).

1. Opret filen `web/appsettings.Development.json` med en kode til root på mindst 12 tegn. Filen kommer ikke i git.

   ```json
   { "Users": { "Root": { "Password": "<din kode>" } } }
   ```

2. Kør `dotnet run --project web`.
3. Åbn <http://localhost:5180>, og log ind som `root`.

## Start på en server med Docker

1. Kopiér `.env.example` til `.env`, og skriv root-koden i `Users__Root__Password`.
2. Kør `docker compose up -d --build`. Academy svarer på port 8080.
3. Sæt en proxy med https foran. Uden https kan ingen logge ind.

Proxyen skal bevare `Host`, sætte `X-Forwarded-Proto` og `X-Forwarded-For` og tillade uploads på 500 MB. Port 8080 må kun kunne nås gennem proxyen. Til nginx:

```nginx
location / {
    proxy_pass http://127.0.0.1:8080;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-For $remote_addr;
    client_max_body_size 501m;
}
```

## Indstillinger

De står i `web/appsettings.json` og kan sættes som miljøvariabler eller i `.env`.

| Miljøvariabel | Betydning |
|---|---|
| `Users__Root__UserName` | Root-brugerens navn, som standard `root` |
| `Users__Root__Password` | Root-brugerens kode, mindst 12 tegn. Er den tom, er root slået fra. En ny kode gælder efter en genstart. |
| `ConnectionStrings__Default` | Databasens placering, som standard `app_dbs/app.db` |

## Data og backup

Brugere og kurser ligger i mapperne `app_dbs` og `app_files`, som er volumes i Docker. Gem dem samtidig, mens appen er stoppet. `docker compose down -v` sletter dem.

## Licens

[CC BY-NC 4.0](LICENSE.txt)
