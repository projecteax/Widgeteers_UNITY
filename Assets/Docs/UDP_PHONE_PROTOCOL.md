# Protokół UDP: sterowanie z telefonu (iOS) → Unity / tvOS

Aplikacja na **telefonie (iOS)** wysyła pakiety **UDP** do uruchomionej gry na **Apple TV / Unity**. Gra nasłuchuje na porcie i steruje hulajnogą (lewo / prawo / jump).

---

## Konfiguracja w Unity

1. **Gdzie jest Role Input Router?** Jest na **tym samym GameObject co Match State Controller**. W scenie gameplay (np. **Gameplay**) w **Hierarchy** znajdź obiekt z komponentem **Match State Controller** – to ten obiekt. **Role Input Router** jest tam dodawany przy starcie (albo dodaj go ręcznie: **Add Component → Role Input Router**), żeby w inspektorze widzieć pola sterowania.
2. **UDP z telefonu:** Dodaj komponent **Udp Controller Receiver** do **dowolnego obiektu** w scenie gameplay (np. na tym samym obiekcie co Match State Controller). Przy starcie gry zostanie on **automatycznie podpięty** do Role Input Router – nie musisz nic przeciągać w polu Udp Controller Receiver.
3. **Wskaźnik „Phone: ON/OFF” w grze:** Dodaj komponent **Phone Connection Indicator** do dowolnego obiektu w scenie gameplay. W lewym dolnym rogu ekranu pojawi się etykieta **Phone: ON** (zielona), gdy aplikacja na telefonie wysyła pakiety, lub **Phone: OFF** (szara), gdy nie. Dzięki temu od razu widać, czy telefon jest „podłączony”.
4. Port nasłuchu (domyślnie **8888**) możesz zmienić w **Udp Controller Receiver** w inspektorze.
5. Na tvOS/Editor, gdy telefon zacznie wysyłać pakiety, sterowanie przełączy się na UDP (pilot/klawiatura jako fallback gdy brak pakietów przez ~2 s).

---

## Czy telefon „łączy się z sesją”?

**Nie** – telefon **nie dołącza do sesji multiplayer (Netcode/Lobby)**. Działa to tak:

- **Apple TV** prowadzi grę (host) i ewentualną sesję z innymi graczami (lobby).
- **Telefon** tylko wysyła pakiety **UDP** na adres IP Apple TV (port 8888). To osobny kanał sterowania, jak „bezprzewodowy gamepad”.
- **„Podłączony”** = w ostatnich ~2 s odebrano co najmniej jeden pakiet UDP. Wtedy w grze widać **Phone: ON** i sterowanie Bravo idzie z telefonu.

Nie ma więc osobnego „logowania” telefonu do sesji – wystarczy, że aplikacja na telefonie wysyła **STEER** / **JUMP** na właściwe IP i port. Gdy pakiety docierają, wskaźnik pokaże **Phone: ON**.

---

## Parametry po stronie Unity (tvOS)

| Parametr | Wartość domyślna | Opis |
|----------|------------------|------|
| **Port** | `8888` | Port, na którym Unity nasłuchuje (można zmienić w `UdpControllerReceiver` w inspektorze). |
| **Adres** | **IP Apple TV** | Telefon musi wysyłać pakiety na adres IP urządzenia, na którym działa gra (np. `192.168.1.10`). |

---

## Format wiadomości (co wysyła aplikacja iOS)

- **Kodowanie:** UTF-8  
- **Jedna komenda = jeden pakiet UDP** (jeden datagram).  
- Końcówki linii (CR/LF) są opcjonalne – Unity obcina białe znaki.

### 1. Sterowanie lewo/prawo (steer)

```
STEER,<wartość>
```

- **`<wartość>`** – liczba zmiennoprzecinkowa od **-1.0** do **1.0** (InvariantCulture, kropka dziesiętna).  
  - **-1.0** = maksymalnie w lewo  
  - **0.0** = prosto  
  - **1.0** = maksymalnie w prawo  

**Przykłady (treść pakietu jako string UTF-8):**

- `STEER,-1.0`  → w lewo  
- `STEER,0`    → prosto  
- `STEER,0.5`  → w prawo (połowa)  
- `STEER,1.0`  → maksymalnie w prawo  

Wysyłaj **STEER** regularnie (np. co ok. 50–100 ms lub przy zmianie gestu), żeby gra miała płynne sterowanie. Po braku pakietów przez ok. 2 s Unity ustawia ster na 0 (timeout połączenia).

---

### 2. Skok (jump)

```
JUMP
```

lub

```
JUMP,1
```

- Jeden pakiet = **jedno** wywołanie skoku w grze.  
- Argument (np. `,1`) jest ignorowany – liczy się komenda **JUMP**.  

**Przykład:**  
Wysyłaj jeden datagram z treścią `JUMP` (UTF-8) gdy użytkownik naciśnie przycisk skoku.

---

## Przykład w Swift (iOS)

```swift
import Network

// Adres IP Apple TV (np. z konfiguracji lub discovery)
let host = "192.168.1.10"
let port: UInt16 = 8888

var connection: NWConnection?

func connect() {
    let hostEndpoint = NWEndpoint.Host(host)
    let portEndpoint = NWEndpoint.Port(integerLiteral: port)
    connection = NWConnection(host: hostEndpoint, port: portEndpoint, using: .udp)
    connection?.start(queue: .main)
}

func sendSteer(_ value: Float) {
    let clamped = max(-1.0, min(1.0, value))
    let message = "STEER,\(clamped)"
    let data = message.data(using: .utf8)!
    connection?.send(content: data, completion: .contentProcessed { _ in })
}

func sendJump() {
    let message = "JUMP"
    let data = message.data(using: .utf8)!
    connection?.send(content: data, completion: .contentProcessed { _ in })
}
```

- **Discovery IP Apple TV:** możesz użyć Bonjour (np. `_widgeteers._udp`) lub ręcznego wpisania IP w ustawieniach aplikacji.  
- **Uprawnienia:** w **Info.plist** dodaj np. **Local Network Usage** (klucz `NSLocalNetworkUsageDescription`), żeby iOS pozwalał na komunikację w sieci lokalnej.

---

## Podsumowanie – co musi wysyłać aplikacja iOS

| Akcja użytkownika | Treść pakietu UDP (UTF-8) | Częstotliwość |
|-------------------|---------------------------|----------------|
| Lewo              | `STEER,-1.0`              | np. przy przytrzymaniu / co ~50 ms |
| Prawo             | `STEER,1.0`               | jw. |
| Prosto / puszczenie | `STEER,0` lub `STEER,0.0` | przy zwolnieniu |
| Skok              | `JUMP`                    | jeden pakiet na jedno naciśnięcie |

**Adres:** `IP_APPLE_TV`  
**Port:** `8888` (domyślnie; jeśli zmieniony w Unity – ten z inspektora).

Po zaimplementowaniu odbioru w Unity (skrypt `UdpControllerReceiver`) i podpięciu go w `RoleInputRouter` gra na tvOS/Unity będzie sterowana z telefonu po UDP zgodnie z powyższym protokołem.

---

## Rozwiązywanie problemów (overlay: „phone OFF”)

W overlayu debugowym sprawdź linię **UDP**:

- **`listening=NIE`** – odbiornik nie wystartował (brak `UdpControllerReceiver` w scenie albo port zajęty / brak uprawnień). Dodaj komponent **Udp Controller Receiver** do dowolnego obiektu w scenie gameplay (np. na obiekcie z **Match State Controller**); zostanie podpięty automatycznie.
- **`listening=OK`**, **`pakiety=0`** – gra nasłuchuje, ale żaden pakiet nie dotarł:
  - Telefon i Apple TV muszą być w **tej samej sieci Wi‑Fi**.
  - W aplikacji na telefonie ustaw **IP Apple TV** (z linii „Łącz z telefonu” w overlayu) i **port 8888**.
  - Na **Apple TV** (tvOS) upewnij się, że aplikacja ma dostęp do sieci (np. przy pierwszym uruchomieniu zatwierdź dostęp do sieci lokalnej, jeśli system o to pyta).
- **`pakiety > 0`**, **`phone=CONNECTED`** – połączenie działa; jeśli sterowanie nie reaguje, sprawdź, czy w **Udp Phone Vehicle** jest przypisany właściwy pojazd (np. Bravo).
