# TournamentApi

Proste API do organizowania turniejów pucharowych. Projekt wykorzystuje ASP.NET Core 8, GraphQL i HotChocolate.

## Funkcje
- Rejestracja i logowanie użytkowników.
- Logowanie zwraca token JWT.
- Tworzenie turniejów i dodawanie uczestników.
- Generowanie drabinki pucharowej.
- Pobieranie meczów turnieju oraz meczów zalogowanego użytkownika.
- Rozgrywanie meczów i przekazywanie zwycięzców do kolejnych rund.
- Kończenie turnieju.

## Pakiety
- `HotChocolate.AspNetCore` – GraphQL.
- `Microsoft.AspNetCore.Authentication.JwtBearer` – tokeny JWT.
- `Microsoft.EntityFrameworkCore.Sqlite` – baza SQLite.
- `Microsoft.EntityFrameworkCore.Design` – narzędzia EF Core.

## Uruchomienie
1. Otwórz `TournamentApi.csproj` w Visual Studio.
2. Poczekaj na przywrócenie pakietów NuGet.
3. Uruchom projekt klawiszem F5.
4. Otwórz `/graphql`.

Rejestracja: `POST /register`  
Logowanie: `POST /login`

Do pola `myMatches` wymagany jest token JWT. W GraphQL ustaw nagłówek `Authorization: Bearer TWÓJ_TOKEN`.

Uwaga: w tej wersji liczba uczestników musi wynosić 2, 4, 8, 16 itd., czyli być potęgą liczby 2. Baza SQLite tworzy się automatycznie przy pierwszym uruchomieniu.
