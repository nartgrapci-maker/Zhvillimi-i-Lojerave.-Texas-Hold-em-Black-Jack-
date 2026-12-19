<div align="center">

# ♠ ♥ Poker Texas Hold'em & Blackjack ♣ ♦

**Ulu në tavolinë në një odë shqiptare, pi një çaj rusi dhe provo fatin kundër kundërshtarëve që mendojnë vetë.**

Lojë kartash 3D, e tëra në shqip, që luhet drejt në shfletues. Pa instalim, pa llogari.

<br>

[![Luaj tani](https://img.shields.io/badge/▶%20LUAJ%20TANI-në%20shfletues-c9a24a?style=for-the-badge&labelColor=123d2a)](https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/)

![Versioni](https://img.shields.io/badge/versioni-Demo%202.1-123d2a?style=flat-square)
![Unity](https://img.shields.io/badge/Unity-6000.6.5f1-222?style=flat-square&logo=unity)
![C#](https://img.shields.io/badge/C%23-.NET-512bd4?style=flat-square)
![URP](https://img.shields.io/badge/render-URP-555?style=flat-square)
![WebGL](https://img.shields.io/badge/platforma-WebGL-990000?style=flat-square&logo=webgl)
![Gjuha](https://img.shields.io/badge/gjuha-shqip-e41e20?style=flat-square)
![Testet](https://img.shields.io/badge/testet-23%2F23%20kaluan-2e8b57?style=flat-square)

[![Trello](https://img.shields.io/badge/Trello-tabela%20e%20detyrave-0052cc?style=for-the-badge&logo=trello&logoColor=white)](https://trello.com/b/XfBByyI2/poker-dhe-blackjack-zhv-i-lojerave)

<br>

<img src="docs/screenshots/blackjack.jpg" alt="Tavolina e Blackjack-ut me krupierin dhe dy duar të lojtarit" width="85%">

</div>

---

<div align="center">

**[Loja](#-loja-me-një-shikim)** ·
**[Si fillon](#-si-fillon-në-30-sekonda)** ·
**[Poker](#️-texas-holdem)** ·
**[Blackjack](#-blackjack)** ·
**[Turneu](#️-turneu-udhëtimi-nëpër-shqipëri)** ·
**[Butonat](#️-butonat-dhe-kontrollet)** ·
**[Pyetje](#-pyetje-të-shpeshta)** ·
**[Arkitektura](#️-arkitektura)** ·
**[Zhvillimi](#-zhvillimi)** ·
**[Trello](#-planifikimi-në-trello)**

</div>

---

## 🎴 Loja me një shikim

| | |
|---|---|
| 🃏 **Dy lojëra në një** | Texas Hold'em kundër tre kundërshtarëve dhe Blackjack kundër krupierit. |
| 🗺️ **Udhëtim nëpër Shqipëri** | Turne me 7 ndalesa, nga Oda e burrave deri në finalen e Ulqinit. |
| 🧠 **Kundërshtarë me karakter** | Secili ka stilin e vet: i kujdesshëm, llogaritës, i çlirët ose i egër. Blofojnë, gabojnë dhe nuk lexohen lehtë. |
| 📊 **Gjasat në ekran** | Loja të tregon sa gjasa ke të fitosh, të llogaritura me simulim Monte Carlo. |
| 🎓 **Mëson ndërsa luan** | Mësime me nivele dhe butoni **Ndihmë** që të shpjegon lëvizjen e duhur. |
| ☕ **Atmosferë shqiptare** | Plisa, flamuj, qilima, çaj rusi në gotë dhe cigare në tavëll. |

<div align="center">
<img src="docs/screenshots/bota.jpg" alt="Sheshi me tavolinat e lojës, flamujt dhe shtëpitë" width="85%">
<br><sub>Sheshi i lojës: tavolina të tjera përreth, flamuj dhe qyteti në sfond.</sub>
</div>

---

## 🚀 Si fillon në 30 sekonda

1. Hape **[lojën në shfletues](https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/)**. Hera e parë zgjat pak më shumë, pastaj ngarkohet shpejt.
2. **Kliko një herë** që të nisë zëri (këtë e kërkon shfletuesi).
3. Zgjidh lojën në menynë kryesore:
   - **POKER TEXAS HOLD'EM** → zgjidh një qytet në rrotë, një mësim ose **Turin e plotë**.
   - **BLACKJACK** → zgjidh **Solo** ose **Kundër botëve**.
4. Për ekran të plotë përdor butonin lart djathtas, mbi lojë.

> 💡 Rekomandohet kompjuter me Chrome, Edge ose Firefox. Paratë në lojë janë **lekë loje**, jo para të vërteta.

---

## ♠️ Texas Hold'em

<div align="center">
<img src="docs/screenshots/poker.jpg" alt="Tavolina e pokerit me kundërshtarët dhe ditarin e lojës" width="60%">
</div>

Ti dhe **tre kundërshtarë** uleni në tavolinë. Të gjithë fillojnë me **200 lekë**. Qëllimi është të mbetesh i fundit me lekë, ose të arrish objektivin e qytetit në turne.

### Si zhvillohet një dorë

```mermaid
flowchart LR
    A["Bllindat<br/>5 / 10"] --> B["2 letra<br/>për secilin"]
    B --> C["Raund<br/>bastesh"]
    C --> D["FLOP<br/>3 letra"]
    D --> E["Raund<br/>bastesh"]
    E --> F["TURN<br/>letra e 4-t"]
    F --> G["Raund<br/>bastesh"]
    G --> H["RIVER<br/>letra e 5-t"]
    H --> I["Raund<br/>bastesh"]
    I --> J{"Zbulimi"}
    J --> K["Fiton dora më e mirë<br/>5 nga 7 letra"]
    C -. "të tjerët hoqën dorë" .-> K
```

| Hapi | Çfarë ndodh |
|---|---|
| **Bllindat** | Dy lojtarët pas dilerit vënë bastin e detyruar. Rriten çdo 4 duar: 5/10 → 10/20 → 20/40 → 40/80 → 75/150. |
| **Dy letrat e tua** | Merr 2 letra që i sheh vetëm ti. |
| **Flop / Turn / River** | Hapen 3, pastaj 1, pastaj 1 letër e përbashkët në mes. |
| **Zbulimi** | Fiton dora më e mirë prej 5 letrash nga 7 (2 të tuat + 5 të përbashkëtat). |

Butoni i dilerit lëviz një vend çdo dorë. Nëse të gjithë të tjerët heqin dorë, fiton potin pa i treguar letrat.

### Veprimet

| Butoni | Kuptimi |
|---|---|
| **Hiq dorë** | Heq dorë nga kjo dorë dhe humb atë që ke vënë deri tani. |
| **Kalo / Barazo** | Kalon kur s'ka bast për të paguar, ose barazon bastin e kundërshtarit. |
| **Vë** | Hap panelin e bastit: **Min**, **½ poti**, **Poti**, **Gjithçka** (all-in), ose rregullo me **−** / **+**. |
| **Ndihmë** | Të tregon gjasat e fitores dhe sa gjasa të duhen që barazimi të ia vlejë. |

### Renditja e duarve (nga më e forta)

| # | Dora | Shembull |
|---|---|---|
| 1 | **Shkallë mbretërore** | A♠ K♠ Q♠ J♠ 10♠ |
| 2 | **Shkallë ngjyrë** | 9♥ 8♥ 7♥ 6♥ 5♥ |
| 3 | **Katërshe** | K K K K |
| 4 | **Full** (treshe + çift) | 8 8 8 · 3 3 |
| 5 | **Ngjyrë** (5 letra të një ngjyre) | A♦ J♦ 9♦ 6♦ 2♦ |
| 6 | **Shkallë** (5 radhazi) | 10 9 8 7 6 |
| 7 | **Treshe** | Q Q Q |
| 8 | **Dy çifte** | J J · 4 4 |
| 9 | **Çift** | 10 10 |
| 10 | **Letër e lartë** | A e lartë |

> 🎯 **Këshillë:** shiko rreshtin *"Barazo: X lekë · duhen ~Y% gjasa"*. Nëse gjasat e tua janë më të mëdha se Y, barazimi zakonisht ia vlen. Kjo quhet **pot odds**: të paguash 20 në një pot prej 80 do të thotë që të duhet të fitosh të paktën 20 / (80 + 20) = **20%** të rasteve.

---

## ♥ Blackjack

<div align="center">
<img src="docs/screenshots/blackjack-fitore.jpg" alt="Blackjack: lojtari fiton me As dhe Mbret" width="85%">
</div>

Synimi: arrij sa më afër **21** pa e kaluar, dhe mund krupierin.

| Rregulli | |
|---|---|
| Letrat 2–10 | vlejnë sa numri |
| Fanti, Dama, Mbreti | vlejnë 10 |
| Asi | vlen 11 ose 1, si të të leverdisë |
| **Blackjack** (As + 10 me dy letrat e para) | paguhet **3:2** |
| Krupieri | merr letër deri në 17 dhe **qëndron në çdo 17** |
| Çizmja | **4 pako** letrash |

| Butoni | Kuptimi |
|---|---|
| **−** / **+** dhe **Ndaj letrat** | Zgjidh bastin dhe fillo dorën. |
| **Merr letër** | Merr një letër tjetër. |
| **Qëndro** | Ndalu me ato që ke. |
| **Dyfisho** | Dyfisho bastin, merr vetëm një letër dhe ndalu. Vetëm me dy letrat e para. |
| **Ndihmë** | Të tregon lëvizjen sipas *strategjisë bazë* dhe pse. |

**Mënyrat:** **Solo** (vetëm ti kundër krupierit) ose **Kundër botëve** (dy lojtarë të tjerë ulen në tavolinë dhe ka renditje). Ka edhe një tur Blackjack-u nëpër qytete.

---

## 🗺️ Turneu "Udhëtimi nëpër Shqipëri"

Në **Turin e plotë** lekët që fiton i merr me vete nga qyteti në qytet. Në çdo ndalesë të presin tre kundërshtarë të rinj, që luajnë më fort se të mëparshmit: blofojnë më shpesh, gabojnë më rrallë dhe në fund vijnë me më shumë lekë. Kalon qytetin kur arrin objektivin, ose kur i lë të gjithë pa lekë.

```mermaid
flowchart LR
    O["🔥 Oda e burrave<br/>300"] --> S["🏰 Shkodra<br/>600"] --> B["🏘️ Berati<br/>900"] --> P["📚 Prishtina<br/>1250"] --> T["🏛️ Tirana<br/>1600"] --> SA["🌅 Saranda<br/>2000"] --> U["🌙 Ulqini<br/>2500<br/>FINALJA"]
```

| # | Ndalesa | Ku luhet | Kundërshtarët | Objektivi |
|---|---|---|---|---|
| 1 | **Oda e burrave** | Pranë oxhakut, me kafe e raki: këtu fillon udhëtimi. | Qemal, Lule, Hysen | 300 lekë |
| 2 | **Shkodra** | Pranë liqenit, nën kështjellën e Rozafës. | Zef, Rozafa, Pjetër | 600 lekë |
| 3 | **Berati** | Shtëpi të bardha që ngjiten në kodër. | Besnik, Drita, Ilir | 900 lekë |
| 4 | **Prishtina** | Te monumenti NEWBORN, nën kupolat e Bibliotekës Kombëtare. | Driton, Albulena, Fatmir | 1250 lekë |
| 5 | **Tirana** | Te Sheshi Skënderbej luajnë më të mirët e qytetit. | Arben, Teuta, Dritan | 1600 lekë |
| 6 | **Saranda** | Perëndimi i diellit mbi detin Jon. | Andi, Klea, Marenglen | 2000 lekë |
| 7 | **Ulqini** · *Finalja* | Kalaja mbi Adriatik nën dritën e hënës. | Hasan, Merita, Ismet | 2500 lekë |

> 💾 Turi **ruhet vetë** në shfletuesin tënd pas çdo dore. Kur kthehesh, loja të pyet nëse do të vazhdosh nga aty ku e le.

<div align="center">
<img src="docs/screenshots/personazhet.jpg" alt="Personazhet 3D me plis dhe veshje tradicionale" width="85%">
<br><sub>Personazhet e tavolinës, me plis dhe veshje tradicionale.</sub>
</div>

---

## 🕹️ Butonat dhe kontrollet

### Në tavolinë

| Butoni | Çfarë bën |
|---|---|
| 🚬 **Cigare** | Personazhi yt ndez një cigare. E para është falas, pastaj kushton 5 lekë. |
| 🍵 **Çaj rusi** | Pi një gotë çaj. Rimbushja kushton 5 lekë. Në mësime është falas. |
| 📓 **Ditari** | Hap ose mbyll ditarin: kush çfarë bëri në çdo dorë dhe çfarë letrash kishin. |
| **Ndihmë** | Këshillë për lëvizjen e radhës. |
| **Menu** | Pauza, me cilësimet e mëposhtme. |

### Menyja e pauzës

| Opsioni | Çfarë bën |
|---|---|
| **Vazhdo** | Kthehesh në lojë. |
| **Shpejt** | Lojë më e shpejtë: kundërshtarët vendosin më shpejt. |
| **Kamera** / **Nga lart** | Ndërron pamjen e tavolinës. |
| **Harta** | Ndërron vendin ku luan. |
| **Rifillo hartën** / **Rifillo turin** | Fillon nga e para qytetin ose turin. |
| **Kthehu te menuja** | Del në menynë kryesore. |

### Tastiera dhe miu

| Tasti | Veprimi |
|---|---|
| Miu | Kliko butonat |
| ← → ↑ ↓ ose **W A S D** (edhe **Q E**) | Shiko përreth tavolinës |
| **C** ose **Home** | Kthe shikimin në qendër |
| **Tab** / **Shift + Tab** | Kalo nga një buton te tjetri |
| **Esc** | Pauza (në ekran të plotë, Esc mbyll ekranin e plotë) |

---

## ❓ Pyetje të shpeshta

<details>
<summary><b>A duhet ta instaloj lojën?</b></summary>

Jo. Loja hapet drejt në shfletues nga linku. S'ka llogari, s'ka regjistrim.
</details>

<details>
<summary><b>A luhet me para të vërteta?</b></summary>

Jo. Lekët në lojë janë vetëm pikë loje.
</details>

<details>
<summary><b>A luaj kundër njerëzve të tjerë online?</b></summary>

Jo. Kundërshtarët janë botë kompjuterikë. Çdo vizitor luan seancën e vet në shfletuesin e vet, pa server.
</details>

<details>
<summary><b>A i shohin botët letrat e mia?</b></summary>

Jo. Botët vendosin vetëm me letrat që mund të shohin edhe ata, si një lojtar i vërtetë. Shpjegimi i plotë është te <a href="#-si-mendojnë-botët">Si mendojnë botët</a>.
</details>

<details>
<summary><b>Pse nuk dëgjohet zëri?</b></summary>

Shfletuesit nuk lejojnë zë para klikimit të parë. Kliko një herë kudo në lojë.
</details>

<details>
<summary><b>A ruhet loja kur e mbyll faqen?</b></summary>

Ruhet vetëm <b>Turi i plotë</b>, në shfletuesin tënd. Loja e lirë fillon nga e para pas rifreskimit. Nëse pastron të dhënat e shfletuesit, humb edhe turin.
</details>

<details>
<summary><b>Loja ngarkohet ngadalë ose s'hapet.</b></summary>

Hera e parë shkarkon gjithë lojën, pastaj vjen nga memoria e shfletuesit. Provo Chrome ose Edge në kompjuter, dhe <b>Ctrl + F5</b> nëse sheh një version të vjetër.
</details>

<details>
<summary><b>A punon në telefon?</b></summary>

Loja është bërë për kompjuter (tastierë dhe mi). Në telefon mund të hapet, por eksperienca më e mirë është në kompjuter.
</details>

---

## 🏗️ Arkitektura

Loja është ndarë në **shtresa** me përgjegjësi të qarta. Rregulli kryesor: **logjika e lojës (`Core`) nuk di asgjë për Unity-n ose për ekranin**. Ajo është C# i pastër, prandaj mund të testohet e vetme, dhe pamja 3D vetëm e lexon dhe e shfaq.

### Pamja e përgjithshme e sistemit

```mermaid
flowchart TB
    subgraph WEB["🌐 Shfletuesi i lojtarit"]
        HTML["index.html<br/>shablloni 'Shqip' + loader-i i Unity-t"]
        WASM["WebAssembly<br/>(C# → IL2CPP → wasm)"]
        IDB[("IndexedDB<br/>ruajtja e turit")]
    end

    subgraph APP["🎮 Loja (Unity 6 · URP)"]
        DEMO["UI/DemoApp<br/>pika e nisjes"]
        subgraph VIEW["View3D · pamja dhe ndërveprimi"]
            G3D["Game3D<br/>(partial class)"]
            MENU["Menu · Wheel · Pause"]
            HUD["Hud · HudGoal · Cards"]
            PLAY["Play · Blackjack · BjBots · Tour"]
            WORLD["World · Atmosphere · CityArt"]
            ART["AvatarView · CardView · ChipPile<br/>MeshKit · Fx · Tweener · Habits"]
            SQ["Sq.cs<br/>të gjitha tekstet shqip"]
        end
        subgraph CORE["Core · rregullat (C# i pastër, pa Unity)"]
            HH["HoldemHand"]
            FPS["FreePlaySession"]
            BOT["SmartBot · BotPolicy"]
            EQ["Equity<br/>Monte Carlo"]
            EV["HandEvaluator"]
            BJ["BlackjackTable · Blackjack"]
            TOUR["Tournament · TourProgress"]
            LVL["Levels · Feedback"]
            CARD["Card · Deck"]
        end
    end

    subgraph DEV["🛠️ Zhvillimi"]
        TEST["Tests/EditMode<br/>NUnit · 23 teste"]
        ED["Editor/BuildDemo<br/>menyja 'Demo'"]
        GH["GitHub Pages<br/>dega gh-pages"]
    end

    HTML --> WASM --> DEMO --> G3D
    G3D --- MENU & HUD & PLAY & WORLD & ART
    HUD --> SQ
    PLAY --> HH & FPS & BJ & TOUR & LVL
    HUD --> EQ
    FPS --> HH
    HH --> BOT & EV & CARD
    BOT --> EV
    EQ --> EV
    TOUR --> FPS
    PLAY -. "PlayerPrefs" .-> IDB
    TEST --> CORE
    ED -- "ndërtim WebGL" --> GH -- "skedarë statikë" --> HTML
```

| Shtresa | Dosja | Përgjegjësia | Varet nga |
|---|---|---|---|
| **Nisja** | `Scripts/UI` | `DemoApp` krijon një `Game3D` të ri për çdo seancë. "Seancë e re" e shkatërron të vjetrin, kështu që asnjë gjendje nuk mbetet. | View3D |
| **Pamja** | `Scripts/View3D` | Ndërton në kohë ekzekutimi (*runtime*) dhomën, tavolinën, personazhet, letrat, chips-at, HUD-in dhe menytë. Merr klikimet dhe ia kalon `Core`. | Core, Unity |
| **Rregullat** | `Scripts/Core` | Gjithë logjika: letrat, raundet e basteve, vlerësimi i duarve, botët, gjasat, Blackjack, turneu, mësimet. | Asgjë (vetëm .NET) |
| **Testet** | `Tests/EditMode` | Kontrollojnë `Core` pa hapur skenën. | Core |
| **Ndërtimi** | `Assets/Editor` | Komandat e menysë `Demo` për ndërtim WebGL dhe desktop. | Unity Editor |

> **Pse kështu?** Ndarja `Core` / `View3D` është si modeli **MVC**: `Core` është *modeli*, `View3D` është *pamja dhe kontrolluesi*. Kështu rregullat testohen me mijëra duar në pak sekonda, dhe pamja mund të ndryshojë pa prekur rregullat.

### Klasat kryesore të `Core`

```mermaid
classDiagram
    direction LR
    class Card {
        +int Rank
        +CardSuit Suit
    }
    class Deck {
        +Shuffle()
        +Deal() Card
    }
    class HoldemHand {
        +List~Seat~ Seats
        +Phase Street
        +int Pot
        +int CurrentBet
        +ToCall(seat) int
        +Apply(PlayerAction)
        +VisibleBoard
    }
    class Seat {
        +Card[] Hole
        +int Stack
        +bool Folded
        +BotPersonality Persona
    }
    class FreePlaySession {
        +Player[] Players
        +StartStack = 200
        +HandsPerBlindLevel = 4
        +HumanIsOut
        +BotsAllOut
    }
    class SmartBot {
        +Decide(hand, seat, rng) PlayerAction
        +Strength(hand, seat) double
    }
    class BotPersonality {
        +Tightness
        +Aggression
        +BluffFreq
        +Noise
        +Mood
    }
    class Equity {
        +WinChance(hand, seat, n, rng) double
    }
    class HandEvaluator {
        +Evaluate(cards) int
    }
    class Tournament {
        +StageDef[] Stages
    }
    class TourProgress {
        +TargetFor(stage) int
        +StateOf(session, stage) TourState
        +Encode() / TryDecode()
    }
    class BlackjackTable {
        +Decks = 4
        +Shoe Shoe
    }
    class BlackjackRound {
        +Hit()
        +Stand()
        +DoubleDown()
    }

    FreePlaySession "1" o-- "*" HoldemHand : luan duar
    HoldemHand "1" *-- "4" Seat
    HoldemHand ..> Deck
    Deck ..> Card
    Seat --> BotPersonality
    SmartBot ..> HoldemHand : lexon
    SmartBot ..> HandEvaluator
    SmartBot ..> BotPersonality
    Equity ..> HandEvaluator
    Equity ..> HoldemHand : lexon
    TourProgress ..> Tournament
    TourProgress ..> FreePlaySession
    BlackjackTable *-- BlackjackRound
```

### Gjendjet e lojës

`Game3D` punon si një **makinë gjendjesh** me gjashtë mënyra: `Menu`, `Level`, `FreePlay`, `Tournament`, `Blackjack`, `BjFree`.

```mermaid
stateDiagram-v2
    [*] --> Menu : DemoApp hap Game3D
    Menu --> Rrota : POKER
    Menu --> ZgjedhjaBJ : BLACKJACK
    state Rrota {
        [*] --> Qyteti
        Qyteti --> FreePlay : një qytet
        Qyteti --> Level : një mësim
        Qyteti --> Tournament : Turi i plotë
    }
    ZgjedhjaBJ --> BjFree : Solo / Kundër botëve
    ZgjedhjaBJ --> Blackjack : mësim
    FreePlay --> Pauze : Esc / Menu
    Tournament --> Pauze
    BjFree --> Pauze
    Level --> Pauze
    Pauze --> FreePlay : Vazhdo
    Pauze --> Menu : Kthehu te menuja
    Tournament --> Tournament : qyteti tjetër (objektivi u arrit)
    Tournament --> Menu : turi mbaroi
    FreePlay --> SeancaMbaroi : dikush mbeti pa lekë
    SeancaMbaroi --> [*] : Seancë e re
```

### Rrjedha e një dore poker-i

Ja çfarë ndodh brenda kodit nga momenti që shtyp **Barazo** deri te letra tjetër:

```mermaid
sequenceDiagram
    autonumber
    actor L as Lojtari
    participant V as Game3D (View3D)
    participant H as HoldemHand (Core)
    participant B as SmartBot (Core)
    participant E as HandEvaluator
    participant Q as Equity

    L->>V: klikon "Barazo"
    V->>H: Apply(Call)
    H-->>V: radha e botit 1
    loop për çdo bot në radhë
        V->>B: Decide(dora, vendi, rng)
        B->>E: Evaluate(letrat e dukshme)
        E-->>B: pikët e dorës
        B->>B: forca + humori + zhurma → vendimi
        B->>B: Legal(): kontrollon rregullat
        B-->>V: Check / Call / Bet / Fold
        V->>H: Apply(veprimi)
        V->>V: animacion: chips, karta, ditari
    end
    H-->>V: raundi mbaroi → hapet letra (Turn)
    V->>Q: WinChance(dora, 0, 400 simulime)
    Q->>E: Evaluate × 400
    Q-->>V: p.sh. 0.37
    V-->>L: HUD: "gjasat 37% · duhen ~20%"
```

### 🤖 Si mendojnë botët

Çdo bot ka një **personalitet** me katër numra fikse dhe një **humor** që ndryshon çdo dorë. Kështu dy botë me të njëjtat letra mund të luajnë ndryshe, dhe i njëjti bot nuk luan njësoj dy herë.

| Tipari | Çfarë kontrollon |
|---|---|
| **Tightness** (ngushtësia) | Sa i zgjedhur është: një bot i ngushtë kërkon dorë më të fortë për të barazuar. |
| **Aggression** (agresiviteti) | Sa shpesh vë dhe ngre në vend që thjesht të barazojë. |
| **BluffFreq** (blofi) | Sa shpesh vë me dorë të dobët për të të trembur. |
| **Noise** (zhurma) | Gabime të rastësishme në çdo vendim, si një njeri. |
| **Mood** (humori) | Rishortohet çdo dorë, nga −0.15 deri në +0.15: optimist ose pesimist. |

```mermaid
flowchart TD
    S["Forca e dorës 0..1<br/>(vetëm letrat e dukshme)"] --> M["+ humori i dorës<br/>+ zhurmë e rastësishme"]
    M --> Q{"A ka bast<br/>për të paguar?"}
    Q -- "Jo" --> A{"forca ≥ pragu i bastit<br/>ose blof?"}
    A -- "Po" --> BET["VË<br/>⅓, ½, ⅔ ose 1 pot"]
    A -- "Jo" --> CHK["KALO"]
    Q -- "Po" --> PO["Pot odds =<br/>për të paguar / (poti + për të paguar)"]
    PO --> R{"dorë shumë e fortë<br/>(> 0.78)?"}
    R -- "Po" --> RAISE["NGRE"]
    R -- "Jo" --> N{"forca ≥ gjasat e nevojshme?"}
    N -- "Po" --> CALL["BARAZO"]
    N -- "Jo" --> CUR{"kureshtje?<br/>(rrallë)"}
    CUR -- "Po" --> CALL
    CUR -- "Jo" --> FOLD["HIQ DORË"]
    BET & CHK & RAISE & CALL & FOLD --> LEGAL["Legal(): kontrolli i rregullave<br/>bot-i s'bën dot lëvizje të palejuar"]
```

**Forca e dorës** llogaritet vetëm nga dy letrat e botit dhe letrat në mes: p.sh. një çift i lartë me letrën e vet vlen ~0.6–0.7, një çift që është vetëm në tavolinë vlen 0.16, një full 0.96. **Boti nuk i sheh kurrë letrat e tua.**

Në turne, kundërshtarët e qyteteve të fundit kanë më shumë blof, më pak zhurmë dhe më shumë lekë në fillim, prandaj janë më të vështirë.

### 📊 Si llogariten gjasat (Monte Carlo)

Nuk ka formulë të thjeshtë për "sa gjasa kam të fitoj kundër tre lojtarëve me letra të panjohura". Prandaj loja e **simulon**:

```mermaid
flowchart LR
    A["Letrat e mia +<br/>letrat në mes"] --> B["Pakoja pa këto letra<br/>(letrat e panjohura)"]
    B --> C["Përzie dhe shpërndaj<br/>rastësisht:<br/>• letrat që mungojnë në mes<br/>• 2 letra për çdo kundërshtar"]
    C --> D["HandEvaluator:<br/>kush fiton?"]
    D --> E["Numëro:<br/>fitore = 1<br/>barazim = pjesë"]
    E -- "përsërit 400 herë" --> C
    E --> F["Gjasat =<br/>fitore / 400"]
```

Me 400 simulime gabimi është rreth ±2.5%, mjaft i saktë për një vendim, dhe mjaft i shpejtë sa të llogaritet pa u ndier në shfletues. Rezultati ruhet derisa të ndryshojë diçka në tavolinë, që të mos rillogaritet në çdo kuadër.

### 🃏 Si vlerësohet një dorë

`HandEvaluator` merr 5 deri në 7 letra dhe kthen **një numër të vetëm**. Sa më i madh numri, aq më e mirë dora. Kështu krahasimi i duarve bëhet me një `>` të thjeshtë.

```
 bit:   23 ... 20 | 19..16 | 15..12 | 11..8 | 7..4 | 3..0
        kategoria |  k0    |  k1    |  k2   |  k3  |  k4
        (0..8)    |  vlerat e letrave që zgjidhin barazimin
```

Shembull: **Full Mbretër mbi Treshe** → kategoria 6, k0 = 13 (K), k1 = 3. Çdo full me mbretër mund çdo full me dama, sepse k0 krahasohet para k1.

### 🗺️ Turneu dhe ruajtja

```mermaid
flowchart TD
    START(["Turi i plotë"]) --> SAVED{"Ka tur<br/>të ruajtur?"}
    SAVED -- "Po" --> ASK["Pyet: vazhdo apo fillo të ri?"]
    SAVED -- "Jo" --> ST["Qyteti 1 · 200 lekë"]
    ASK --> ST2["Qyteti i ruajtur · lekët e ruajtura"]
    ST & ST2 --> HAND["Luaj një dorë"]
    HAND --> SAVE["Ruaj: v1|qyteti|lekët në fillim|lekët tani<br/>PlayerPrefs → IndexedDB"]
    SAVE --> CHK{"Gjendja?"}
    CHK -- "lekët ≥ objektivi<br/>ose botët pa lekë" --> PASS["Qyteti u kalua"]
    CHK -- "ti pa lekë" --> FAIL["Provo përsëri këtë qytet<br/>(me lekët që solle)"]
    CHK -- "vazhdon" --> HAND
    PASS --> LAST{"Ulqini?"}
    LAST -- "Jo" --> NEXT["Qyteti tjetër<br/>lekët e tua vijnë me ty<br/>botët të rinj"] --> HAND
    LAST -- "Po" --> WIN(["🏆 Kampion"])
    FAIL --> HAND
```

Objektivat janë kalibruar me **2 000 ture të simuluara**, me një bot në vendin e lojtarit: 55–81% e provave e kalojnë një qytet, me 9–21 duar për provë.

### 🌐 Nga kodi te shfletuesi

```mermaid
flowchart LR
    A["C# (Core + View3D)"] --> B["Unity 6<br/>IL2CPP"]
    B --> C["C++"] --> D["WebAssembly<br/>+ Gzip"]
    D --> E["tools/deploy-webgl.ps1"]
    E --> F["dega gh-pages"]
    F --> G["GitHub Pages"]
    G --> H["Shfletuesi:<br/>loader-i shpaketon .gz,<br/>nis lojën"]
```

| Vendimi | Pse |
|---|---|
| **Pa server** | Çdo vizitor luan vetë. S'ka llogari, s'ka kosto, s'ka të dhëna personale. |
| **Dega `gh-pages` më vete** | Ndërtimi nuk rëndon historinë e `main`. |
| **Gzip + Decompression Fallback** | GitHub Pages nuk dërgon `Content-Encoding`, prandaj loader-i i shpaketon vetë skedarët. |
| **Pa threads** | Funksionon në çdo shfletues, pa header-a të veçantë sigurie. |
| **Gjithçka ndërtohet në runtime** | Dhoma, personazhet dhe ndërfaqja krijohen me kod, kështu skena është e vogël dhe ndryshimet bëhen në një vend. |

---

## 📋 Planifikimi në Trello

I gjithë planifikimi i zhvillimit, detyrat dhe ecuria e tyre mbahen në tabelën Trello:

<div align="center">

[![Hape tabelën në Trello](https://img.shields.io/badge/📋%20HAPE%20TABELËN-Trello-0052cc?style=for-the-badge&logo=trello&logoColor=white)](https://trello.com/b/XfBByyI2/poker-dhe-blackjack-zhv-i-lojerave)

**https://trello.com/b/XfBByyI2/poker-dhe-blackjack-zhv-i-lojerave**

</div>

Aty gjenden backlog-u (Epic → Feature → Task), detyrat sipas javëve dhe kush punon në çfarë.

---

## 💻 Zhvillimi

<details open>
<summary><b>Teknologjitë</b></summary>

| Fusha | Çfarë përdorim |
|---|---|
| Motori | Unity **6000.6.5f1** |
| Gjuha | **C#** (~2 200 rreshta në `Core`, ~11 400 në `View3D`) |
| Grafika | **URP** (Universal Render Pipeline) |
| Platforma | **WebGL** (IL2CPP → WebAssembly), faqe ngarkimi në shqip |
| Hyrja | Unity Input System |
| Testet | Unity Test Framework (NUnit, EditMode) |
| Modelet 3D | Blender (`Art/Characters`) + mesh-e të krijuara me kod |
| Fontet | Gelasio, Liberation Sans |
| Hostimi | GitHub Pages (dega `gh-pages`) |
</details>

<details>
<summary><b>Struktura e projektit</b></summary>

```
├── Demo 2.1/                  ← versioni aktual (projekti Unity)
│   ├── Assets/
│   │   ├── Scenes/            Demo.unity (skena kryesore)
│   │   ├── Scripts/
│   │   │   ├── Core/          rregullat: letrat, pakoja, vlerësuesi i duarve,
│   │   │   │                  gjasat (Monte Carlo), botët, Blackjack, mësimet, turneu
│   │   │   ├── View3D/        pamja 3D: tavolina, letrat, chips-at, personazhet, qytetet,
│   │   │   │                  menyja, HUD-i, pauza, efektet dhe tekstet shqip (Sq.cs)
│   │   │   └── UI/            pika e nisjes (DemoApp)
│   │   ├── Tests/EditMode/    testet automatike
│   │   ├── Editor/            komandat e ndërtimit (menyja "Demo")
│   │   ├── Resources/         fontet, muzika, materialet
│   │   └── WebGLTemplates/    faqja e ngarkimit në shqip
│   ├── Art/Characters/        modelet Blender
│   ├── docs/                  HOSTIMI.md, MESIME_HOSTIMI.md
│   ├── tools/                 skripte publikimi dhe testi në shfletues
│   └── TestResults/           rezultatet e testeve
├── Demo 2.0/                  versioni i mëparshëm
├── docs/screenshots/          pamjet e këtij README-je
├── PBT/                       dokumentimi i projektit
└── Trailer/                   traileri i lojës
```
</details>

<details>
<summary><b>Si hapet në Unity</b></summary>

1. Instalo **Unity Hub** dhe editorin **6000.6.5f1**, me modulin **WebGL Build Support**.
2. Klono repon:
   ```bash
   git clone https://github.com/nartgrapci-maker/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-.git
   ```
3. Unity Hub → **Add → Add project from disk** → zgjidh dosjen **`Demo 2.1`**.
4. Hap `Assets/Scenes/Demo.unity` dhe shtyp **Play**.
</details>

<details>
<summary><b>Publikimi në web</b></summary>

1. Unity: menyja **Demo → Ndërto për shfletues (WebGL)** (del te `Demo 2.1/Builds/WebGL/`).
2. Provo lokalisht: `npx http-server -p 8000 -c-1` brenda dosjes së ndërtimit.
3. Dërgo degën `gh-pages`: `tools/deploy-webgl.ps1 -Push`.

Hapat e plotë dhe rezerva në itch.io: [`Demo 2.1/docs/HOSTIMI.md`](Demo%202.1/docs/HOSTIMI.md). Mësimet nga hostimi: [`MESIME_HOSTIMI.md`](Demo%202.1/docs/MESIME_HOSTIMI.md).
</details>

<details>
<summary><b>Testimi</b></summary>

Testet automatike (`Demo 2.1/Assets/Tests/EditMode`) kontrollojnë logjikën në `Core/`:

| Testi | Çfarë siguron |
|---|---|
| `Deck_DealsFiftyTwoDistinctCards` | Pakoja jep 52 letra, asnjë e përsëritur. |
| `Evaluator_Ordering`, `Evaluator_NamesHands` | Duart renditen dhe emërtohen saktë. |
| `AllLevels_AreWellFormed` + zgjidhjet e niveleve | Çdo mësim është i ndërtuar mirë dhe ka zgjidhje. |
| `DuplicateCard_IsALevelDefect_NotAPlayerLoss` | Një gabim në të dhëna nuk ia ngarkon humbjen lojtarit. |
| `Sessions_NeverBreakTheRules` | Mijëra duar të simuluara, asnjë lëvizje e palejuar. |
| `BlindsRiseDuringASession`, `Session_EndsWhenSomeoneIsOut` | Bllindat rriten, seanca mbaron kur duhet. |
| `HumanPay_*` | Pagesat e çajit dhe cigares nuk e prishin dorën. |
| `Bots_AreNotPredictable` | Botët nuk luajnë gjithmonë njësoj. |
| `Blackjack_HittingOnSeventeen_Busts`, `BlackjackPay_KeepsTheBetCovered` | Rregullat dhe pagesat e Blackjack-ut. |

**Rezultati i fundit (2026-12-15): 23 / 23 kaluan.** Shih [`EditMode_2026-12-15.xml`](Demo%202.1/TestResults/EditMode_2026-12-15.xml).
Në Unity: **Window → General → Test Runner → EditMode → Run All**.

Ka edhe një **test qëndrueshmërie** në shfletues (`tools/soak-web.mjs`): luan vetë dorë pas dore dhe rifillon seancën, për të gjetur rrjedhje memorieje. Evidenca e testimit manual: `PBT/PBT9_Evidenca_Testimi_v5.xlsx`.
</details>

<details>
<summary><b>Dokumentimi i projektit</b></summary>

| Dokumenti | Përmbajtja |
|---|---|
| [`PBT/PBT-1.pdf`](PBT/PBT-1.pdf) | Zbulimi dhe përcaktimi i projektit |
| [`PBT/PBT_2_…_PLOTESUAR.docx`](PBT/PBT_2_Java_3_Lojerat_dhe_Shoqeria_PLOTESUAR.docx) | Lojërat dhe shoqëria |
| [`PBT/PBT_3.pdf`](PBT/PBT_3.pdf) | PBT 3 |
| [`PBT/PBT-4/`](PBT/PBT-4) | Demo e parë dhe rezultatet e testeve |
| [`PBT/Backlogu_Java5_Epic_Feature_Task.pdf`](PBT/Backlogu_Java5_Epic_Feature_Task.pdf) | Backlog-u: Epic, Feature, Task |
| [`PBT/pbt_6.pdf`](PBT/pbt_6.pdf) | PBT 6 |
| [`PBT/PBT9_Evidenca_Testimi_v5.xlsx`](PBT/PBT9_Evidenca_Testimi_v5.xlsx) | Evidenca e testimit |
| [`10-Week-Plan.docx`](10-Week-Plan.docx) | Plani 10-javor |
| [`Trailer/`](Trailer) | Traileri i lojës |

Planifikimi dhe detyrat: [tabela në Trello](https://trello.com/b/XfBByyI2/poker-dhe-blackjack-zhv-i-lojerave).
</details>

---

<div align="center">

### Gati për një dorë?

[![Luaj tani](https://img.shields.io/badge/▶%20LUAJ%20TANI-në%20shfletues-c9a24a?style=for-the-badge&labelColor=123d2a)](https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/)

<sub>Lekët në lojë nuk janë para të vërteta.</sub>

</div>
