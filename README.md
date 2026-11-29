# MyCRM

MyCRM to próba skopiowania popularnego systemu CRM, oparta na ASP.NET Core MVC i .NET 10. Konta użytkowników obsługuje ASP.NET Core Identity, a dane kont są przechowywane w SQL Server za pośrednictwem Entity Framework Core.

## Aktualne funkcje

- Rejestracja, logowanie adresem e-mail i wylogowanie. Aplikacja obsługuje też wysyłanie i ponawianie wysyłki linku potwierdzającego adres e-mail.
- Przestrzeń robocza oraz widok analityczny z przykładowymi raportami i pulpitami.
- Widoki list leadów, kontaktów, firm, szans sprzedaży, produktów, cenników, wydarzeń, zgłoszeń i kampanii. Listy są obecnie puste, a migracje bazy danych obejmują konta użytkowników i role.

## Uruchomienie lokalne

Potrzebujesz .NET SDK 10 i działającej instancji SQL Server. Domyślna konfiguracja używa SQL Server Express LocalDB z uwierzytelnianiem Windows. Polecenia wykonuj w katalogu głównym projektu, obok `MyCRM.slnx`.

### 1. Skonfiguruj połączenie z bazą

Jeśli korzystasz z domyślnej instancji LocalDB, użyj ustawienia z `MyCRM/appsettings.json`. Dla innej instancji ustaw `ConnectionStrings:Default` w lokalnych sekretach projektu. Poniższy przykład używa logowania SQL Server. Zastąp wartości `HOST`, `LOGIN` i `HASLO` danymi swojej instancji.

```sh
dotnet user-secrets set --project MyCRM/MyCRM.csproj "ConnectionStrings:Default" "Server=HOST;Database=MyCRM;User ID=LOGIN;Password=HASLO;TrustServerCertificate=True"
```

### 2. Zastosuj migracje

Jeśli nie masz narzędzia `dotnet-ef`, zainstaluj wersję zgodną z zależnościami projektu.

```sh
dotnet tool install --global dotnet-ef --version 10.0.10
```

Przywróć pakiety i zastosuj istniejące migracje.

```sh
dotnet restore MyCRM.slnx
dotnet ef database update --project MyCRM/MyCRM.csproj -- --environment Development
```

### 3. Uruchom aplikację

```sh
dotnet dev-certs https --trust
dotnet run --project MyCRM/MyCRM.csproj --launch-profile https
```

Otwórz [https://localhost:7107](https://localhost:7107). Formularze rejestracji i logowania są dostępne pod `/Account/Register` i `/Account/Login`.

### Opcjonalna konfiguracja wysyłki e-maili

Do rejestracji i logowania wystarczy działająca baza danych, ponieważ potwierdzenie adresu e-mail jest opcjonalne. Aby wysyłać linki potwierdzające, ustaw hasło SMTP w lokalnych sekretach projektu.

```sh
dotnet user-secrets set --project MyCRM/MyCRM.csproj "Email:Password" "HASLO_SMTP"
```

## Licencja

Projekt jest udostępniany na licencji MIT.
