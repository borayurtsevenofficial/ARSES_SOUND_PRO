import ctypes
import os
import socket
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import threading
import time
import urllib.request
import uvicorn
import webview

from server import app
from updater import check_and_update


def find_free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def start_server(port: int):
    uvicorn.run(app, host="127.0.0.1", port=port, log_level="warning")


def wait_for_server(url: str, timeout: float = 10.0):
    deadline = time.time() + timeout
    while time.time() < deadline:
        try:
            with urllib.request.urlopen(url, timeout=1):
                return True
        except Exception:
            time.sleep(0.15)
    return False


def apply_window_style():
    """Apply Windows 11/10 dark titlebar and custom app_icon.ico."""
    try:
        user32 = ctypes.windll.user32
        dwmapi = ctypes.windll.dwmapi
        hwnd = None
        for _ in range(30):
            hwnd = user32.FindWindowW(None, "ARSES SOUND MUSİC GENERATOR PRO")
            if hwnd:
                break
            time.sleep(0.1)
        if not hwnd:
            return
        dark_mode = ctypes.c_int(1)
        dwmapi.DwmSetWindowAttribute(hwnd, 20, ctypes.byref(dark_mode), ctypes.sizeof(dark_mode))
        dwmapi.DwmSetWindowAttribute(hwnd, 19, ctypes.byref(dark_mode), ctypes.sizeof(dark_mode))
        user32.SetWindowPos(hwnd, 0, 0, 0, 0, 0, 0x0027)
        icon_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "app_icon.ico")
        if os.path.exists(icon_path):
            hicon = user32.LoadImageW(None, icon_path, 1, 0, 0, 0x00000010 | 0x00000040)
            if hicon:
                user32.SendMessageW(hwnd, 0x0080, 0, hicon)
                user32.SendMessageW(hwnd, 0x0080, 1, hicon)
    except Exception:
        pass


if __name__ == "__main__":
    threading.Thread(target=check_and_update, daemon=True).start()
    port = find_free_port()
    server_url = f"http://127.0.0.1:{port}"
    server_thread = threading.Thread(target=start_server, args=(port,), daemon=True)
    server_thread.start()
    wait_for_server(server_url)

    webview.create_window(
        title="ARSES SOUND MUSİC GENERATOR PRO",
        url=server_url,
        width=620,
        height=720,
        min_size=(480, 580),
        background_color="#0d0d0d",
    )
    threading.Thread(target=apply_window_style, daemon=True).start()
    webview.start()
    os._exit(0)
