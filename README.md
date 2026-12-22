# 🎵 ARSES SOUND PRO

**ARSES SOUND MUSİC GENERATOR PRO**, modern arayüzü ve hızlı indirme/dönüştürme altyapısıyla geliştirilmiş taşınabilir bir masaüstü müzik ve ses işleme uygulamasıdır.

---

## ✨ Özellikler

- 🖥️ **Yerel Masaüstü Deneyimi**: Konsol penceresi olmadan açılan koyu temalı arayüz, özel ikon ve hızlı başlatıcı (`ARSES_SOUND_PRO.exe`).
- 🎵 **Çoklu Format Desteği**: **MP3 (320 kbps)**, **WAV (kayıpsız ses)** ve **MP4 (video)** formatlarında indirme ve dönüştürme.
- 🌐 **Tüm Platformlar**: YouTube, TikTok, Instagram, SoundCloud, X (Twitter), Facebook ve 1000'den fazla siteden toplu link/playlist desteği.
- ⚡ **Hızlı İndirme & Dönüştürme**: `yt-dlp` ve `FFmpeg` tabanlı yüksek kaliteli medya işleme motoru.
- 🔄 **Otomatik Güncelleme (Auto-Updater)**: Açılışta arka planda GitHub Releases üzerinden yeni sürümleri otomatik kontrol eder, indirir ve uygular.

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
