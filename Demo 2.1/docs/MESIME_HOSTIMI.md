# Mësime nga hostimi: Poker dhe Blackjack në web

PBT, hapi 4 (para prezantimit të midterm-it). Data: 2026-12-08. Përditësuar: 2026-12-15.

**Loja është publike:** https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/

## Çfarë hostuam dhe si

- **Çfarë:** ndërtimi WebGL i lojës (Unity 6000.6.5f1, URP, IL2CPP → WebAssembly), me shabllon ngarkimi në shqip (`Assets/WebGLTemplates/Shqip`).
- **Si:** skedarë statikë në **GitHub Pages**, nga një degë më vete `gh-pages`. Rezerva është **itch.io** (draft ose me fjalëkalim). Hapat janë te [HOSTIMI.md](HOSTIMI.md).
- **Modeli:** çdo koleg hap linkun dhe luan seancën e vet në shfletuesin e vet. Nuk ka server, llogari apo tavolinë të përbashkët. E vetmja gjë që ruhet është **Turi i plotë** (poker dhe Blackjack), në vetë shfletuesin e lojtarit (shih pikën 8). Gjithçka tjetër jeton në memorien e faqes dhe fillon nga zero pas rifreskimit ose **Seancë e re**.
- **Cilësimet e ndërtimit** (`Demo > Ndërto për shfletues (WebGL)`): pa threads, Gzip + *Decompression Fallback* (GitHub Pages nuk dërgon `Content-Encoding`), *Data Caching* aktiv, dhe lista e shader-ave që përdorej edhe për desktop.

## Çfarë është provuar dhe çfarë jo

| Kontrolli | Statusi |
|---|---|
| Kompilimi i kodit të lojës me konstantet e editorit dhe me `UNITY_WEBGL` (dotnet + referencat e Unity) | U EKZEKUTUA: sukses |
| Kompilimi i `Assets/Editor/BuildDemo.cs` | U EKZEKUTUA: sukses |
| Testet EditMode në Unity (batchmode) | U EKZEKUTUA: 23/23 PASS |
| Ndërtimi WebGL, prova 1 | U EKZEKUTUA: DËSHTOI → BUG-04 |
| Ndërtimi WebGL, prova 2 (me `-lembind`) | U EKZEKUTUA: DËSHTOI, i njëjti gabim |
| Ndërtimi WebGL, prova 3 (pa `com.unity.ai.inference`) | U EKZEKUTUA: SUKSES. 12.0 MB e ngjeshur (23.1 MB e pangjeshur), 26 MB në disk |
| Testet EditMode pas heqjes së paketës | U EKZEKUTUA: 23/23 PASS |
| Ndërtimi WebGL, prova 4 (Gelasio + shiriti lart + ♫) | U EKZEKUTUA: SUKSES. 12.2 MB e ngjeshur. Të dy fontet Gelasio janë në raportin e ndërtimit (~145 KB secili) |
| Fontet brenda ndërtimit (nxjerrë nga `WebGL.data.unityweb`, lexuar `cmap`) | U EKZEKUTUA: fonti i ngulitur ka 332 shenja, pa ♫ ♠ ♥ ♣ ◆ › • – (BUG-11) |
| Ndërtimi WebGL, prova 5 (Liberation Sans e plotë + fallback) | U EKZEKUTUA: SUKSES. 12.7 MB e ngjeshur. Liberation Regular/Bold (~405 KB secili) dhe Gelasio në raport. Unity i mbajti lidhjet e fallback-ut |
| `index.html` i gjeneruar nga shablloni shqip (pa tokena `{{{ }}}` të mbetur) | U KONTROLLUA: në rregull |
| `tools/deploy-webgl.ps1 -Target itch` (zip me `index.html` në rrënjë dhe shtigje `/`) | U EKZEKUTUA: në rregull |
| `tools/deploy-webgl.ps1` për `gh-pages` | U EKZEKUTUA më 2026-12-08: dega `gh-pages` u dërgua në GitHub |
| `sh tools/headless3d/run.sh` | NUK U EKZEKUTUA: skripti nuk ekziston në repo (OBS-14) |
| Publikimi në GitHub Pages | U EKZEKUTUA: faqja hapet dhe loja ngarkohet (kontrolluar sërish më 2026-12-15) |
| Publikimi në itch.io | NUK U EKZEKUTUA (mbetet rezervë) |
| Loja në Chrome, me klikime të vërteta të miut: menuja, zgjedhja Solo / Kundër botëve, rrota e qyteteve, ndarja e letrave, pauza | U EKZEKUTUA më 2026-12-15: në rregull |
| Testet EditMode, 2026-12-15 | U EKZEKUTUA: 23/23 PASS |
| Testi i gjatë në Windows dhe në Chrome: 235 duar + 25 seanca të reja në secilin | U EKZEKUTUA më 2026-12-15: PASS pas rregullimit të BUG-12 |
| Memoria dhe shpejtësia në Chrome | U MATËN më 2026-12-15 (shih pikën 10) |
| Kontroll sigurie i repo-s dhe i faqes | U EKZEKUTUA më 2026-12-15 (shih pikën 11) |
| Firefox, Safari, Edge, telefona | NUK U EKZEKUTUA |
| Zëri (me vesh), Esc, ekrani i plotë dhe ndryshimi i madhësisë në shfletues | NUK U EKZEKUTUA |

## Problemet që gjetëm (simptoma, shkaku, rregullimi ose statusi)

### 1. Ndërtimi WebGL nuk lidhej (BUG-04)
- **Simptoma:** pas ~30 minutash, `Build Finished, Result: Failure`. `Builds/WebGL` mbeti vetëm me `WebGL.data.unityweb`, pa `index.html`.
- **Shkaku:** `wasm-ld: undefined symbol: _embind_register_class_function` (edhe `_emval_*`) te `bindings.cpp.o`. Ky objekt vjen nga `libAppUITextMateLib.a` e paketës `com.unity.dt.app-ui`, që e sjell `com.unity.ai.inference`. Lidhja e kësaj librarie është aktive për WebGL, por ndërtimi nuk e lidh embind-in. Loja nuk e përdor asnjërën nga këto paketa.
- **Prova e parë e rregullimit:** `-lembind` te argumentet e Emscripten. Argumenti arriti te komanda e lidhjes, por gabimi mbeti (prova 2, ~10 min). E hoqëm sërish që kodi të mos pretendojë një rregullim që nuk punon.
- **Rregullimi:** hoqëm `com.unity.ai.inference` nga `Packages/manifest.json` (me miratimin e ekipit). Sipas `packages-lock.json` ishte e vetmja paketë që sjell `com.unity.dt.app-ui`. Asnjë skript i lojës nuk e përdorte. Prova 3 e ndërtimit doli me sukses, dhe madhësia e pangjeshur ra nga 32.8 në 23.1 MB.
- **Mësimi:** paketat "vetëm për editorin" mund të sjellin kod native në ndërtim. Problemi doli vetëm kur provuam platformën e re.

### 2. Butoni "Dil nga aplikacioni" në shfletues (BUG-05)
- **Simptoma (e pritur nga kodi):** në pauzë ka buton "Dil" që thërret `Application.Quit()`. Në web kjo s'ka ku të dalë: me `webGLCloseOnQuit: 0` nuk ndodh asgjë, dhe butoni duket i prishur.
- **Rregullimi:** në `UNITY_WEBGL` butoni fshihet. Butonat e tjerë rreshtohen vetë. Desktopi nuk ndryshon.

### 3. Himni duhet të nisë pas klikimit të parë (BUG-06)
- **Shkaku:** muzika nisej te `Game3D.Open()`, para çdo veprimi të përdoruesit. Shfletuesit e bllokojnë zërin derisa përdoruesi të klikojë ose të shtypë një tast (*autoplay policy*).
- **Rregullimi:** në WebGL `ApplyMusic()` nuk e nis muzikën derisa të vijë klikimi, tasti ose prekja e parë. Atëherë himni nis nga fillimi. Shablloni e thotë këtë në ekranin e ngarkimit.

### 4. `Resources.LoadAll("")` në fillim (BUG-07)
- **Shkaku:** për të gjetur himnin, `Music.Anthem` ngarkonte **çdo** asset në çdo dosje `Resources` (5 modele FBX karakteresh, props, materiale, tekstura), edhe kur himni ishte te `Resources/Music`.
- **Rregullimi:** `LoadAll("")` thirret vetëm nëse `Music/` nuk ka himn. Zgjedhja e klipit mbetet e njëjtë.

### 4b. Teksti lëvizte në faqe: fonti serif nga sistemi (BUG-08)
- **Simptoma (e raportuar nga ekipi pas provës në sit):** pozicioni i tekstit ndryshon kur luhet në web.
- **Shkaku:** titujt (banderola "POKER TEXAS HOLD'EM & BLACKJACK", 54 px, dhe 9 tituj të tjerë) përdorin `Font.CreateDynamicFontFromOSFont("Georgia", ...)`. Sipas manualit të Unity, WebGL nuk ka qasje te fontet e kompjuterit: çdo font, edhe varianti bold, duhet të jetë në projekt. Në shfletues tituj të njëjtë vizatoheshin me tjetër font, me tjetër gjerësi, prandaj teksti i qendërzuar dhe i mbështjellë zhvendosej.
- **Rregullimi:** vetëm në WebGL, `Serif` merr **Gelasio** (`Assets/Resources/Fonts`, Regular + Bold, licenca SIL OFL te `Gelasio-OFL.txt`). Gelasio është vizatuar me matjet e Georgia-s, kështu që gjerësitë dhe ndarja e rreshtave mbeten si në desktop. Desktopi vazhdon me Georgia-n e sistemit.
- **Çfarë u pa në shfletues (pamja nga ekrani e ekipit, ndërtimi i vjetër):** rreshtat e titujve vizatoheshin njëri mbi tjetrin ("POKER TEXAS HOLD'EM" mbi "& BLACKJACK", "POKER/TEXAS/HOLD'EM" në kartë). Fonti i kërkuar nga sistemi nuk ekzistonte, kështu që lartësia e rreshtit u shemb.

### 4e. Simbolet mungonin në shfletues: ♫ ♠ ♥ ♣ › • – (BUG-11)
- **Simptoma (pamja nga ekrani):** rrethi i zërit poshtë-djathtas bosh, hapësirë bosh në vend të ♠♥♣ mbi banderolë, "LUAJ" pa "›".
- **Mësimi kryesor:** një provë në editor (`Font.HasCharacter`) tha që fonti i ka të gjitha simbolet. Kjo ishte **e gabuar**, sepse në editor fonti mbështetet te Arial i Windows-it (`fontNames=Arial`). E vërteta u gjet duke nxjerrë fontin nga vetë ndërtimi (`WebGL.data.unityweb`, gzip) dhe duke lexuar tabelën `cmap`: **Liberation Sans me vetëm 332 shenja**, pa ♫ ♪ ♠ ♥ ♣ ◆ › • –.
- **Rregullimi (vetëm WebGL):** `Mats.Font` merr **Liberation Sans të plotë** (`Resources/Fonts`, 2327 shenja, SIL OFL). Është e njëjta familje, kështu që shkronjat dhe gjerësitë nuk ndryshojnë. Gelasio ka Liberation Sans si *fallback* në importues, për ♠ ♥ te titujt e kartës së ndihmës. ◆ nuk është në asnjërin font, kështu që në web zbukurimi bëhet ♦.

### 4f. Faqja e vjetër nga cache (OBS-16)
- Pamja nga ekrani ishte nga **ndërtimi i vjetër** ("Ekran i plotë" ende poshtë-djathtas). `npx http-server` dërgon `Cache-Control: max-age=3600` si parazgjedhje, kështu që shfletuesi mban skedarët e vjetër një orë. Udhëzimi tani përdor `-c-1` dhe Ctrl+F5.

### 4c. Butoni "Ekran i plotë" mbulonte butonin e zërit (BUG-09)
- **Shkaku:** versioni i parë i shabllonit (i bërë në këtë hap) e vendoste butonin HTML në këndin poshtë-djathtas, mbi butonin ♫ të lojës (95.5% × 7.5%). Edhe këndi lart-djathtas është i zënë në lojë (paneli i këshillave, butoni "Kthehu" i rrotës së qyteteve).
- **Rregullimi:** shiriti i faqes (36 px) qëndron **mbi** canvas-in, me titullin majtas dhe "Ekran i plotë" djathtas. Canvas-i merr pjesën tjetër të dritares, dhe asnjë kontroll i faqes nuk bie mbi lojë. Në ekran të plotë shfaqet vetëm canvas-i.

### 4d. Klikimi i parë te ♫ e fikte zërin (BUG-10)
- **Shkaku:** para klikimit të parë faqja hesht, por ikona tregon ♫ pa vijë ("ndezur"). Kush s'dëgjon gjë klikon ♫. Ai klik e zgjon zërin, por njëkohësisht ekzekuton `ToggleMute()` dhe muzika fiket sërish.
- **Rregullimi:** në WebGL klikimi që zgjon zërin vetëm e nis muzikën (`AudioJustUnlocked()` te `ToggleMute` dhe `ToggleMusic`). Klikimet e tjera punojnë si më parë.

### 5. Himni dy herë në ndërtim (OBS-10)
- `Assets/Resources/Music/himni.ogg` dhe `himni.ogg.ogg` janë identikë (i njëjti MD5, 1.16 MB secili). Gjithçka në `Resources` hyn në ndërtim, kështu që shkarkohen dy herë.
- **Statusi:** OPEN. Fshije `himni.ogg.ogg` nga Unity (Project window). Mbetet për t'u bërë: kursen ~1.2 MB shkarkim.

### 6. Shirita (stripping) të IL2CPP dhe refleksioni (OBS-11, rrezik i parandaluar)
- Kodi gjen `InputSystemUIInputModule` me `Type.GetType`, dhe cilësimet e URP-së me `PropertyInfo`. Në WebGL kodi kalon gjithmonë nga IL2CPP me *code stripping*. Nëse moduli hiqet, asnjë buton UI nuk klikohet.
- **Statusi:** shtuam `Assets/link.xml` që i ruan këto tipe. Problemi **nuk** u pa në praktikë. Më 2026-12-15 butonat u klikuan në Chrome dhe punojnë.

### 7. Shikimi me tastierë / me butonin e djathtë është i çaktivizuar (OBS-12)
- `ProjectSettings: activeInputHandler: 1` (vetëm Input System), por `ReadLookInput()` është brenda `#if ENABLE_LEGACY_INPUT_MANAGER`. Shigjetat, WASD dhe butoni i djathtë nuk kompilohen fare, as në desktop. Tërheqja me miun (LookPad) funksionon, dhe UI-ja premton vetëm atë.
- **Statusi:** OPEN, i dokumentuar. Nuk e ndryshuam që të mos ndryshojë sjellja në desktop. Në web butoni i djathtë mund të hapë edhe menunë e shfletuesit.

### 8. Seancat (izolimi i gjendjes)
- Nuk kishte mënyrë për të nisur nga zero pa rifreskuar faqen. Shtuam **Seancë e re** te karta e pauzës (Esc ose butoni *Menu*). Ajo tregon përmbledhjen (duar poker/blackjack, rezultati neto në lekë), pastaj mbyll `Game3D` dhe hap një të ri. Kështu çdo fushë e instancës (stack, bllinda, botë, zakone, ditar, statistika) rikrijohet.
- Gjetëm statiket e ndryshueshme: `AvatarView.People/Panels/ActivePerson` (mbushen çdo frame), `Smoke.Live` (pastrohet te `Close`), `Gfx` (kthehet te `Restore`), cache-t e materialeve dhe teksturave (asete që s'ndryshojnë, kontrollohen për `null`). Core (`PokerDemo.Core`) nuk ka gjendje statike që ndryshon.
- Dy rrjedhje që do të shfaqeshin **vetëm** me rinisjen u rregulluan para se të ndodhnin: kamera e etiketave mbetej në `cameraStack` të kamerës së skenës, dhe `VolumeProfile` i krijuar në kod nuk shkatërrohej.
- **Ruajtja:** Turi i plotë ruhet me `PlayerPrefs` (në web: IndexedDB i shfletuesit) kur nis një hartë dhe pas çdo dore. Herën tjetër loja pyet nëse do ta vazhdosh. Pokeri, Blackjack-u Solo dhe Blackjack-u Kundër botëve kanë secili ruajtjen e vet. Ruhen harta dhe lekët (te Blackjack-u me botë edhe lekët e botëve). Loja e lirë nuk ruhet. Ruajtja humbet nëse lojtari fshin të dhënat e faqes, dhe nuk kalon në një shfletues apo kompjuter tjetër.
- **Rrjedhja që doli nga testi i gjatë (BUG-12):** çdo **Seancë e re** linte në memorie teksturat, modelet dhe materialet e seancës së vjetër. U rregullua.
- **Shënim për editorin:** `EnterPlayModeOptions = 3` (pa *domain reload*), kështu që statiket mbeten mes dy Play-ve në editor. Cache-t e kontrollojnë këtë. Nuk gjetëm defekt (OBS-13).

### 9. Gjendja e repo-s (OBS-15)
- `.gitignore` është emërtuar saktë (`.gitignore`, jo `.gitignore.txt`) dhe ka `*.slnx` dhe `[Bb]uilds/`, si në `HEAD` ashtu edhe në kopjen lokale.
- `Demo 2.1` hyri në git më 2026-12-08 (commit `39f59515`). Fshirja lokale e `Demo 2.0` nuk është ende në commit, prandaj në GitHub duken të dyja dosjet.

### 10. Sa memorie (RAM) kërkon loja
Matur më 2026-12-15 me ndërtimin publik në Chrome, dritare 1280 × 757, laptop me RTX 4060 dhe 16 GB RAM.

| Çfarë | Sa |
|---|---|
| Gjithë Chrome-i me lojën hapur (asnjë skedë tjetër) | 0.61–0.69 GB RAM |
| Memoria e kartës grafike | ~0.2 GB. Në laptopët pa kartë më vete merret nga RAM-i |
| **Gjithsej në një laptop pa kartë grafike më vete** (shuma e dyjave, e llogaritur, jo e matur) | **~0.9 GB** |
| Shpejtësia në tavolinë | ~140 fps në RTX 4060 |
| Shkarkimi i parë | ~27 MB |

- Memoria e matur brenda lojës në Chrome nuk u rrit gjatë lojës së gjatë: +0.5 MB në 70 duar, 0 MB në 20 seanca të reja.
- Përfundimi: sipas këtyre matjeve, 8 GB RAM mjaftojnë lirshëm dhe 6 GB mjaftojnë nëse nuk ka shumë skeda të tjera hapur.
- Në karta të dobëta loja i ul vetë hijet, cilësinë dhe rezolucionin. **Nuk e kemi provuar në një laptop me 6 ose 8 GB apo me grafikë Intel/AMD të integruar.** Atje kufiri pritet të jetë shpejtësia e grafikës, jo RAM-i.

### 11. Kontrolli i sigurisë
- Test i plotë penetrimi nuk duhet: loja nuk ka server, llogari, bazë të dhënash apo pagesa. U bë një kontroll i shkurtër mbi repo-n dhe faqen tonë.
- Nuk u gjetën fjalëkalime apo çelësa në skedarët e ndjekur dhe në historinë e git-it. Faqja përdor HTTPS, loja lidhet vetëm me `github.io` dhe nuk vendos cookie.
- **U rregullua (BUG-13):** një ruajtje e ndryshuar me dorë mund të prishte llogaritjen e lekëve.
- Lojtari mund ta ndryshojë ruajtjen e vet. Kjo prek vetëm lojën e tij, prandaj e pranojmë.
- Repo-ja publike tregon email-et e commit-eve, emra përdoruesish të Windows-it në disa log-e dhe dokumentet e PBT-së.

### Gjëra të kontrolluara pa problem
- Asnjë `System.Threading`, `Task` apo `async` në kod. Qasje në skedarë ka vetëm te `Game3D.DevShots`, që niset vetëm me argumentin `-devshots` (nuk ekziston në web).
- Nuk përdoret *pointer lock* (`Cursor.lockState`). Shikimi bëhet me tërheqje, që funksionon njësoj në shfletues.
- Canvas-i mbush dritaren. Unity ndjek madhësinë e tij, kështu që ndryshimi i madhësisë s'ka nevojë për kod.
- Esc: në ekran të plotë, shfletuesi e merr Esc-in për të dalë nga ekrani i plotë. Pauza hapet me butonin **Menu** (provuar në Chrome më 2026-12-15). Vetë Esc-i nuk është provuar.

## Çfarë do të bënim ndryshe
1. Do të provonim një ndërtim WebGL **që në javën e parë**, jo para prezantimit. BUG-04 do të kishte dalë menjëherë.
2. Do të shtonim paketa vetëm kur loja i përdor. Paketat AI në `manifest.json` nuk shërbejnë në lojë, por e prishën ndërtimin.
3. Do ta mbanim skriptin e kontrollit headless në repo, bashkë me lojën, që ta ekzekutojë kushdo.
4. Do t'i bënim commit riemërtimit të dosjes menjëherë. Përndryshe historia dhe puna e re mbeten jashtë git-it.
5. Do t'i kontrollonim asetet në `Resources` (dyfishime, skedarë `.txt`), sepse gjithçka atje hyn në ndërtim.

## Pyetje për diskutim në klasë
1. Pse funksionon ndërtimi për Windows, por jo ai për WebGL, me të njëjtin kod? Cilat pjesë të zinxhirit (Mono/IL2CPP, Emscripten) ndryshojnë?
2. Kur një paketë editor-i prish ndërtimin e lojës: e heqim paketën apo e rregullojmë ndërtimin (`-lembind`)? Çfarë kushton secila?
3. *Autoplay policy* e detyron lojën të presë klikimin. A është kjo e mirë për përdoruesin? Si do ta trajtonit në një lojë ku zëri është mekanikë kryesore?
4. "Pa gjendje statike mes seancave": si e provojmë këtë me teste automatike dhe jo vetëm me lexim kodi?
5. GitHub Pages kërkon repo publike në planin falas. Çfarë rreziqesh sjell kjo për një projekt studentor (kodi, asetet, të dhënat personale)?
6. Pse vendosëm degë `gh-pages` dhe jo dosje `docs/` në `main`? Kur do të ishte më e mirë zgjidhja tjetër?
7. Çfarë duhet të masim në shfletues para prezantimit (koha e ngarkimit të parë, FPS, memoria), dhe me çfarë mjetesh?
8. Si e ndajmë një problem të vërtetuar (BUG) nga një rrezik i parandaluar (OBS-11) në raportin e testimit?

## Hyrjet për PBT 9 (Bug Backlog / Fix Evidence)

Formati: ID · Hapat e riprodhimit · Expected · Actual · Shkaku · Fix · Retest.

**BUG-04 · Ndërtimi WebGL dështon në lidhje (wasm-ld)**
- Hapat: Unity 6000.6.5f1, `Unity.exe -batchmode -quit -projectPath "Demo 2.1" -executeMethod BuildDemo.BuildWebGL`
- Expected: `Builds/WebGL/index.html` + `Build/`, Result: Succeeded
- Actual: `Build Finished, Result: Failure`. `wasm-ld: error: ... GameAssembly.a(bindings.cpp.o): undefined symbol: _embind_register_class_function` (+ `_emval_*`)
- Shkaku: `libAppUITextMateLib.a` (com.unity.dt.app-ui ← com.unity.ai.inference) kërkon embind
- Fix i provuar: `-lembind` te `PlayerSettings.WebGL.emscriptenArgs` → Retest 2026-12-08 15:20: FAIL (i njëjti gabim). U kthye mbrapsht.
- Fix: u hoq `com.unity.ai.inference` nga `Packages/manifest.json` (e vetmja që sjell `com.unity.dt.app-ui`)
- Retest 2026-12-08 15:31: PASS. `Build Finished, Result: Success`, 12.0 MB e ngjeshur. EditMode 23/23 PASS. Loja në Chrome 2026-12-15: PASS. Statusi: FIXED

**BUG-05 · Butoni "Dil nga aplikacioni" nuk bën asgjë në shfletues**
- Hapat: ndërtim WebGL → hap lojën → Esc/Menu → "Dil nga aplikacioni"
- Expected: asnjë buton që s'funksionon
- Actual (nga leximi i kodit): `Application.Quit()` me `webGLCloseOnQuit: 0` → asnjë efekt
- Shkaku: butoni ishte bërë për desktop
- Fix: `#if UNITY_WEBGL && !UNITY_EDITOR` fsheh butonin (`Game3D.Pause.cs`)
- Retest 2026-12-15 në Chrome: PASS (karta e pauzës nuk e ka më butonin "Dil")

**BUG-06 · Muzika/himni nis para klikimit të parë**
- Hapat: hap lojën në shfletues, mos kliko
- Expected: himni nis në klikimin e parë, nga fillimi
- Actual (nga leximi i kodit): `_music.Play()` thirret te `Open()`. Shfletuesi e bllokon zërin para gjestit
- Shkaku: autoplay policy e shfletuesve
- Fix: `UnlockAudioOnFirstInput()` + `AudioAllowed` te `Game3D.cs` (vetëm WebGL)
- Retest: NOT RUN (duhet dëgjuar me vesh në shfletues). Kompilimi me `UNITY_WEBGL`: PASS

**BUG-07 · `Resources.LoadAll("")` ngarkon gjithë Resources në fillim**
- Hapat: nis lojën. `Music.Anthem` thirret te `Game3D.Open()`
- Expected: ngarkohet vetëm audio
- Actual: thirrej `Resources.LoadAll<AudioClip>("")` edhe kur himni gjendej te `Music/`
- Shkaku: kërkimi bënte gjithmonë edhe rrënjën e Resources
- Fix: rrënja kërkohet vetëm nëse `Music/` s'ka himn (`Theme.cs`, `Music.Anthem`)
- Retest: EditMode 23/23 PASS (nuk e mbulojnë këtë rrugë). Koha e nisjes NOT RUN (pa matje)

**BUG-08 · Teksti i titujve zhvendoset në shfletues**
- Hapat: hap lojën në sit (WebGL) → menuja kryesore → krahaso banderolën dhe titujt me versionin desktop
- Expected: tekst në të njëjtin pozicion dhe me të njëjtën gjerësi si në desktop
- Actual (raportuar nga ekipi): pozicioni i tekstit ndryshon
- Shkaku: `Serif` = `Font.CreateDynamicFontFromOSFont("Georgia", ...)`. WebGL nuk ka fonte sistemi
- Fix: në WebGL `Resources.Load<Font>("Fonts/Gelasio-Regular")` (metrikë e Georgia-s, OFL), me Bold pranë (`Game3D.Menu.cs`)
- Retest 2026-12-15 në Chrome: PASS (titujt nuk mbivendosen, rreshtat ndahen si në desktop)

**BUG-09 · "Ekran i plotë" mbulon butonin ♫ (i futur nga shablloni i parë)**
- Hapat: hap faqen → shiko këndin poshtë-djathtas
- Expected: butoni ♫ i lojës i dukshëm dhe i klikueshëm
- Actual: butoni HTML `#full` (right/bottom 10px) qëndronte sipër tij
- Fix: shirit 36 px mbi canvas me "Ekran i plotë" djathtas. Canvas-i nën të (`Assets/WebGLTemplates/Shqip/index.html`)
- Retest 2026-12-15 në Chrome: PASS (butoni ♫ është i lirë, "Ekran i plotë" është në shiritin lart)

**BUG-10 · Klikimi i parë te ♫ (ose "Muzika") e fik zërin në vend që ta ndezë**
- Hapat: hap faqen, mos kliko gjë → kliko ♫
- Expected: himni nis
- Actual (nga leximi i kodit): klikimi zgjon zërin dhe njëkohësisht ekzekuton `ToggleMute()` → e heshtur
- Fix: `AudioJustUnlocked()` (vetëm WebGL) e kthen klikimin e parë në "nis zërin"
- Retest: kompilimi me `UNITY_WEBGL` PASS. Në shfletues: NOT RUN (duhet dëgjuar me vesh)

**BUG-11 · Simbolet e UI-së mungojnë në shfletues**
- Hapat: hap lojën në sit → menuja kryesore → shiko butonin e zërit (poshtë-djathtas), mbi banderolë, "LUAJ ›"
- Expected: ♫, ♠♥♣, ›
- Actual (pamje nga ekrani): rreth bosh, hapësirë bosh, "LUAJ" pa shigjetë
- Shkaku: fonti i ngulitur `LegacyRuntime` në ndërtim = Liberation Sans me 332 shenja (u verifikua nga `cmap` brenda `WebGL.data.unityweb`). Në desktop mungesat i plotëson OS-i
- Fix: në WebGL `Mats.Font` = Liberation Sans e plotë. Gelasio → fallback Liberation Sans. ◆ → ♦ (`ViewKit.cs`, `Game3D.Menu.cs`, `.meta` e fonteve)
- Retest 2026-12-15 në Chrome: PASS (♫, ♠ ♥ ♣ dhe › duken)

**BUG-12 · Çdo "Seancë e re" lë memorie të zënë**
- Hapat: `-devsoak` në Windows ose `node tools/soak-web.mjs` në Chrome (luan vetë duar, pastaj hap 25 seanca të reja)
- Expected: numri i teksturave, modeleve dhe materialeve nuk rritet nga një seancë në tjetrën
- Actual: +1 teksturë, +25 modele dhe +25 materiale për çdo seancë
- Shkaku: Unity nuk i liron vetë asetet e krijuara në kod, dhe pastrimi bëhej vetëm kur ndërrohej harta. Veç kësaj, tekstura e qiellit krijohej sërish në çdo seancë, por materiali i saj mbahej përgjithmonë
- Fix: `Resources.UnloadUnusedAssets()` para seancës së re (`DemoApp.cs`), dhe një cache e përbashkët për qiellin (`Game3D.Atmosphere.cs`)
- Retest 2026-12-15: PASS në Windows dhe në Chrome, 0 rritje në 20 seanca. Statusi: FIXED

**BUG-13 · Një ruajtje e ndryshuar me dorë mund të prishë lekët**
- Hapat: ndrysho vlerën e ruajtur të turit në një numër shumë të madh → vazhdo turin
- Expected: ruajtja e pavlefshme refuzohet
- Actual (nga leximi i kodit): numri pranohej dhe llogaritjet e lekëve mund të kalonin kufirin e `int`
- Fix: `TourProgress.TryDecode` refuzon çdo vlerë mbi 1 000 000 lekë
- Retest 2026-12-15: PASS në një kontroll të veçantë të Core (jo në testet EditMode, jo në shfletues). Statusi: FIXED

**BUG-14 · Emri i lojtarit majtas fshihet pas panelit në tur**
- Hapat: Blackjack → Kundër botëve → Turi i plotë → shiko lojtarin majtas
- Expected: emri dhe lekët duken
- Actual: emri vizatohej nën panelin e informacionit
- Shkaku: emri shtyhej poshtë nga shiriti i objektivit dhe binte te paneli nën të
- Fix: dy panelet llogariten si një (`CollectPanels`, `Game3D.Hud.cs`)
- Retest 2026-12-15 në Chrome: PASS. Statusi: FIXED

**BUG-15 · Përqindja e ngarkimit mbetet 0%**
- Hapat: hap faqen me cache të zbrazët → shiko tekstin "Duke u ngarkuar loja..."
- Expected: numri rritet bashkë me shiritin
- Actual: shiriti lëviz, teksti mbetet 0%. As mesazhet e gabimit nuk shfaqeshin
- Shkaku: variabla quhej `status`, që në shfletues është `window.status` (gjithmonë tekst i thjeshtë)
- Fix: u riemërtua `statusLine` (`Assets/WebGLTemplates/Shqip/index.html`)
- Retest 2026-12-15 në Chrome me lidhje të ngadalësuar: PASS (0% deri 89%, pastaj loja hapet). Statusi: FIXED

**BUG-16 · Turi i Blackjack-ut nuk ruhej**
- Hapat: Blackjack → Turi i plotë → luaj një raund → rifresko faqen → Turi i plotë
- Expected: loja pyet nëse do ta vazhdosh turin
- Actual: turi niste nga e para. Ruajtja ishte bërë vetëm për pokerin
- Fix: ruajtje më vete për Solo dhe për Kundër botëve (`TourProgress.cs`, `Game3D.Tour.cs`)
- Retest 2026-12-15 në Chrome, Kundër botëve: PASS (190 lekë dhe lekët e botëve u kthyen pas rifreskimit). Solo: vetëm në simulim (6000 ture), jo me klikime. Statusi: FIXED

**BUG-17 · Tavolina dhe lojtarët mungojnë në një ndërtim WebGL**
- Hapat: ndërto për Windows → menjëherë pas tij ndërto WebGL nga rreshti i komandës, pa `-buildTarget WebGL`
- Expected: pamja e njëjtë si në desktop
- Actual: ndërtimi del me sukses, por tavolina, njerëzit dhe shtëpitë nuk duken
- Shkaku: kur editori është te një platformë tjetër, ndërtimi heq variante të shader-it URP Lit që i duhen lojës (384 në vend të 576)
- Fix: `BuildDemo` nuk ndërton nëse platforma aktive nuk është ajo e kërkuar
- Retest 2026-12-15: PASS. Pa `-buildTarget` ndërtimi ndalet me mesazh. Me të, menjëherë pas një ndërtimi për Windows: 576 variante dhe pamja e plotë në Chrome. Statusi: FIXED

**OBS-16 · `http-server` mban skedarët e vjetër një orë** (`Cache-Control: max-age=3600`). Pas ndërtimit të ri shihet faqja e vjetër. Zgjidhja: `npx http-server -c-1` + Ctrl+F5.

**OBS-10 · Himni i dyfishuar në Resources**: `himni.ogg` = `himni.ogg.ogg` (MD5 `8d9f21336bf64df410cbedbdcaca297b`). Statusi: OPEN. Fshije kopjen në Unity.

**OBS-11 · Stripping i IL2CPP mund të heqë tipet që gjenden me refleksion**: rrezik. Mbrojtja është `Assets/link.xml`. Retest 2026-12-15 në Chrome: PASS (butonat klikohen).

**OBS-12 · Shikimi me tastierë/butonin e djathtë s'kompilohet** (`activeInputHandler: 1` vs `#if ENABLE_LEGACY_INPUT_MANAGER`). Statusi: OPEN (prek edhe desktopin).

**OBS-13 · Domain reload i çaktivizuar në editor**: statiket mbeten mes Play-ve. Cache-t kontrollojnë `null`. Nuk u gjet defekt.

**OBS-14 · `tools/headless3d/run.sh` mungon** në repo dhe në historinë e git-it. Kontrolli "ALL OK" nuk mund të ekzekutohej. Në vend të tij u ekzekutuan testet EditMode (23/23). Shënim: fleta PBT9 përmend 28 teste (me `Pbt9BugTests`), por në `Assets/Tests/EditMode` janë vetëm 23.

**OBS-15 · Riemërtimi `Demo 2.0` → `Demo 2.1`**: `Demo 2.1` është në git që nga 2026-12-08. Fshirja e `Demo 2.0` mbetet pa commit. Statusi: PJESËRISHT.

**OBS-17 · Mesazhe në konsolën e shfletuesit**: `Can't add component because class 'MeshCollider' doesn't exist!`. Loja nuk përdor fizikë, prandaj këto klasa nuk hyjnë në ndërtim dhe kodi i heq gjithsesi. Nuk prek lojën. Statusi: OPEN, i pranuar.
