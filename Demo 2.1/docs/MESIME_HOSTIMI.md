# Mësime nga hostimi: Poker dhe Blackjack në web

PBT, hapi 4 (para prezantimit të midterm-it). Data: 2026-12-08.

## Çfarë hostuam dhe si

- **Çfarë:** ndërtimi WebGL i lojës (Unity 6000.6.5f1, URP, IL2CPP → WebAssembly), me shabllon ngarkimi në shqip (`Assets/WebGLTemplates/Shqip`).
- **Si:** skedarë statikë në **GitHub Pages**, nga një degë më vete `gh-pages`. Rezerva është **itch.io** (draft ose me fjalëkalim). Hapat janë te [HOSTIMI.md](HOSTIMI.md).
- **Modeli:** çdo koleg hap linkun dhe luan seancën e vet në shfletuesin e vet. Nuk ka server, llogari, ruajtje apo tavolinë të përbashkët. Gjendja jeton vetëm në memorien e faqes. Rifreskimi i faqes ose **Seancë e re** fillon nga zero.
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
| `tools/deploy-webgl.ps1` për `gh-pages` (bën commit) | NUK U EKZEKUTUA (vetëm kontroll sintakse) |
| `sh tools/headless3d/run.sh` | NUK U EKZEKUTUA: skripti nuk ekziston në repo (OBS-14) |
| Loja në shfletues (Chrome/Edge/Firefox), zëri, Esc, ekrani i plotë, ndryshimi i madhësisë | NUK U EKZEKUTUA |
| Publikimi në GitHub Pages / itch.io | NUK U EKZEKUTUA (sipas rregullit: pa push, pa ndryshim cilësimesh) |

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
- **Statusi:** OPEN. Fshije `himni.ogg.ogg` nga Unity (Project window). Nuk e fshimë vetë sepse dosja `Demo 2.1` nuk është ende në git dhe fshirja nuk mund të kthehej mbrapsht.

### 6. Shirita (stripping) të IL2CPP dhe refleksioni (OBS-11, rrezik i parandaluar)
- Kodi gjen `InputSystemUIInputModule` me `Type.GetType`, dhe cilësimet e URP-së me `PropertyInfo`. Në WebGL kodi kalon gjithmonë nga IL2CPP me *code stripping*. Nëse moduli hiqet, asnjë buton UI nuk klikohet.
- **Statusi:** shtuam `Assets/link.xml` që i ruan këto tipe. Problemi **nuk** u pa në praktikë. Duhet provuar në shfletues.

### 7. Shikimi me tastierë / me butonin e djathtë është i çaktivizuar (OBS-12)
- `ProjectSettings: activeInputHandler: 1` (vetëm Input System), por `ReadLookInput()` është brenda `#if ENABLE_LEGACY_INPUT_MANAGER`. Shigjetat, WASD dhe butoni i djathtë nuk kompilohen fare, as në desktop. Tërheqja me miun (LookPad) funksionon, dhe UI-ja premton vetëm atë.
- **Statusi:** OPEN, i dokumentuar. Nuk e ndryshuam që të mos ndryshojë sjellja në desktop. Në web butoni i djathtë mund të hapë edhe menunë e shfletuesit.

### 8. Seancat (izolimi i gjendjes)
- Nuk kishte mënyrë për të nisur nga zero pa rifreskuar faqen. Shtuam **Seancë e re** te karta e pauzës (Esc ose butoni *Menu*). Ajo tregon përmbledhjen (duar poker/blackjack, rezultati neto në lekë), pastaj mbyll `Game3D` dhe hap një të ri. Kështu çdo fushë e instancës (stack, bllinda, botë, zakone, ditar, statistika) rikrijohet.
- Gjetëm statiket e ndryshueshme: `AvatarView.People/Panels/ActivePerson` (mbushen çdo frame), `Smoke.Live` (pastrohet te `Close`), `Gfx` (kthehet te `Restore`), cache-t e materialeve dhe teksturave (asete që s'ndryshojnë, kontrollohen për `null`). Core (`PokerDemo.Core`) nuk ka gjendje statike që ndryshon.
- Dy rrjedhje që do të shfaqeshin **vetëm** me rinisjen u rregulluan para se të ndodhnin: kamera e etiketave mbetej në `cameraStack` të kamerës së skenës, dhe `VolumeProfile` i krijuar në kod nuk shkatërrohej.
- **Ruajtja:** loja nuk ruan asgjë (asnjë `PlayerPrefs` apo skedar). Nuk shtuam ruajtje.
- **Shënim për editorin:** `EnterPlayModeOptions = 3` (pa *domain reload*), kështu që statiket mbeten mes dy Play-ve në editor. Cache-t e kontrollojnë këtë. Nuk gjetëm defekt (OBS-13).

### 9. Gjendja e repo-s (OBS-15)
- `.gitignore` është emërtuar saktë (`.gitignore`, jo `.gitignore.txt`) dhe ka `*.slnx` dhe `[Bb]uilds/`, si në `HEAD` ashtu edhe në kopjen lokale.
- Por dosja është riemërtuar lokalisht `Demo 2.0` → `Demo 2.1` pa commit. `git status` tregon gjithë `Demo 2.0/` si të fshirë dhe `Demo 2.1/` si të pandjekur. Asnjë nga ndryshimet e sotme nuk është ende në git.

### Gjëra të kontrolluara pa problem
- Asnjë `System.Threading`, `Task` apo `async` në kod. Qasje në skedarë ka vetëm te `Game3D.DevShots`, që niset vetëm me argumentin `-devshots` (nuk ekziston në web).
- Nuk përdoret *pointer lock* (`Cursor.lockState`). Shikimi bëhet me tërheqje, që funksionon njësoj në shfletues.
- Canvas-i mbush dritaren. Unity ndjek madhësinë e tij, kështu që ndryshimi i madhësisë s'ka nevojë për kod.
- Esc: në ekran të plotë, shfletuesi e merr Esc-in për të dalë nga ekrani i plotë. Pauza mbetet e arritshme me butonin **Menu**. (Pa provuar në shfletues.)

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
- Retest 2026-12-08 15:31: PASS. `Build Finished, Result: Success`, 12.0 MB e ngjeshur. EditMode 23/23 PASS. Statusi: FIXED (loja në shfletues: NOT RUN)

**BUG-05 · Butoni "Dil nga aplikacioni" nuk bën asgjë në shfletues**
- Hapat: ndërtim WebGL → hap lojën → Esc/Menu → "Dil nga aplikacioni"
- Expected: asnjë buton që s'funksionon
- Actual (nga leximi i kodit): `Application.Quit()` me `webGLCloseOnQuit: 0` → asnjë efekt
- Shkaku: butoni ishte bërë për desktop
- Fix: `#if UNITY_WEBGL && !UNITY_EDITOR` fsheh butonin (`Game3D.Pause.cs`)
- Retest: NOT RUN (kërkon shfletues). Kompilimi me `UNITY_WEBGL`: PASS

**BUG-06 · Muzika/himni nis para klikimit të parë**
- Hapat: hap lojën në shfletues, mos kliko
- Expected: himni nis në klikimin e parë, nga fillimi
- Actual (nga leximi i kodit): `_music.Play()` thirret te `Open()`. Shfletuesi e bllokon zërin para gjestit
- Shkaku: autoplay policy e shfletuesve
- Fix: `UnlockAudioOnFirstInput()` + `AudioAllowed` te `Game3D.cs` (vetëm WebGL)
- Retest: NOT RUN (kërkon shfletues). Kompilimi me `UNITY_WEBGL`: PASS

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
- Retest: kompilimi me `UNITY_WEBGL` PASS. Ndërtimi: shih tabelën. Pamja në shfletues: NOT RUN

**BUG-09 · "Ekran i plotë" mbulon butonin ♫ (i futur nga shablloni i parë)**
- Hapat: hap faqen → shiko këndin poshtë-djathtas
- Expected: butoni ♫ i lojës i dukshëm dhe i klikueshëm
- Actual: butoni HTML `#full` (right/bottom 10px) qëndronte sipër tij
- Fix: shirit 36 px mbi canvas me "Ekran i plotë" djathtas. Canvas-i nën të (`Assets/WebGLTemplates/Shqip/index.html`)
- Retest: NOT RUN në shfletues

**BUG-10 · Klikimi i parë te ♫ (ose "Muzika") e fik zërin në vend që ta ndezë**
- Hapat: hap faqen, mos kliko gjë → kliko ♫
- Expected: himni nis
- Actual (nga leximi i kodit): klikimi zgjon zërin dhe njëkohësisht ekzekuton `ToggleMute()` → e heshtur
- Fix: `AudioJustUnlocked()` (vetëm WebGL) e kthen klikimin e parë në "nis zërin"
- Retest: kompilimi me `UNITY_WEBGL` PASS. Në shfletues: NOT RUN

**BUG-11 · Simbolet e UI-së mungojnë në shfletues**
- Hapat: hap lojën në sit → menuja kryesore → shiko butonin e zërit (poshtë-djathtas), mbi banderolë, "LUAJ ›"
- Expected: ♫, ♠♥♣, ›
- Actual (pamje nga ekrani): rreth bosh, hapësirë bosh, "LUAJ" pa shigjetë
- Shkaku: fonti i ngulitur `LegacyRuntime` në ndërtim = Liberation Sans me 332 shenja (u verifikua nga `cmap` brenda `WebGL.data.unityweb`). Në desktop mungesat i plotëson OS-i
- Fix: në WebGL `Mats.Font` = Liberation Sans e plotë. Gelasio → fallback Liberation Sans. ◆ → ♦ (`ViewKit.cs`, `Game3D.Menu.cs`, `.meta` e fonteve)
- Retest: kompilimi me `UNITY_WEBGL` PASS. Ndërtimi: shih tabelën. Në shfletues: NOT RUN

**OBS-16 · `http-server` mban skedarët e vjetër një orë** (`Cache-Control: max-age=3600`). Pas ndërtimit të ri shihet faqja e vjetër. Zgjidhja: `npx http-server -c-1` + Ctrl+F5.

**OBS-10 · Himni i dyfishuar në Resources**: `himni.ogg` = `himni.ogg.ogg` (MD5 `8d9f21336bf64df410cbedbdcaca297b`). Statusi: OPEN. Fshije kopjen në Unity.

**OBS-11 · Stripping i IL2CPP mund të heqë tipet që gjenden me refleksion**: rrezik. Mbrojtja është `Assets/link.xml`. Retest: NOT RUN (klikimi i butonave në shfletues).

**OBS-12 · Shikimi me tastierë/butonin e djathtë s'kompilohet** (`activeInputHandler: 1` vs `#if ENABLE_LEGACY_INPUT_MANAGER`). Statusi: OPEN (prek edhe desktopin).

**OBS-13 · Domain reload i çaktivizuar në editor**: statiket mbeten mes Play-ve. Cache-t kontrollojnë `null`. Nuk u gjet defekt.

**OBS-14 · `tools/headless3d/run.sh` mungon** në repo dhe në historinë e git-it. Kontrolli "ALL OK" nuk mund të ekzekutohej. Në vend të tij u ekzekutuan testet EditMode (23/23). Shënim: fleta PBT9 përmend 28 teste (me `Pbt9BugTests`), por në `Assets/Tests/EditMode` janë vetëm 23.

**OBS-15 · Riemërtimi `Demo 2.0` → `Demo 2.1` pa commit**: gjithë puna e re është jashtë git-it.
