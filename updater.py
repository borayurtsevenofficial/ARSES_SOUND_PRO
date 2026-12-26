from __future__ import annotations

import ctypes
import json
import os
import subprocess
import sys
import tempfile
import urllib.request
import zipfile

GITHUB_OWNER = "borayurtsevenofficial"
GITHUB_REPO = "ARSES_SOUND_PRO"
RELEASES_API_URL = f"https://api.github.com/repos/{GITHUB_OWNER}/{GITHUB_REPO}/releases/latest"
ASSET_NAME = "guncelleme.zip"
USER_AGENT = {"User-Agent": "ARSES-SOUND-PRO-Updater"}

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
VERSION_FILE = os.path.join(BASE_DIR, "version.json")
LAUNCHER_EXE = os.path.join(BASE_DIR, "ARSES_SOUND_PRO.exe")


def _parse_version(ver_str: str) -> tuple:
    cleaned = ver_str.strip().lstrip("vV")
    parts = []
    for part in cleaned.split("."):
        digits = "".join(ch for ch in part if ch.isdigit())
        parts.append(int(digits) if digits else 0)
    return tuple(parts)


def _read_local() -> dict:
    try:
        with open(VERSION_FILE, "r", encoding="utf-8-sig") as f:
            data = json.load(f)
            return data if isinstance(data, dict) else {}
    except Exception:
        return {}


def get_local_version() -> str:
    return str(_read_local().get("version", "0.0.0"))


def _save_local(version: str, asset_id=None) -> None:
    data = {"version": version.lstrip("vV")}
    if asset_id is not None:
        data["asset_id"] = asset_id
    with open(VERSION_FILE, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)


def _fetch_release() -> dict:
    req = urllib.request.Request(RELEASES_API_URL, headers=USER_AGENT)
    with urllib.request.urlopen(req, timeout=8) as resp:
        return json.loads(resp.read().decode("utf-8"))


def _release_info() -> tuple:
    """Return (tag, download_url, asset_id) of the latest GitHub release."""
    release = _fetch_release()
    tag = str(release.get("tag_name", "")).strip()
    for asset in release.get("assets", []):
        if asset.get("name") == ASSET_NAME:
            return tag, asset.get("browser_download_url"), asset.get("id")
    return tag, None, None


def _needs_update(tag: str, asset_id, local: dict, manual: bool = False) -> bool:
    local_ver = str(local.get("version", "0.0.0"))
    if tag and _parse_version(tag) > _parse_version(local_ver):
        return True
    # Same version number but the package on GitHub was re-uploaded
    local_asset = local.get("asset_id")
    if (
        tag
        and _parse_version(tag) == _parse_version(local_ver)
        and asset_id is not None
        and (local_asset != asset_id if manual else (local_asset is not None and local_asset != asset_id))
    ):
        return True
    return False


def has_update() -> tuple:
    """Return (True, tag) if GitHub has something newer, else (False, local_version)."""
    tag, _, asset_id = _release_info()
    local = _read_local()
    if _needs_update(tag, asset_id, local):
        return True, tag
    return False, str(local.get("version", "0.0.0"))


def _apply_zip(download_url: str) -> None:
    fd, tmp_zip = tempfile.mkstemp(suffix=".zip")
    os.close(fd)
    try:
        req = urllib.request.Request(download_url, headers=USER_AGENT)
        with urllib.request.urlopen(req, timeout=60) as resp, open(tmp_zip, "wb") as out:
            out.write(resp.read())
        with zipfile.ZipFile(tmp_zip, "r") as zf:
            for member in zf.infolist():
                name = member.filename.replace("\\", "/").lstrip("/")
                if not name or name.startswith(".tools/") or name.lower() == "arses_sound_pro.exe":
                    continue
                zf.extract(member, BASE_DIR)
    finally:
        if os.path.exists(tmp_zip):
            os.remove(tmp_zip)


def _run_elevated_updater() -> bool:
    """Ask Windows for admin rights and let the launcher install the update."""
    if not os.path.exists(LAUNCHER_EXE):
        return False
    try:
        rc = ctypes.windll.shell32.ShellExecuteW(None, "runas", LAUNCHER_EXE, "--update", BASE_DIR, 1)
        return rc > 32
    except Exception:
        return False


def apply_update(manual: bool = False) -> str:
    """Returns 'uptodate', 'updated' or 'elevated'. Raises on real errors."""
    tag, download_url, asset_id = _release_info()
    local = _read_local()

    if not _needs_update(tag, asset_id, local, manual=manual):
        # Fresh install: remember which package we have so re-uploads are detected later
        if (
            local.get("asset_id") is None
            and asset_id is not None
            and tag
            and _parse_version(tag) == _parse_version(str(local.get("version", "0")))
        ):
            try:
                _save_local(str(local.get("version")), asset_id)
            except Exception:
                pass
        return "uptodate"

    if not download_url:
        raise RuntimeError(f"{ASSET_NAME} bu sürümde bulunamadı ({tag})")

    try:
        _apply_zip(download_url)
        _save_local(tag, asset_id)
    except PermissionError:
        if _run_elevated_updater():
            return "elevated"
        raise RuntimeError("Klasöre yazma izni yok ve yönetici izni verilmedi.")
    return "updated"


def restart() -> None:
    subprocess.Popen([sys.executable] + sys.argv, cwd=BASE_DIR)
    os._exit(0)


def check_and_update() -> None:
    """Silent check at startup. Never blocks app launch on errors."""
    try:
        result = apply_update()
        if result == "updated":
            restart()
        elif result == "elevated":
            os._exit(0)
    except Exception:
        pass
