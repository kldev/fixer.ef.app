# Showcase

Cała aplikacja jedną komendą, bez `.env`. Działa w tle:

```bash
cd showcase
./start.sh            # zbuduj i uruchom (albo zaktualizuj), poczekaj na gotowość, wypisz adres logowania
./start.sh -stop      # zatrzymaj; baza zostaje na następny start
./start.sh -clean     # zatrzymaj i usuń bazę oraz zbudowane obrazy (następny start zasieje dane od nowa)
```

Bez skryptu: `docker compose up --build` (na pierwszym planie).

Kolejność: `postgres` → `migrate` (Liquibase, `db/`) → `seed` (dane słownikowe + demo) → `api` (API + klient Angular).
PostgreSQL nie ma portu na hoście — dostępne jest tylko API:

- aplikacja: http://localhost:25080
- dokumentacja API: http://localhost:25080/docs

Na stronie logowania są przyciski „zaloguj jako” dla każdej roli (bez hasła, `DemoSignIn__Enabled`). Konta demo
z hasłem `fixer777`: `admin`, `victoria@cme.com`, `anna@cme.com`, `daniel@cme.com`. 160 firm, każda z 1–10
budynkami, personelem i mieszkańcami; 5000 zgłoszeń we wszystkich statusach (1000 w Acme).

Zmienne opcjonalne: `SHOWCASE_PORT` (domyślnie `25080`), `SHOWCASE_REQUESTS` (domyślnie `5000`), `JWT_KEY`
(domyślnie klucz tylko do pokazu).

Logi: `docker compose logs -f api`.
