# MitCall — plugin Dalamud do FRU

MitCall to plugin Dalamud, który wyświetla zalecenie użycia defensywy podczas odpowiedniej mechaniki w **Futures Rewritten (Ultimate)**. Obsługuje joby wszystkich ról. Plan bazuje na wskazanym arkuszu **FRU Mit but Good** i obejmuje jego zakładki faz, sześć kombinacji tanków oraz zakładki healerów. Zrzut źródła jest w `timelines/fru-fmbg-source.json`.

## Jak działa

- Plugin rozpoznaje FRU po duty/zonie i obserwuje rozpoczęcia castów przeciwników przez API Dalamud.
- Nazwa castu dobiera mechanikę z arkusza. Overlay pokazuje fazę, mechanikę, slot drużynowy, rekomendację i historię ostatnich alertów.
- „Party Mit” jest rozwijane do defensywy odpowiedniej dla joba. Dla tanków dostępne są dodatkowe przydziały zależne od składu tanków i pozycji MT/OT; dla healerów uwzględniane są indywidualne zakładki.
- Arkusz zawiera również zakładki Double Caster & More, Double Shield, changelog i Credits; stanowią one część kopii źródłowej, ale nie są osobnymi profilami przydziałów w overlayu.

Alert pojawia się przy rozpoczęciu rozpoznanego castu, więc z wyprzedzeniem równym czasowi rzucania. Czas widoczny przy mechanice pochodzi z arkusza i jest tylko etykietą planu — nie służy jako licznik od pulla. Dla poprawnych przydziałów wybierz w ustawieniach slot drużynowy. Tanki ustawiają też skład drugiego tanka; `Tank 1` oznacza MT, `Tank 2` oznacza OT. `Auto` wybiera slot na podstawie joba, ale nie rozróżnia dwóch tanków ani healerów tego samego joba.

## Użycie w grze

1. W Dalamud otwórz **Settings → Experimental → Custom Plugin Repositories** i dodaj repozytorium: `https://raw.githubusercontent.com/alexy1223/Mitcall/main/pluginmaster.json`.
2. W zakładce **Available Plugins** zainstaluj MitCall.
3. W FRU otwórz overlay komendą `/mitcall` albo z menu pluginów.
4. Otwórz ustawienia przez `/mitcall cfg`, ustaw slot, a jeśli grasz tankiem — również job co-tanka.
5. `/mitcall reset` czyści historię i stan sekwencji bieżącego pulla.

## Budowanie

Wymagany .NET SDK zgodny z aktualnym SDK Dalamud użytym w projekcie. Z katalogu głównego projektu:

```powershell
dotnet build .\src\MitCall.Plugin\MitCall.Plugin.csproj -c Release
```

Projekt korzysta z `Dalamud.NET.Sdk` i pakuje plugin przez SDK. Wynikowa paczka `latest.zip` zawiera assembly, manifest oraz plik danych planu i jest w `src/MitCall.Plugin/bin/Release/MitCall.Plugin/`.

## Wydawanie aktualizacji

Workflow GitHub Actions buduje plugin i aktualizuje `pluginmaster.json` po wypchnięciu taga w formacie `vX.Y.Z`, np. `v0.1.1`. Upewnij się, że gałąź domyślna repozytorium to `main`, a w ustawieniach Actions dozwolone jest zapisywanie zawartości repo. Po zakończonym workflow klienci otrzymają paczkę z GitHub Releases.

## Zakres i uwagi

Plugin działa jako overlay: nie wysyła komend do gry i nie wykonuje akcji za gracza. Dopasowanie mechanik korzysta z nazw castów klienta EN i może wymagać aktualizacji, gdy zmieni się gra albo arkusz. Nie każdy wpis arkusza jest osobnym castem; rekomendacje z zakładek tanków/healerów są dołączane do rozpoznanej mechaniki. Dane FRU LPDU nie są jeszcze wyliczane jako niezależny harmonogram czasowy.
