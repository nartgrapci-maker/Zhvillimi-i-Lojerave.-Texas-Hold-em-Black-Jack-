# Hostimi i lojës në web (falas)

Çdo vizitor luan seancën e vet në shfletuesin e vet. Nuk ka server, llogari apo tavolinë të përbashkët. Hosti vetëm shërben skedarë statikë.

## Zgjedhja: GitHub Pages nga dega `gh-pages`

Pse kjo:
- Repo-ja `nartgrapci-maker/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-` është **publike** (u kontrollua më 2026-12-08), kështu që Pages falas funksionon. Pages është aktiv dhe faqja është publike.
- `Builds/` është në `.gitignore` (me të drejtë), kështu që ndërtimi nuk shkon në `main`. Dega `gh-pages` mban **vetëm** ndërtimin, pa historinë e projektit. Historia e `main` (`.git` ~830 MB) nuk rritet me çdo publikim, siç do të ndodhte me një dosje `docs/` në `main`.
- Ndërtimi bëhet me Gzip + *Decompression Fallback*. GitHub Pages nuk dërgon `Content-Encoding` për `.gz`, prandaj loader-i i Unity-t i shpaketon vetë skedarët.

Adresa përfundimtare:

```
https://nartgrapci-maker.github.io/Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-/
```

(modeli: `https://<përdoruesi>.github.io/<emri-i-repo-s>/`)

### Hapat

1. **Ndërto** në Unity: menyja `Demo > Ndërto për shfletues (WebGL)`. Rezultati del te `Demo 2.1/Builds/WebGL/`.
   Nëse Unity ishte te Windows, herën e parë vetëm ndërron platformën: prit të mbarojë dhe zgjidhe komandën edhe një herë.
   Nga rreshti i komandës (me Unity të mbyllur):
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe" -batchmode -quit -buildTarget WebGL -projectPath "C:\Users\Nart\Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-\Demo 2.1" -executeMethod BuildDemo.BuildWebGL -logFile build-webgl.log
   ```
2. **Provo lokalisht.** `index.html` nuk hapet me dopio-klik (`file://`), duhet një server:
   ```powershell
   cd "C:\Users\Nart\Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-\Demo 2.1\Builds\WebGL"
   npx http-server -p 8000 -c-1
   ```
   Hape `http://localhost:8000`. `-c-1` e fik cache-in: pa të, `http-server` i thotë shfletuesit t'i mbajë skedarët një orë, dhe pas një ndërtimi të ri shihet ende versioni i vjetër. Pas çdo ndërtimi bëj edhe **Ctrl+F5**. (Node.js është i instaluar. Python jo. Ose përdor `File > Build And Run` në Unity.)
3. **Përgatit degën** (krijon dosjen `..\Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack--gh-pages` dhe bën commit lokal, pa push):
   ```powershell
   cd "C:\Users\Nart\Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack-\Demo 2.1"
   powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1
   ```
4. **Dërgo** degën:
   ```powershell
   git -C "C:\Users\Nart\Zhvillimi-i-Lojerave.-Texas-Hold-em-Black-Jack--gh-pages" push -u origin gh-pages
   ```
   (ose herët e tjera: `tools\deploy-webgl.ps1 -Push`)
5. **Aktivizo Pages** (vetëm herën e parë): GitHub > repo > *Settings* > *Pages* > *Build and deployment* > Source: **Deploy from a branch** > Branch: **gh-pages**, folder **/ (root)** > *Save*.
6. Pas 1–3 minutash hape adresën më sipër. Në *Actions* duket puna "pages build and deployment".

Kufij që duhen ditur: asnjë skedar mbi 100 MB (GitHub e refuzon push-in), faqja deri në 1 GB, rreth 100 GB trafik në muaj. Faqja është publike për këdo që ka linkun.

## Rezerva: itch.io

1. `powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1 -Target itch` krijon `Builds\PokerDemo-WebGL.zip`.
2. itch.io > *Upload new project* > *Kind of project*: **HTML** > ngarko zip-in > shëno **This file will be played in the browser**.
3. *Embed options*: 1280 × 720, shëno **Fullscreen button**.
4. *Visibility*: **Draft** (vetëm ti) ose **Restricted** me fjalëkalim për kolegët. Lidhja: `https://<përdoruesi>.itch.io/<emri-i-projektit>`.

Netlify ose Cloudflare Pages funksionojnë gjithashtu (tërhiq-e-lësho dosjen `Builds/WebGL`), por duan llogari më vete.

## Para prezantimit

- Hape linkun një herë vetë: ngarkimi i parë shkarkon gjithë ndërtimin, të tjerat vijnë nga cache.
- Kujtoju kolegëve: zëri nis pas klikimit të parë. **Ekran i plotë** është në shiritin lart-djathtas, mbi lojë. *Esc* në ekran të plotë mbyll ekranin e plotë (këtë e bën shfletuesi). Pauza hapet me butonin **Menu** lart.
