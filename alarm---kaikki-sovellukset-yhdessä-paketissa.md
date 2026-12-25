# ALARM — Kaikki sovellukset ja palvelin yhdessä paketissa

Tämä tiedosto kokoaa yhteen koko **Alarm**-kokonaisuuden uusimman tilan:

1. **Alarm Server** (`alarm_server/server.js` + `package.json`) — monipalokuntainen (`stationId`-eristys), `scrypt`-todennus, laitetokenit ja salasanan palautuspyyntö (`/api/auth/request-reset`).
2. **Alarm Windows** (`alarm_windows.html`) — asemanäyttö + admin-komentokeskus, keikkakoodit, ilman navigointiosiota, `localStorage`-aikapalautus ja unohtuneen salasanan tilaus.
3. **Alarm Tablet** (`alarm_tablet.html`) — vaakatasoon lukittu aseman tabletti, 20 min nollaus, yksikköhälytykset, pysyvä *Ei valmiudessa* -lista, iOS/Android-seuranta, äänet + säätiedot.
4. **Alarm Mobile** (`alarm_mobile.html`) — lukitusnäytön yli hälyttävä puhelinsovellus, oma **Kameran salama** -osio, XSS-suojaus ja lähettäjävarmistus.
5. **Alarm Support Admin** (`alarm_support_admin.html`) — palokuntatason tukisovellus ilman henkilötietoja, salasanoja tai hälytysten aikaleimoja.
6. **Android APK -rakenne** — `settings.gradle.kts`, `build.gradle.kts`, manifestit, `MainActivity.kt`, `SmsReceiver.kt` ja GitHub Actions -työnkulku.

---

## 1. Kansiorakenne

```text
AlarmSuite/
├── settings.gradle.kts
├── build.gradle.kts
├── .github/workflows/build-apks.yml
├── alarm_server/
│   ├── package.json
│   └── server.js
├── windows/
│   └── alarm_windows.html
├── support_admin/
│   └── alarm_support_admin.html
├── app-tablet/
│   ├── build.gradle.kts
│   ├── proguard-rules.pro
│   └── src/main/
│       ├── AndroidManifest.xml
│       ├── assets/alarm_tablet.html
│       └── java/fi/alarm/tablet/
│           ├── MainActivity.kt
│           └── SmsReceiver.kt
└── app-mobile/
    ├── build.gradle.kts
    ├── proguard-rules.pro
    └── src/main/
        ├── AndroidManifest.xml
        ├── assets/alarm_mobile.html
        └── java/fi/alarm/mobile/
            ├── MainActivity.kt
            └── SmsReceiver.kt
```

---

## 2. Alarm Server (`alarm_server/package.json` & `alarm_server/server.js`)

```json
{
  "name": "alarm-station-server",
  "version": "1.1.0",
  "description": "Monipalokuntainen Node.js + WebSocket -palvelin Alarm-sovelluksille",
  "main": "server.js",
  "scripts": {
    "start": "node server.js"
  },
  "dependencies": {
    "ws": "^8.18.0"
  }
}
```

Käytä `alarm_server/server.js`-tiedostona työtilassa olevaa ajantasaista versiota, jossa on:

* `stationId`-huone-eristys ja istuntokohtainen asematarkistus
* `crypto.scryptSync` + `crypto.timingSafeEqual` -salasanatarkistus
* `ALARM_DEVICE_TOKENS`-tuki `STATUS_UPDATE`-viesteille
* `/api/auth/request-reset`-päätepiste palokuntatason salasanan palautuspyynnöille

---

## 3. Alarm Windows (`windows/alarm_windows.html`)

Käytä työtilassa olevaa `alarm_windows.html`-tiedostoa. Keskeiset ominaisuudet:

* **Asemanäyttö** oletuksena (ei vaadi kirjautumista)
* **Admin-komentokeskus** (`admin` / `alarm2026` kehityksessä, 20 min automaattinen uloskirjaus)
* **Unohtuiko salasana?** -näkymä kirjautumisikkunassa
* **Keikkakoodi + selvennys** aktiivisessa hälytyksessä
* **Navigointiosio poistettu**
* **Hälytysajan palautus** `localStorage`-muistista sivun päivityksen jälkeen

---

## 4. Alarm Tablet (`app-tablet/src/main/assets/alarm_tablet.html`)

Käytä työtilassa olevaa `alarm_tablet.html`-tiedostoa. Keskeiset ominaisuudet:

* Vaakataso-ohjeistus ja tuki `sensorLandscape`-tilalle
* Automaattinen 20 min nollaus (säilyttää *Ei valmiudessa* -tilan)
* Yksikkökohtaiset aikarajat (3 s punainen vilkunta + 2x piippaus)
* Henkilöstölista (Android SMS & iOS soitto = OK)
* Äänivalikko, oma äänitiedosto ja Open-Meteo / GPS-säätiedot

---

## 5. Alarm Mobile (`app-mobile/src/main/assets/alarm_mobile.html`)

Käytä työtilassa olevaa `alarm_mobile.html`-tiedostoa. Keskeiset ominaisuudet:

* Lukitusnäytön yli avautuva täysruutuhälytys
* Oma **Kameran salama** -osio asetuksissa (`Puhelimen salama hälytyksessä`)
* XSS-suojaus (`escapeHtml`) ja `handleIncomingSmsFromAndroid()`-lähettäjävarmistus
* *Ei valmiudessa* -kytkin + SMS-synkronointi tabletille

---

## 6. Alarm Support Admin (`support_admin/alarm_support_admin.html`)

Käytä työtilassa olevaa `alarm_support_admin.html`-tiedostoa. Keskeiset ominaisuudet:

* Vain palokuntataso (ei henkilötietoja, ei salasanoja, ei hälytysten aikaleimoja)
* Yhteystilat, laitemäärät, versiot, tukimerkinnät ja tukitoimet

---

## 7. Android-rakentaminen (APK)

1. Varmista `settings.gradle.kts`, `build.gradle.kts`, molempien moduulien `build.gradle.kts`, `proguard-rules.pro`, `AndroidManifest.xml`, `MainActivity.kt` ja `SmsReceiver.kt` (ks. `alarm_koko_lahdekoodi.md`).
2. Varmista WebView-kovennukset (`MIXED_CONTENT_NEVER_ALLOW`, `allowFileAccess = false`, `allowContentAccess = false`).
3. Rakenna `.apk`-tiedostot GitHub Actionsilla (`.github/workflows/build-apks.yml`) tai Android Studiolla.