# Sześć nowych ról dla TOU Mira — projekt

Data: 2026-12-02
Status: szkic do akceptacji

## Cel i powód

Dodać do trybu klasycznego sześć ról, które są **ciekawe, dodają nowe decyzje do rozgrywki i różnią się od istniejących**. Obecne ~76 ról skupia się na informacji, ochronie, zabijaniu i głosowaniu. Nowe role celują w obszary dziś prawie nieużywane: **sabotaże, zadania, fałszywe tropy, zakłady na spotkaniu i ryzyko**.

| Rola | Drużyna / kategoria | Nowa oś rozgrywki |
|---|---|---|
| Anarchist (Anarchista) | Neutral Evil | sabotaże jako warunek wygranej |
| Decoy (Przynęta) | Impostor Support | fałszywe zgłoszenia ciał |
| Corruptor (Skaziciel) | Impostor Support | zadania jako pułapka |
| Photographer (Fotograf) | Crewmate Investigative | informacja, którą da się sfałszować przebraniem |
| Russian Roulette (Rosyjska Ruletka) | Neutral Evil | czyste ryzyko, zabójstwo albo samobójstwo |
| Dealer (Krupier) | Neutral Benign | zakłady o głos / życie na spotkaniu |

## Cele

- Każda rola ma działać w zwykłej grze online i we Freeplay (tam, gdzie to możliwe bez innych graczy).
- **Każda rola ma własną grupę opcji**: cooldowny, liczby użyć, przełączniki zachowań. Szansa pojawienia się i liczba ról pochodzą ze standardowych ustawień ról MiraAPI.
- Role trzymają się wzorców projektu: klasa roli (`ITownOfUsRole`, `IWikiDiscoverable`, `IDoomable`), `AbstractRoleOptionGroup<T>`, przyciski `TownOfUsRoleButton<T>`, eventy `[RegisterEvent]`, RPC przez `[MethodRpc]` / `TownOfUsRpc`, teksty w `Resources/Locale/en_US.xml`.
- Wpis w wiki (opis + opcje), kolor w `TownOfUsColors`, poprawna obsługa `[HideFromIl2Cpp]` dla pól zarządzanych.

## Poza zakresem (non-goals)

- Nowa grafika (ikony, banery, sprite'y przycisków, dźwięki). W v1 używamy istniejących zasobów jako placeholderów.
- Tłumaczenia poza `en_US` i `pl_PL` *(decyzja autora projektu: polski, bo to język właściciela; plik `pl_PL.xml` już istnieje, dopisujemy do niego wpisy; reszta języków ma fallback na angielski)*.
- Osiągnięcia (achievements) dla nowych ról.
- Warianty Hide&Seek / Kill Frenzy.
- Balans „na produkcję” — domyślne wartości opcji są punktem startowym do testów.

## Anty-cele (porażka nawet jeśli „działa”)

- Rola, której nie da się wyłączyć ani dostroić opcjami.
- Fałszywe ciało Przynęty psujące inne role (np. Glitch/Mirrorcaster uznające żywego gracza za martwego, Medium/Forensic dostające błędy).
- Rozjechany stan między graczami (np. tylko host widzi, że ktoś ma podwójny głos).
- Wyjątki w logu przy każdym spotkaniu / rundzie.
- Krupier lub Ruletka, które blokują spotkanie albo grę (czekanie w nieskończoność na wybór).

## Podejście (wybrane przez właściciela)

Rozważone:
- **A.** Wspólny projekt, budowa po jednej roli z testem po każdej.
- **B.** Osobny projekt i plan dla każdej roli.
- **C.** Wspólny projekt, wszystkie sześć ról budowane razem, test na końcu. ← **wybrane**

Konsekwencja wyboru C: budujemy wszystkie role w jednym przebiegu, ale **projekt musi się kompilować po dodaniu każdej roli** (to nie test gry, tylko ochrona przed kumulacją błędów). Testy w grze — na końcu, według checklisty z sekcji „Testy”.

Kolejność budowy *(decyzja autora projektu, od najmniej do najbardziej ryzykownej)*: Corruptor → Anarchist → Photographer → Russian Roulette → Dealer → Decoy.

---

## 1. Anarchist (Anarchista) — Neutral Evil

**Idea:** wygrywa, gdy statek spędzi łącznie odpowiednio dużo czasu w sabotażu. Pomaga impostorom tylko pozornie — nagle naprawianie sabotaży ma znaczenie dla wszystkich.

**Mechanika**
- Licznik czasu sabotażu: dolicza czas, gdy aktywny jest dowolny sabotaż krytyczny lub światła/komunikacja (reaktor, O2, heli, światła, comms, mushroom mixup, sabotaż Hex Bomb). Drzwi liczą się tylko przy włączonej opcji.
- Licznik działa tylko, gdy Anarchista żyje i trwa runda (nie podczas spotkania).
- Licznik jest **liczony przez hosta** i synchronizowany RPC (np. co sekundę lub przy zmianie progu), żeby wszyscy mieli ten sam stan.
- Zdolność **„Disrupt”**: Anarchista sam odpala słaby sabotaż (światła lub komunikacja — wg opcji). Nie może odpalić sabotażu krytycznego. Działa jak zwykły sabotaż (`ShipStatus.RpcUpdateSystem`), nie może zostać odpalona, gdy jakiś sabotaż już trwa.
- Wygrana: po osiągnięciu progu — natychmiastowy koniec gry (`WinConditionMet` → `NeutralGameOver`), tak jak Doomsayer z opcją „Ends Game”.
- Postęp widoczny dla Anarchisty (tekst przy nazwie / na HUD, jak `ProgressOnName` Doomsayera).

**Opcje**
| Opcja | Zakres | Domyślnie |
|---|---|---|
| Sabotage Seconds To Win | 30–300 s, krok 10 | 90 |
| Disrupt Cooldown | 10–90 s, krok 5 | 30 |
| Disrupt Uses Per Game | 0–10 (0 = brak zdolności) | 3 |
| Disrupt Sabotage Type | Lights / Comms / Both | Both |
| Doors Count Toward Progress | on/off | off |
| Can Vent | on/off | off |
| Progress Visible To Dead Players | on/off | off |

*Decyzje autora (po recenzji):* przy typie „Both” rodzaj sabotażu jest losowany przy każdym użyciu (jeden przycisk, jeden cooldown). Próg trzeba osiągnąć, gdy Anarchista żyje (licznik i tak stoi po jego śmierci). Osiągnięcie progu zawsze kończy grę.

---

## 2. Decoy (Przynęta) — Impostor Support

**Idea:** podkłada fałszywe ciało wyglądające jak żywy gracz. Kto je zgłosi, zwołuje spotkanie, na którym „zmarły” siedzi przy stole.

**Mechanika** *(dwuetapowo, wzorem Morphlinga — decyzja autora projektu)*
1. **„Sample”**: wskazuje gracza w zasięgu → zapamiętuje jego wygląd (kolor, kapelusz, skórka, nazwa).
2. **„Plant”**: kładzie fałszywe ciało z tym wyglądem w swoim miejscu. Jedno aktywne ciało naraz.
- Fałszywe ciało wygląda dla wszystkich jak prawdziwe ciało tego gracza (synchronizacja RPC).
- **Zgłoszenie**: zwołuje spotkanie jak przy normalnym ciele, z „ofiarą” = żywym graczem. Na spotkaniu żaden komunikat nie zdradza, że ciało było fałszywe (chaos jest celem).
- Ciało znika na początku spotkania (każdego) lub po czasie z opcji.
- **Wymaganie techniczne (krytyczne):** fałszywe ciało musi być oznaczone (np. komponent/flaga lub osobna lista), a cały kod, który używa `FindObjectsOfType<DeadBody>()` lub `ParentId` do sprawdzania „czy gracz nie żyje” (Glitch Mimic, Mirrorcaster, Medium, Forensic, Freeplay, Undertaker, Janitor, Chef, Scavenger, Altruist, itd.), musi je **ignorować**. Jedyna dozwolona interakcja z fałszywym ciałem to zgłoszenie. **Decyzje właściciela:** (1) zdjęcia Fotografa pokazują fałszywe ciało tak jak prawdziwe; (2) po zgłoszeniu fałszywego ciała Medic i Forensic dostają zmyślony raport.
- *Decyzja autora (po recenzji):* jeśli gracz, którego wygląd ma fałszywe ciało, naprawdę zginie, zanim ktoś je zgłosi, fałszywe ciało od razu znika.
- Wbudowane zachowanie gry przy zgłaszaniu ciała żywego gracza musi zostać zweryfikowane (`ReportBodyEvent`, `MeetingHud` — ikona „zgłoszonego”, ekran rozpoczęcia spotkania). Jeśli vanilla nie pozwala zgłosić żywego gracza, budujący przechwytuje zgłoszenie i zwołuje spotkanie ręcznie z tym graczem jako celem.

**Opcje**
| Opcja | Zakres | Domyślnie |
|---|---|---|
| Sample Cooldown | 5–60 s | 15 |
| Plant Cooldown | 10–90 s | 35 |
| Decoys Per Game | 1–5 | 2 |
| Decoy Lifetime | 0–120 s (0 = do spotkania) | 0 |
| Impostors See Decoy As Fake | on/off | on |
| Decoy Can Be Reported By Impostors | on/off | off |

---

## 3. Corruptor (Skaziciel) — Impostor Support

**Idea:** zatruwa konsolę zadania. Następny członek załogi, który ją skończy, traci postęp i zostaje oznaczony dla impostorów.

**Mechanika**
- Zdolność **„Corrupt”**: dostępna przy konsoli zadania (w zasięgu użycia konsoli). Oznacza konsolę jako skażoną.
- Skażenie jest niewidoczne dla załogi; impostorzy widzą skażone konsole (np. obrys w kolorze roli).
- Wyzwalacz: gracz z prawdziwymi zadaniami (nie impostor, nie rola z fałszywymi zadaniami) **kończy** zadanie na skażonej konsoli (`CompleteTaskEvent` + powiązanie zadania z konsolą).
- Skutki:
  - zadanie wraca do stanu nieukończonego (jeśli opcja włączona) — dla zadań wieloetapowych cofa się do pierwszego etapu tej konsoli *(budujący wybiera konkretny mechanizm; wymaganie: pasek zadań cofa się, a gracz musi to zadanie zrobić ponownie)*;
  - gracz dostaje oznaczenie widoczne dla impostorów (kolorowe imię / ikona) na czas z opcji;
  - skażenie zostaje zużyte.
- Limit jednocześnie skażonych konsol. Skażenia znikają na początku spotkania *(decyzja autora: żeby impostor musiał je odnawiać)* — chyba że opcja mówi inaczej.

**Opcje**
| Opcja | Zakres | Domyślnie |
|---|---|---|
| Corrupt Cooldown | 10–90 s | 25 |
| Max Active Corruptions | 1–3 | 2 |
| Reset Task Progress | on/off | on |
| Mark Duration | 0–60 s (0 = do spotkania) | 0 |
| Victim Is Notified | on/off | off |
| Corruptions Persist Through Meetings | on/off | off |

---

## 4. Photographer (Fotograf) — Crewmate Investigative

**Idea:** robi zdjęcie tego, co widzi. Na spotkaniu pokazuje je jako mini-mapę z kolorami graczy. **Przebrania działają** — zdjęcie pokazuje to, co było widać, więc Morphling może kogoś wrobić.

**Mechanika**
- Zdolność **„Snap”**: zapisuje lokalnie migawkę: każdy gracz w zasięgu wzroku Fotografa (promień światła + brak ściany po drodze, jak przy normalnej widoczności) z **wyświetlanym** wyglądem w tej chwili (morph, kamuflaż, mimic; niewidzialni gracze — Swooper itp. — nie trafiają na zdjęcie), jego pozycją i opcjonalnie ciałami.
- Zapisywane też: pomieszczenie Fotografa i czas zrobienia zdjęcia.
- Na początku spotkania:
  - **raport w czacie** (jak u Trappera/Cartographera): „Photo 1 — Electrical, 42 s before meeting: Red, Blue, [body: Green]”;
  - **mini-mapa**: przycisk/zakładka na spotkaniu otwiera mapę z kropkami w kolorach graczy ze zdjęcia (po jednej mapie na zdjęcie, przełączane). Wzorzec: nakładka na `MapBehaviour` (jak ikony na mapie administratora).
- Zdjęcia kasowane po spotkaniu.
- Dane tylko u Fotografa (bez RPC).

**Opcje**
| Opcja | Zakres | Domyślnie |
|---|---|---|
| Snap Cooldown | 10–60 s | 25 |
| Photos Per Round | 1–5 | 2 |
| Include Dead Bodies | on/off | on |
| Show Room Name | on/off | on |
| Show Time Before Meeting | on/off | on |
| Show Mini-Map | on/off | on |

---

## 5. Russian Roulette (Rosyjska Ruletka) — Neutral Evil

**Idea:** podchodzi do gracza i pociąga za spust. Szansa na zabicie celu rośnie z każdym strzałem, ale każdy strzał może zabić jego samego. Wygrywa po 6 strzałach.

**Mechanika** (wariant 1 — kręcenie przed każdym strzałem)
- Zdolność **„Pull Trigger”** na najbliższego gracza w zasięgu (jak przycisk zabicia).
- Strzał numer *k* (liczone od 1):
  - szansa na śmierć Ruletki: **stała**, domyślnie 1/6;
  - szansa na zabicie celu: `min(k × krok, 1 − szansa_na_samobójstwo)`, domyślnie krok 1/6 → 1/6, 2/6, 3/6, 4/6, 5/6, 5/6;
  - reszta: pusty strzał.
- Każdy strzał, który Ruletka przeżyje, zwiększa licznik. Po osiągnięciu wymaganej liczby strzałów (domyślnie 6) — **wygrana kończy grę** (`WinConditionMet` → `NeutralGameOver`).
- Zabójstwo celu idzie standardową ścieżką morderstwa (respektuje Medic shield, Fairy, Cleric, Veteran alert itd.). Strzał w chronionego gracza = pusty, ale liczy się do licznika.
- Samobójstwo: Ruletka ginie i zostawia ciało. *Decyzja autora (po recenzji):* jako zabójca zapisana jest sama Ruletka (samobójstwo), nigdy cel, żeby Forensic/Medium nie wrabiali celu.
- *Decyzja autora (po recenzji):* przy „Win Ends Game = off” Ruletka, która osiągnęła wymaganą liczbę strzałów, wygrywa na końcu gry razem ze zwycięzcami, nawet jeśli później zginęła (jak Doomsayer).
- Losowanie wykonuje właściciel roli *(decyzja autora: tak robią inne role; prosto i bez dodatkowego RPC)*, wynik rozsyłany RPC.
- Cel i Ruletka widzą krótki komunikat o wyniku („Click… pusty”). Opcjonalny dźwięk strzału słyszalny w pobliżu.
- Postęp (np. „3/6”) widoczny dla Ruletki.
- **Animacja bębenka (decyzja właściciela).** Po kliknięciu **tylko Ruletka** widzi nakładkę z bębenkiem rewolweru: 6 komór, w nich *k* czerwonych kul zabijających (*k* = numer strzału, maks. 5) i 1 czarna kula samobójcza, reszta pusta. Bębenek kręci się ok. 1,5 s, zwalnia i zatrzymuje na komorze na górze — to jest wynik. Cel nie widzi animacji, tylko skutek (śmierć albo komunikat „klik”).
  - Liczba kul wynika z szans: przy domyślnych opcjach szansa = liczba kul / 6, więc animacja pokazuje prawdziwe prawdopodobieństwo. Przy niestandardowych procentach w opcjach liczba kul jest zaokrąglana do najbliższej szóstej części *(decyzja autora)*, a samo losowanie korzysta z dokładnych procentów.
  - Wynik losowany w chwili kliknięcia, animacja go tylko pokazuje; skutek (zabójstwo / samobójstwo) wykonywany po zatrzymaniu bębenka. Zasięg sprawdzany przy kliknięciu — cel ginie, nawet jeśli w trakcie animacji odejdzie. Ruletka może się ruszać w trakcie animacji, cooldown startuje po jej końcu *(decyzje autora)*.
  - Grafika rysowana w kodzie (koło, komory, kule w dwóch kolorach), bez nowych plików graficznych; później do podmiany na grafikę.
  - Nowa opcja: **Show Cylinder Animation** (on/off, domyślnie on) — wyłączona = wynik od razu.
- **Decyzja właściciela:** żywa Ruletka **nie blokuje** końca gry — zachowuje się jak Doomsayer (nie liczy się do parytetu zabójców; załoga może wygrać zadaniami/głosowaniem, zanim Ruletka odda wymaganą liczbę strzałów).

**Opcje**
| Opcja | Zakres | Domyślnie |
|---|---|---|
| Pull Cooldown | 10–60 s | 25 |
| Pulls To Win | 3–10 | 6 |
| Self Death Chance | 0–33 % | 17 % (≈1/6) |
| Target Kill Chance Step | 5–33 % | 17 % (≈1/6) |
| Win Ends Game | on/off (off = wygrywa razem ze zwycięzcami na końcu gry, jak Doomsayer) | on |
| Gunshot Audible Nearby | on/off | on |
| Can Vent | on/off | off |

---

## 6. Dealer (Krupier) — Neutral Benign

**Idea:** na spotkaniu proponuje graczowi zakład. Gracz **nie może odmówić** — wybiera tylko rodzaj zakładu. Krupier wygrywa, jeśli przeżyje.

**Mechanika**
- Zdolność na spotkaniu (`MeetingMenu`, jak Doomsayer/Swapper): Krupier wybiera gracza. Warunki: cel żyje, nie jest Krupierem i **jeszcze nie zagłosował**; Krupier może to zrobić tylko w fazie głosowania i limit zakładów na spotkanie z opcji.
- Od momentu wyboru cel **nie może głosować**, dopóki nie wybierze zakładu. Cel dostaje okienko z dwoma przyciskami (bez „odrzuć”):
  1. **Zwykły zakład** — rzut monetą: wygrana = głos liczy się podwójnie na tym spotkaniu; przegrana = cel traci głos na tym spotkaniu.
  2. **Wszystko albo nic** — rzut monetą: wygrana = cel nie może zostać wyrzucony na tym spotkaniu (jeśli wypadnie na niego, nikt nie wylatuje, jak przy Oracle); przegrana = cel ginie od razu na spotkaniu (jak po błędnym zgadywaniu).
- *Decyzja autora (po recenzji):* śmierć po przegranym „wszystko albo nic” to samobójstwo celu, jak po błędnym zgadywaniu — nie jest zapisana jako zabójstwo Krupiera (Krupier jest Benign i nie zabija). Normalnie wyzwala łańcuch Lovers i dalej idzie zwykłe głosowanie.
- Brak wyboru w czasie z opcji albo do końca głosowania → wybór losowy *(decyzja autora: cel nie może odmówić, a spotkanie nie może czekać)*.
- Wynik zna cel i Krupier; reszta tylko przy włączonej opcji ogłaszania. **Decyzja właściciela:** przy włączonym ogłaszaniu dodatkowy głos jest też widoczny wśród głosów w wynikach; przy wyłączonym liczy się, ale pozostaje ukryty.
- Rzut monetą wykonuje host *(decyzja autora: wynik wpływa na głosy u wszystkich)*, wynik rozsyłany RPC.
- Podwójny głos: wzorzec Knighted (`ProcessVotesEvent` / `HandleVoteEvent`). Utrata głosu: `VotesRemaining = 0` (wzorzec Prosecutora). Ochrona: wzorzec Oracle (`ExiledPlayer = null`).
- Wygrana: Krupier żyje w chwili końca gry → wygrywa razem ze zwycięską drużyną (wzorzec `SurvivorRole.DidWin`). Nie kończy gry sam.

**Opcje**
| Opcja | Zakres | Domyślnie |
|---|---|---|
| Bets Per Meeting | 1–3 | 1 |
| Total Bets Per Game | 0–10 (0 = bez limitu) | 0 |
| Coin Win Chance | 10–90 % | 50 % |
| All-In Option Enabled | on/off (off = cel ma tylko zwykły zakład) | on |
| Choice Timeout | 5–30 s | 15 |
| Announce Bet Results | on/off | off |
| Can Bet On Same Player Twice In A Row | on/off | off |

---

## Wspólne ograniczenia techniczne

- Klasy ról są wstrzykiwane do Il2Cpp — pola i metody z typami zarządzanymi oznaczamy `[HideFromIl2Cpp]`.
- Stan synchronizowany przez `[MethodRpc((uint)TownOfUsRpc.X)]`; nowe wartości w `TownOfUsRpc`.
- Coroutines sprawdzają istnienie obiektów **po** `yield` (błąd znaleziony przy Cartographerze).
- Stan ról czyszczony w `Deinitialize` i `LobbyStart`.
- Żadna rola nie trzyma `PlayerControl` do raportów — zapisujemy `PlayerId` i potrzebne dane w momencie zdarzenia.
- Ikony / banery / sprite'y: istniejące zasoby jako placeholdery (np. ikona Sabotage dla Anarchisty, Morphling sample dla Przynęty).
- Kolory ról: nowe, różne od istniejących.

## Testy (na końcu, wariant C)

- Build bez błędów i bez nowych ostrzeżeń dla nowych plików.
- Freeplay: każda rola przypisana przyciskiem ról; sprawdzone przyciski, cooldowny, liczniki użyć, opcje, raporty, brak wyjątków w `BepInEx/LogOutput.log`.
- Multiplayer (min. 2 klientów): Krupier (okienko u celu, wpływ na głosy, śmierć/ochrona), Przynęta (ciało widoczne u innych, zgłoszenie), Anarchista (zgodny licznik u wszystkich), Ruletka (zabicie/samobójstwo u wszystkich, koniec gry).

## Do decyzji budującego

- Konkretny mechanizm cofania postępu zadania (Skaziciel).
- Konkretna implementacja mini-mapy Fotografa (nakładka na mapę vs osobny panel), byle spełniała opis.
- Sposób zwołania spotkania dla fałszywego ciała, jeśli vanilla tego nie przepuszcza.
- Częstotliwość synchronizacji licznika Anarchisty.
