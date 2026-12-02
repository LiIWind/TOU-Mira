# Lista testów w grze — nowe role

Stan: nic z tej listy nie było jeszcze sprawdzone w grze. Kod przeszedł recenzje i kompilację.
Po każdym teście sprawdź `BepInEx/LogOutput.log` pod kątem wyjątków.

## Freeplay (jedna osoba)

- [ ] **Każda rola:** przycisk, cooldown i liczba użyć zgodne z opcjami; teksty po polsku i angielsku.
- [ ] **Skaziciel:** skażenie jednej konsoli obejmuje tylko ją (obrys i wyzwolenie).
- [ ] **Anarchista:** licznik rośnie podczas sabotażu; „Disrupt” zaraz po innym sabotażu i na początku rundy; mapa Fungle (bez świateł); opcja drzwi.
- [ ] **Fotograf:** mapa widoczna przed oknem spotkania, kropki we właściwych miejscach, kolor ciała.
- [ ] **Ruletka:** bębenek widoczny, dobry rozmiar; wynik zgodny z komorą; spotkanie w trakcie kręcenia nie blokuje przycisku.
- [ ] **Przynęta:** ciało wygląda jak wybrany gracz; przyciski Janitora i Undertakera nie działają na fałszywym ciele.
- [ ] **Cartographer:** znaczniki, raport, znikanie znaczników po spotkaniu.

## Co najmniej 2 graczy

- [ ] **Skaziciel:** cofnięte zadanie i pasek zadań u wszystkich; zadania wieloetapowe (kable, próbka, paliwo); ręczniki i płyty tylko oznaczają gracza; skażone ostatnie zadanie nie kończy gry; etap Snitcha.
- [ ] **Krupier:** okienko u celu, klikanie, limit czasu; wszystkie cztery wyniki; nielimitowany czas głosowania; wyjście celu lub hosta w trakcie zakładu.
- [ ] **Krupier i głosy:** Knighted, Mayor, Swapper, Tiebreaker, Prosecutor, Blackmailer, Oracle, Lovers; ogłaszanie włączone i wyłączone.
- [ ] **Przynęta:** zgłoszenie przez załogę i przez hosta; „ofiara” siedzi żywa przy stole; prawdziwa śmierć ofiary przed zgłoszeniem; prawdziwe i fałszywe ciało obok siebie; koniec czasu ciała tuż przed spotkaniem; zmyślony raport Medica i Forensica; fałszywe ciało na zdjęciu Fotografa.
- [ ] **Ruletka:** zabójstwo, samobójstwo i pusty strzał u wszystkich; cel z tarczą; cel wychodzi w trakcie kręcenia; szósty strzał kończy grę; „Win Ends Game” wyłączone, śmierć i wygrana na końcu; druga gra po przerwanym kręceniu.
- [ ] **Anarchista:** ten sam licznik u wszystkich; zmiana hosta; koniec gry po progu; „Disrupt”, gdy Anarchista nie jest hostem.
- [ ] **Końcówki przy 3 lub mniej żywych:** Krupier + Neutral Evil + załogant bez impostorów; sami Krupierzy; Lovers z Anarchistą lub Ruletką.
- [ ] **Dwóch graczy z tą samą rolą:** Fotograf (jeden ginie na spotkaniu), Skaziciel, Przynęta.
- [ ] **Druga gra w tym samym lobby:** nic nie zostaje z poprzedniej.
