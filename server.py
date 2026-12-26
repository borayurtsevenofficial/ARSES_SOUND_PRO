import ctypes
import re
import shutil
import string
import subprocess
import sys
import threading
import time
import uuid
from pathlib import Path
from typing import Any, Dict, List

import imageio_ffmpeg
import yt_dlp
from fastapi import FastAPI, HTTPException
from fastapi.responses import HTMLResponse
from fastapi.staticfiles import StaticFiles
from pydantic import BaseModel

APP_DIR = Path(__file__).resolve().parent
STATIC_DIR = APP_DIR / "static"
FFMPEG_EXE = imageio_ffmpeg.get_ffmpeg_exe()

app = FastAPI(title="ARSES SOUND MUSİC GENERATOR PRO")
app.mount("/static", StaticFiles(directory=str(STATIC_DIR)), name="static")

JOBS: Dict[str, Dict[str, Any]] = {}


class ConvertRequest(BaseModel):
    url: str
    target_dir: str
    format: str = "mp3"


def sanitize_filename(name: str) -> str:
    cleaned = re.sub(r'[\\/*?:"<>|]+', "_", name).strip()
    return cleaned[:120] or "muzik"


def get_removable_drives() -> List[Dict[str, Any]]:
    """Windows üzerinde takılı USB flash bellekleri (DRIVE_REMOVABLE = 2) listeler."""
    drives: List[Dict[str, Any]] = []
    kernel32 = ctypes.windll.kernel32
    bitmask = kernel32.GetLogicalDrives()

    for idx, letter in enumerate(string.ascii_uppercase):
        if not (bitmask & (1 << idx)):
            continue
        root = f"{letter}:\\"
        drive_type = kernel32.GetDriveTypeW(ctypes.c_wchar_p(root))
        if drive_type == 2:  # DRIVE_REMOVABLE (USB Flash Bellek)
            vol_buf = ctypes.create_unicode_buffer(256)
            kernel32.GetVolumeInformationW(
                ctypes.c_wchar_p(root),
                vol_buf,
                256,
                None,
                None,
                None,
                None,
                0,
            )
            label = vol_buf.value or "USB Bellek"
            try:
                usage = shutil.disk_usage(root)
                free_gb = round(usage.free / (1024 ** 3), 2)
            except Exception:
                free_gb = 0.0
            drives.append(
                {
                    "path": root,
                    "label": label,
                    "free_gb": free_gb,
                }
            )
    return drives


@app.get("/", response_class=HTMLResponse)
async def serve_index():
    return (STATIC_DIR / "index.html").read_text(encoding="utf-8")


@app.get("/api/drives")
async def list_drives():
    usb_drives = get_removable_drives()
    home = Path.home()
    folders = [
        {"label": "İndirilenler (Downloads)", "path": str(home / "Downloads")},
        {"label": "Masaüstü (Desktop)", "path": str(home / "Desktop")},
        {"label": "Müzikler (Music)", "path": str(home / "Music")},
        {"label": "Videolar (Videos)", "path": str(home / "Videos")},
    ]
    return {
        "folders": folders,
        "usb_drives": usb_drives,
        "default_dir": str(home / "Downloads"),
    }


@app.post("/api/pick-folder")
def pick_folder():
    ps_script = (
        "Add-Type -AssemblyName System.Windows.Forms; "
        "$f = New-Object System.Windows.Forms.FolderBrowserDialog; "
        "$f.Description = 'Kayıt klasörünü seçin'; "
        "if ($f.ShowDialog() -eq 'OK') { Write-Output $f.SelectedPath }"
    )
    try:
        res = subprocess.run(
            ["powershell", "-NoProfile", "-STA", "-Command", ps_script],
            capture_output=True,
            text=True,
            creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
            timeout=120,
        )
        chosen = res.stdout.strip()
        if chosen:
            return {"ok": True, "path": chosen}
        return {"ok": False, "path": ""}
    except Exception as e:
        return {"ok": False, "path": "", "error": str(e)}


@app.post("/api/open-folder")
async def open_folder(req: Dict[str, str]):
    folder = req.get("path", "").strip()
    if folder and Path(folder).exists():
        subprocess.Popen(["explorer", folder])
        return {"ok": True}
    return {"ok": False}


class DownloadCancelled(Exception):
    pass


def run_usb_conversion(job_id: str, urls_text: str, target_dir: Path, out_format: str = "mp3"):
    job = JOBS[job_id]
    target_dir.mkdir(parents=True, exist_ok=True)
    out_template = str(target_dir / "%(title).100s.%(ext)s")
    raw_urls = [u.strip() for u in urls_text.splitlines() if u.strip()]

    # Önce tüm linkleri (ve varsa playlistleri) kuyruk öğelerine genişlet
    queue_items: List[Dict[str, Any]] = []
    job["status"] = "downloading"
    job["progress"] = 2
    job["message"] = "Kuyruk hazırlanıyor..."

    for raw_url in raw_urls:
        try:
            with yt_dlp.YoutubeDL({"quiet": True, "extract_flat": True, "ignoreerrors": True}) as ydl:
                info = ydl.extract_info(raw_url, download=False)
                if info and "entries" in info and info["entries"]:
                    for entry in info["entries"]:
                        if entry:
                            entry_url = entry.get("url") or entry.get("webpage_url") or raw_url
                            if entry_url and not entry_url.startswith("http"):
                                entry_url = f"https://www.youtube.com/watch?v={entry_url}"
                            queue_items.append({
                                "title": entry.get("title") or entry_url,
                                "url": entry_url,
                                "status": "pending",
                            })
                else:
                    title = (info.get("title") if info else None) or raw_url
                    queue_items.append({"title": title, "url": raw_url, "status": "pending"})
        except Exception:
            queue_items.append({"title": raw_url, "url": raw_url, "status": "pending"})

    if not queue_items:
        job["status"] = "error"
        job["message"] = "Geçerli link bulunamadı."
        return

    job["items"] = queue_items
    total_items = len(queue_items)

    def make_hook(idx: int, item: Dict[str, Any]):
        def progress_hook(d):
            if job.get("cancelled"):
                raise DownloadCancelled()
            status = d.get("status")
            if status == "downloading":
                total = d.get("total_bytes") or d.get("total_bytes_estimate") or 0
                downloaded = d.get("downloaded_bytes") or 0
                pct = int((downloaded / total) * 80) if total > 0 else 25
                base = int(((idx - 1) / total_items) * 100)
                span = max(1, int(100 / total_items))
                job["progress"] = min(base + int((pct / 100) * span), 98)
                job["message"] = f"İndiriliyor ({idx}/{total_items}): {item['title']}"
            elif status == "finished":
                job["message"] = f"{out_format.upper()}'e dönüştürülüyor ({idx}/{total_items}): {item['title']}"
        return progress_hook

    for idx, item in enumerate(queue_items, start=1):
        if job.get("cancelled"):
            break
        item["status"] = "downloading"
        job["progress"] = max(5, int(((idx - 1) / total_items) * 100))
        job["message"] = f"İndiriliyor ({idx}/{total_items}): {item['title']}"

        fmt = out_format.lower() if out_format else "mp3"
        ydl_opts = {
            "outtmpl": out_template,
            "ffmpeg_location": FFMPEG_EXE,
            "noplaylist": True,
            "ignoreerrors": True,
            "quiet": True,
            "no_warnings": True,
            "progress_hooks": [make_hook(idx, item)],
        }
        if fmt == "mp4":
            ydl_opts["format"] = "bestvideo[ext=mp4]+bestaudio[ext=m4a]/best[ext=mp4]/best"
            ydl_opts["merge_output_format"] = "mp4"
        else:
            ydl_opts["format"] = "bestaudio/best"
            pp = {"key": "FFmpegExtractAudio", "preferredcodec": fmt}
            if fmt == "mp3":
                pp["preferredquality"] = "320"
            ydl_opts["postprocessors"] = [pp]

        try:
            with yt_dlp.YoutubeDL(ydl_opts) as ydl:
                res = ydl.extract_info(item["url"], download=True)
                if res is None:
                    item["status"] = "error"
                else:
                    item["title"] = res.get("title") or item["title"]
                    item["status"] = "done"
        except DownloadCancelled:
            item["status"] = "error"
            job["status"] = "cancelled"
            job["message"] = "İndirme iptal edildi."
            return
        except Exception as exc:
            item["status"] = "error"
            job["message"] = f"Hata ({item['title']}): {exc}"

    if job.get("cancelled"):
        job["status"] = "cancelled"
        job["message"] = "İndirme iptal edildi."
        return

    done_count = sum(1 for i in queue_items if i["status"] == "done")
    err_count = sum(1 for i in queue_items if i["status"] == "error")
    job["status"] = "done"
    job["progress"] = 100
    job["message"] = f"Tamamlandı! {done_count} başarılı, {err_count} hatalı. Kayıt: {target_dir}"


@app.post("/api/convert")
async def convert_link(req: ConvertRequest):
    url = req.url.strip()
    if not url:
        raise HTTPException(status_code=400, detail="Lütfen geçerli bir link yapıştırın.")

    target_path = Path(req.target_dir.strip() or str(Path.home() / "Downloads"))
    job_id = str(uuid.uuid4())
    JOBS[job_id] = {
        "status": "queued",
        "progress": 0,
        "message": "Başlatılıyor...",
        "filename": None,
        "created_at": time.time(),
    }

    threading.Thread(
        target=run_usb_conversion,
        args=(job_id, url, target_path, req.format),
        daemon=True,
    ).start()
    return {"job_id": job_id}


@app.post("/api/cancel/{job_id}")
async def cancel_job(job_id: str):
    job = JOBS.get(job_id)
    if not job:
        return {"ok": False}
    job["cancelled"] = True
    job["status"] = "cancelled"
    job["message"] = "İndirme iptal edildi."
    return {"ok": True}


@app.get("/api/status/{job_id}")
async def get_status(job_id: str):
    job = JOBS.get(job_id)
    if not job:
        raise HTTPException(status_code=404, detail="İşlem bulunamadı.")
    return job


@app.get("/api/check-update")
async def check_update():
    try:
        import json
        import urllib.request
        current = yt_dlp.version.__version__
        with urllib.request.urlopen("https://pypi.org/pypi/yt-dlp/json", timeout=4) as resp:
            data = json.loads(resp.read().decode("utf-8"))
        latest = data["info"]["version"]
        return {"update_available": latest != current, "current": current, "latest": latest}
    except Exception:
        return {"update_available": False}


@app.post("/api/app-update")
def app_update():
    import os
    from updater import apply_update, restart

    try:
        result = apply_update(manual=True)
    except Exception as e:
        return {"ok": False, "updated": False, "message": "Güncelleme başarısız", "detail": str(e)}

    if result == "uptodate":
        return {"ok": True, "updated": False, "message": "Güncelsiniz"}
    if result == "elevated":
        threading.Timer(1.0, lambda: os._exit(0)).start()
        return {"ok": True, "updated": True, "message": "Güncelleniyor..."}
    threading.Timer(1.0, restart).start()
    return {"ok": True, "updated": True, "message": "Güncellendi, yeniden başlatılıyor..."}


@app.post("/api/update-engine")
async def update_engine():
    try:
        proc = subprocess.run(
            [sys.executable, "-m", "pip", "install", "-U", "yt-dlp", "--no-warn-script-location"],
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            text=True,
            timeout=120,
        )
        if proc.returncode != 0:
            raise RuntimeError(proc.stderr.strip() or "Güncelleme başarısız oldu.")
        if "Successfully installed" in proc.stdout:
            return {"status": "ok", "message": "Güncel Sürüme Yükseltildi!"}
        return {"status": "ok", "message": "Zaten en güncel sürümdesiniz!"}
    except Exception as exc:
        raise HTTPException(status_code=500, detail=f"Güncelleme hatası: {exc}")


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(app, host="127.0.0.1", port=8000)
