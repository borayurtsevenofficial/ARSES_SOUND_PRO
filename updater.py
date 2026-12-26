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

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
VERSION_FILE = os.path.join(BASE_DIR, "version.json")


def _parse_version(ver_str: str) -> tuple[int, ...]:
    cleaned = ver_str.strip().lstrip("vV")
    parts = []
    for part in cleaned.split("."):
        digits = "".join(ch for ch in part if ch.isdigit())
        parts.append(int(digits) if digits else 0)
    return tuple(parts)


def get_local_version() -> str:
    try:
        with open(VERSION_FILE, "r", encoding="utf-8") as f:
            data = json.load(f)
            return str(data.get("version", "0.0.0"))
    except Exception:
        return "0.0.0"


def _save_local_version(version: str) -> None:
    with open(VERSION_FILE, "w", encoding="utf-8") as f:
        json.dump({"version": version.lstrip("vV")}, f, indent=2)


def has_update() -> tuple[bool, str]:
    """Return (True, tag_name) if a newer GitHub release exists, else (False, local_ver)."""
    req = urllib.request.Request(
        RELEASES_API_URL,
        headers={"User-Agent": "ARSES-SOUND-PRO-Updater"},
    )
    with urllib.request.urlopen(req, timeout=5) as resp:
        release_data = json.loads(resp.read().decode("utf-8"))

    tag_name = str(release_data.get("tag_name", "")).strip()
    local_ver = get_local_version()
    if tag_name and _parse_version(tag_name) > _parse_version(local_ver):
        return True, tag_name
    return False, local_ver


def check_and_update() -> None:
    """Check GitHub Releases for a newer version, apply update, and restart."""
    try:
        req = urllib.request.Request(
            RELEASES_API_URL,
            headers={"User-Agent": "ARSES-SOUND-PRO-Updater"},
        )
        with urllib.request.urlopen(req, timeout=5) as resp:
            release_data = json.loads(resp.read().decode("utf-8"))

        tag_name = str(release_data.get("tag_name", "")).strip()
        if not tag_name:
            return

        local_ver = get_local_version()
        if _parse_version(tag_name) <= _parse_version(local_ver):
            return

        download_url = None
        for asset in release_data.get("assets", []):
            if asset.get("name") == ASSET_NAME:
                download_url = asset.get("browser_download_url")
                break

        if not download_url:
            return

        with tempfile.NamedTemporaryFile(suffix=".zip", delete=False) as tmp_file:
            tmp_zip_path = tmp_file.name

        try:
            dl_req = urllib.request.Request(
                download_url,
                headers={"User-Agent": "ARSES-SOUND-PRO-Updater"},
            )
            with urllib.request.urlopen(dl_req, timeout=30) as dl_resp:
                with open(tmp_zip_path, "wb") as out_f:
                    out_f.write(dl_resp.read())

            with zipfile.ZipFile(tmp_zip_path, "r") as zf:
                for member in zf.infolist():
                    norm_name = member.filename.replace("\\", "/").lstrip("/")
                    if not norm_name or norm_name.startswith(".tools/"):
                        continue
                    zf.extract(member, BASE_DIR)

            _save_local_version(tag_name)
        finally:
            if os.path.exists(tmp_zip_path):
                os.remove(tmp_zip_path)

        subprocess.Popen([sys.executable] + sys.argv, cwd=BASE_DIR)
        os._exit(0)
    except Exception:
        # Fail silently if offline or GitHub is unreachable so the app still opens.
        pass
