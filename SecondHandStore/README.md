# SecondHandStore

Aplikacja okienkowa do obsługi sklepu z odzieżą używaną. Umożliwia wprowadzanie partii, prowadzenie ewidencji odzieży i akcesoriów, ustawianie tygodniowych przecen oraz sprawdzanie utargu z wybranego okresu.

## Uruchomienie w Windows

1. Rozpakuj całe archiwum. Zainstaluj .NET 8 SDK i Visual Studio 2022 z obsługą aplikacji klasycznych .NET albo użyj terminala.
2. Otwórz plik `SecondHandStore.csproj` i uruchom projekt klawiszem F5. Pierwsze przywrócenie pakietów NuGet wymaga dostępu do internetu.
3. Alternatywnie w katalogu projektu wykonaj poniższe polecenia.

```sh
dotnet restore SecondHandStore.csproj
dotnet run --project SecondHandStore.csproj
```

Projekt używa Windows Forms oraz Microsoft.Data.Sqlite. W macOS i Linux można kompilować projekt oraz uruchamiać testy logiki. Okno aplikacji wymaga Windows.

## Pierwsza sprzedaż

1. W **Dostawach** wybierz **+ Nowa dostawa**, podaj dostawcę i zapisz partię. Wybierz **Pokaż towary z partii**.
2. Dodaj kurtkę za 80,00 zł w liczbie jednej sztuki. Sprawdź numer partii, rozmiar, materiał i sezon. Wypróbuj też dodawanie akcesorium z marką.
3. W **Przecenach** wybierz bieżący dzień, wpisz 25 i zapisz rabat. Stawka obowiązuje w tym dniu tygodnia aż do zmiany. Wartość 0 wyłącza przecenę.
4. Wróć do **Towarów**. Zaznacz kurtkę, kliknij **Sprzedaj** i sprawdź kwotę 60,00 zł przed potwierdzeniem. Po sprzedaży stan wynosi 0. Ponowna sprzedaż tej sztuki jest zablokowana.
5. Otwórz **Sprzedaż i utarg** i kliknij **Dzisiaj**. Przy pustej początkowo bazie raport zawiera jedną transakcję na 60,00 zł. Zmiana stawki nie zmienia kwoty poprzedniej sprzedaży.

Cena jest zaokrąglana do groszy za sztukę, a następnie mnożona przez liczbę sztuk. Jedna transakcja obejmuje jedną pozycję asortymentu. Utarg jest sumą wpływów po rabatach. Program nie liczy zysku ani nie wystawia dokumentów fiskalnych.

## Dane i zgodność ze starszą wersją

Nowy plik bazy powstaje w `%LOCALAPPDATA%/SecondHandStore/secondhand.db`. Jeśli obok uruchamianego programu istnieje już `secondhand.db`, ta baza ma pierwszeństwo. Przed migracją starego schematu program wykonuje kopię `secondhand.db.bak`. Nie nadpisuje istniejącej kopii. Przy zmianie komputera należy zamknąć program i zachować osobną kopię bazy. Stare wpisy bez informacji o stawce zachowują faktyczne kwoty, a pole rabatu otrzymuje wartość 0.

## Testy

W katalogu projektu wykonaj poniższe polecenia.

```sh
dotnet build SecondHandStore.csproj -c Release
dotnet run --project Tests/StoreTests.csproj -c Release
```

Testy konsolowe używają osobnego katalogu tymczasowego oraz stałej daty do obliczania cen. Kod wyjścia 0 oznacza powodzenie. Testy obejmują m.in. CRUD, zapis dwóch typów produktu, plan rabatów, wycofanie nieudanej sprzedaży, zmianę danych w trakcie edycji, raport oraz migrację starszego schematu. Weryfikację interfejsu wykonuje się osobno w Windows według scenariusza pierwszej sprzedaży.

## Struktura

- `Program.cs`, `MainForm.cs` i `UI/` odpowiadają za start aplikacji, okno główne i formularze.
- `Product`, `Clothing`, `Accessory`, `SaleItem` i `Discount` modelują asortyment, sprzedaż i reguły wyceny.
- `Database` tworzy i aktualizuje schemat. Repozytoria wykonują parametryzowane polecenia SQL.
- `SalesRepository.Sell` zapisuje zmianę stanu, transakcję i pozycję w jednej transakcji SQLite.
- `Tests/` zawiera testy niezależne od interfejsu graficznego.

[Repozytorium na GitHubie](https://github.com/bakserchik/SecondHandStore)

## Dokumentacja

W katalogu Dokumentacja znajdują się źródła LaTeX i znak uczelni ze wzoru strony tytułowej WSIiZ. Aby odtworzyć spis treści oraz odwołania, uruchom dwukrotnie w tym katalogu polecenie `xelatex 73108_Dokumentacja.tex`. Do składu użyto czcionki Times New Roman oraz dystrybucji TeX z polskimi wzorcami dzielenia wyrazów i pakietem TikZ.
