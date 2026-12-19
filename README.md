# ♠♥ Poker Texas Hold'em & Blackjack ♣♦

**Projekt studentor në lëndën *Zhvillimi i Lojërave*.** Një lojë kartash 3D në shqip, me Texas Hold'em dhe Blackjack, kundërshtarë me personalitet dhe një turne nëpër qytetet shqiptare.

### 🎮 [Luaj online në shfletues](https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/)

> Versioni aktual: **Demo 2.1** · Motori: **Unity 6000.6.5f1** · Platforma: **WebGL** (shfletues, pa instalim)

---

## Përmbajtja

1. [Përshkrimi](#përshkrimi)
2. [Veçoritë](#veçoritë)
3. [Si luhet](#si-luhet)
4. [Teknologjitë](#teknologjitë)
5. [Struktura e projektit](#struktura-e-projektit)
6. [Si hapet në Unity](#si-hapet-në-unity)
7. [Publikimi në web](#publikimi-në-web)
8. [Testimi](#testimi)
9. [Dokumentet e lëndës (PBT)](#dokumentet-e-lëndës-pbt)
10. [Ekipi](#ekipi)

---

## Përshkrimi

Lojtari ulet në një tavolinë 3D dhe luan **Texas Hold'em** kundër tre kundërshtarëve kompjuterikë, ose **Blackjack** kundër krupierit. Poker-i e kthen në lojë problemin e **vendimmarrjes me informacion të paplotë**: lojtari nuk i sheh letrat e kundërshtarëve dhe duhet të lidhë probabilitetin, madhësinë e potit dhe rrezikun për të vendosur.

Loja është e tëra në shqip dhe ka atmosferë shqiptare: odë burrash, qytete si Shkodra dhe Berati, çaj në gotë dhe kundërshtarë me emra shqiptarë.

## Veçoritë

### Texas Hold'em
- Tavolinë me **4 lojtarë**: ti dhe tre botë. Butoni i dilerit rrotullohet dhe *blind*-et rriten çdo 4 duar.
- Veprimet klasike: **check, call, raise, fold**.
- **Vlerësuesi i duarve** zgjedh dorën më të mirë prej 5 letrash nga 7.
- **Mësime me nivele** (onboarding → sfidë → sfidë e avancuar) që shpjegojnë veprimet, kur je i mundur dhe *draws* kundër tre kundërshtarëve.

### Blackjack
- Çizme me **4 pako**. Krupieri qëndron në çdo 17, Blackjack paguan **3:2**.
- **Hit, Stand, Double Down**, me këshillë për lëvizjen e duhur.
- Dy mënyra: **Solo** (vetëm ti kundër krupierit) ose **Kundër botëve** (dy lojtarë të tjerë në tavolinë).

### Botë me personalitet
- Çdo bot ka profilin e vet: sa i ngushtë luan, sa agresiv është, sa shpesh blofon.
- Çdo dorë merr një "humor" të ri të rastësishëm dhe pak zhurmë në çdo vendim, kështu që loja e tij nuk lexohet nga një rregull i vetëm.
- Botët vendosin vetëm me letrat që mund të shohin. Nuk i shohin kurrë letrat e tua.

### Gjasat e fitores
- Gjatë dorës shfaqet **gjasa e fitores**, e llogaritur me **simulim Monte Carlo**: letrat e panjohura shpërndahen rastësisht qindra herë dhe numërohen fitoret.
- Mesazhe ndihmëse për *outs*, çmimin e *call*-it (*pot odds*) dhe në cilën rrugë (*flop, turn, river*) të kaloi kundërshtari.

### Turneu "Udhëtimi nëpër Shqipëri"
- **7 faza** sipas rrotës së qyteteve: **Oda e burrave → Shkodër → Berat → Prishtinë → Tiranë → Sarandë → Ulqin**.
- Në çdo fazë takon tre kundërshtarë të rinj, që luajnë më fort se faza e kaluar.
- Në **Turin e plotë** chips-at kalojnë nga harta në hartë, dhe faza kalohet kur arrin objektivin. Përparimi ruhet në shfletues dhe ofrohet përsëri në vizitën tjetër.

### Atmosfera
- Skena 3D me qytete, tym, çaj dhe cigare si "zakone" në tavolinë.
- Ekran ngarkimi dhe ndërfaqe në shqip, muzikë dhe ekran i plotë.

## Si luhet

1. Hap [lojën online](https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/) dhe prit ngarkimin (herën e parë zgjat pak më shumë).
2. Kliko një herë që të nisë zëri.
3. Në menynë kryesore zgjidh:
   - **POKER TEXAS HOLD'EM**: zgjidh qytetin në rrotë, një mësim ose **Turin e plotë**.
   - **BLACKJACK**: zgjidh **Solo** ose **Kundër botëve**.
4. Luaj me butonat në ekran.

| Kontrolli | Veprimi |
|---|---|
| Miu | Butonat e lojës |
| Shigjetat / **W A S D** (ose **Q E**) | Shiko përreth tavolinës |
| **C** ose **Home** | Kthe shikimin në qendër |
| **Tab** / **Shift+Tab** | Kalo nga një buton te tjetri |
| **Esc** / butoni **Menu** | Pauza |
| Butoni lart djathtas | Ekran i plotë |

## Teknologjitë

| Fusha | Çfarë përdorëm |
|---|---|
| Motori | Unity **6000.6.5f1** |
| Gjuha | **C#** |
| Grafika | **URP** (Universal Render Pipeline) |
| Platforma | **WebGL** (IL2CPP → WebAssembly), shabllon ngarkimi në shqip |
| Hyrja | Unity Input System |
| Testet | Unity Test Framework (NUnit, EditMode) |
| Modelet 3D | Blender (`Art/Characters`) |
| Hostimi | GitHub Pages (dega `gh-pages`) |

## Struktura e projektit

```
├── Demo 2.1/                  ← versioni aktual (projekti Unity)
│   ├── Assets/
│   │   ├── Scenes/            Demo.unity (skena kryesore)
│   │   ├── Scripts/
│   │   │   ├── Core/          logjika e lojës, pa Unity: letrat, pakoja, vlerësuesi i duarve,
│   │   │   │                  gjasat (Monte Carlo), botët, Blackjack, mësimet, turneu
│   │   │   ├── View3D/        pamja 3D: tavolina, letrat, chips-at, avatarët, qytetet,
│   │   │   │                  menyja, HUD-i, pauza, efektet dhe tekstet në shqip (Sq.cs)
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
├── PBT/                       dokumentet e lëndës
├── Trailer/                   traileri i lojës
└── 10-Week-Plan.docx          plani 10-javor
```

`Core/` nuk varet nga pamja, prandaj rregullat e lojës testohen pa hapur skenën. `View3D/` vetëm i shfaq ato.

## Si hapet në Unity

1. Instalo **Unity Hub** dhe editorin **6000.6.5f1**, me modulin **WebGL Build Support**.
2. Klono repon:
   ```bash
   git clone https://github.com/nartgrapci-maker/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-.git
   ```
3. Në Unity Hub: **Add → Add project from disk** dhe zgjidh dosjen **`Demo 2.1`**.
4. Hap skenën `Assets/Scenes/Demo.unity` dhe shtyp **Play**.

## Publikimi në web

Loja publikohet si skedarë statikë në **GitHub Pages**, nga dega `gh-pages`. Shkurt:

1. Unity: menyja **Demo → Ndërto për shfletues (WebGL)** (rezultati te `Demo 2.1/Builds/WebGL/`).
2. Provo lokalisht me një server (`npx http-server -p 8000 -c-1`).
3. Përgatit dhe dërgo degën me `tools/deploy-webgl.ps1 -Push`.

Hapat e plotë, rezerva në itch.io dhe këshillat para prezantimit janë te [`Demo 2.1/docs/HOSTIMI.md`](Demo%202.1/docs/HOSTIMI.md). Mësimet nga hostimi janë te [`MESIME_HOSTIMI.md`](Demo%202.1/docs/MESIME_HOSTIMI.md).

## Testimi

Testet automatike janë te `Demo 2.1/Assets/Tests/EditMode` dhe kontrollojnë logjikën në `Core/`:

- pakoja jep 52 letra të ndryshme;
- vlerësuesi i rendit dhe i emërton saktë duart;
- çdo nivel mësimi është i ndërtuar mirë dhe ka zgjidhje;
- seancat e lojës së lirë nuk i shkelin kurrë rregullat, *blind*-et rriten dhe seanca mbaron kur dikush mbetet pa chips;
- botët nuk janë të parashikueshme;
- Blackjack: pagesat dhe *bust* me mbi 21.

**Rezultati i fundit (2026-12-15): 23 / 23 teste kaluan.** Shih [`TestResults/EditMode_2026-12-15.xml`](Demo%202.1/TestResults/EditMode_2026-12-15.xml).

Në Unity: **Window → General → Test Runner → EditMode → Run All**.

Ka edhe një test qëndrueshmërie në shfletues (`tools/soak-web.mjs`) që e luan lojën gjatë në një ndërtim diagnostikues. Evidenca e testimit manual është te `PBT/PBT9_Evidenca_Testimi_v5.xlsx`.

## Dokumentet e lëndës (PBT)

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

Ndarja e detyrave: [tabela në Trello](https://trello.com/b/XfBByyI2/poker-dhe-blackjack-zhv-i-lojerave).

## Ekipi

| Anëtari | Roli |
|---|---|
| **Nart Grapci** | Game Design, Architecture & Interaction |
| **Arlind Hyseni** | Logic, Algorithm & Software |
| **Enis Kraja** | QA & Project |

<sub>Rolet sipas dokumentit PBT 2. Roli QA & Project është ndërruar sipas javëve.</sub>

**Lënda:** Zhvillimi i Lojërave
**Profesori / Asistenti:** _plotëso_
**Universiteti:** _plotëso_
**Viti akademik:** _plotëso_

---

<sub>Projekt studentor, i krijuar për qëllime mësimore.</sub>
