# 🎵 ARSES SOUND PRO

**ARSES SOUND MUSİC GENERATOR PRO**, modern arayüzü ve hızlı indirme/dönüştürme altyapısıyla geliştirilmiş taşınabilir bir masaüstü müzik ve ses işleme uygulamasıdır.

---

## ✨ Özellikler

- 🖥️ **Yerel Masaüstü Deneyimi**: Konsol penceresi olmadan doğrudan çalışan `ARSES_SOUND_PRO.exe` başlatıcısı.
- ⚡ **Hızlı İndirme & Dönüştürme**: `yt-dlp` ve `FFmpeg` tabanlı yüksek kaliteli MP3 / ses işleme motoru.
- 🔄 **Otomatik Güncelleme (Auto-Updater)**: Açılışta GitHub Releases üzerinden yeni sürümleri otomatik kontrol eder, indirir ve uygular.
- 🎨 **Modern WebView Arayüzü**: Koyu tema, sade ve kullanıcı dostu kontrol paneli.

---

## 📥 Kurulum ve Kullanım

1. Sağ taraftaki **[Releases](https://github.com/borayurtsevenofficial/ARSES_SOUND_PRO/releases/latest)** bölümünden en son sürümü indirin.
2. İndirdiğiniz dosyaları bir klasöre çıkarın.
3. **`ARSES_SOUND_PRO.exe`** dosyasına çift tıklayarak uygulamayı başlatın.

> **Not:** Uygulama her açılışta yeni bir güncelleme olup olmadığını otomatik olarak kontrol eder. Releases bölümündeki `guncelleme.zip` dosyasını ayrıca indirmenize gerek yoktur; bu dosya uygulamanın arka planda otomatik güncelleme yapabilmesi için kullanılır.

---

## 🛠️ Teknoloji Yığını

- **Masaüstü Başlatıcı:** C# (.NET WinExe)
- **Backend:** Python + FastAPI + Uvicorn
- **Arayüz:** PyWebView + HTML/CSS/JS
- **Medya Motoru:** yt-dlp + imageio-ffmpeg
