# Ramskov | Academy

Ramskov | Academy er en lukket hjemmeside til undervisere. Her ligger kurserne samlet med slides, noter, materialer og øvelser, klar til at blive holdt i et undervisningslokale.

- **Hold kurset med to skærme:** kursisterne ser slides på den ene skærm, mens underviseren har noter, næste slide og ur på den anden.
- **Find materialerne ét sted:** dokumenter og øvelser kan læses, printes og hentes på kursets side.
- **Ret kurset i browseren:** slides, noter, tider og dokumenter kan rettes direkte på siden.
- **Flyt kurser som ZIP-filer:** et kursus kan uploades, downloades og erstattes som én fil.
- **Lav nye kurser med AI:** på siden **Kursusadministration** kan du hente en vejledning til kursusformatet, som du kan give til en AI-chat.

Alt kræver login, og der er tre slags brugere:

| Bruger | Kan |
|---|---|
| Underviser | Se og holde kurser og hente materialer |
| Administrator | Det samme, og uploade, rette, downloade og slette kurser og oprette og styre brugerne |
| Root | Det samme som en administrator. Navn og kode står i konfigurationen |

Academy er bygget med ASP.NET Core (.NET 10) og gemmer alt i SQLite og på disken, så den kræver ingen andre tjenester. Der følger ingen kurser med.

## Installation med Docker

Du skal bruge Git, Docker med Docker Compose og en proxy med https, fx nginx. Uden https virker login ikke.

1. Hent koden:

   ```bash
   git clone https://github.com/hera83/Ramskov-Academy.git
   cd Ramskov-Academy
   ```

2. Opret filen `.env`:

   ```bash
   cp .env.example .env
   ```

3. Åbn `.env`, og skriv en kode til root-brugeren på mindst 12 tegn. Har koden tegn som `$`, `#` eller mellemrum, så sæt den i enkelte anførselstegn.

   ```ini
   Users__Root__UserName=root
   Users__Root__Password='<din kode>'
   ```

4. Byg og start Academy. Den svarer på port 8080, og databasen bliver oprettet automatisk.

   ```bash
   docker compose up -d --build
   ```

5. Sæt proxyen op foran port 8080. Den skal sende de tre headere nedenfor videre og tillade uploads på 500 MB. Til nginx:

   ```nginx
   location / {
       proxy_pass http://127.0.0.1:8080;
       proxy_set_header Host $host;
       proxy_set_header X-Forwarded-Proto $scheme;
       proxy_set_header X-Forwarded-For $remote_addr;
       client_max_body_size 501m;
   }
   ```

   Luk for port 8080 udefra, så den kun kan nås gennem proxyen.

6. Åbn din https-adresse, og log ind med root-brugeren. Opret de andre brugere på siden **Brugere**, og upload kurser på siden **Kursusadministration**.

Starter Academy ikke, så viser `docker compose logs web` hvorfor.

### Opdatér til en ny version

```bash
git pull
docker compose up -d --build
```

Brugere og kurser ligger i Docker-volumes og bliver bevaret. Kør aldrig `docker compose down -v`, for den sletter dem.
