import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import threading
import time
import urllib.request
import uvicorn
import webview

from server import app
from updater import check_and_update


def start_server():
    uvicorn.run(app, host="127.0.0.1", port=8000, log_level="warning")


def wait_for_server(url: str, timeout: float = 10.0):
    deadline = time.time() + timeout
    while time.time() < deadline:
        try:
            with urllib.request.urlopen(url, timeout=1):
                return True
        except Exception:
            time.sleep(0.15)
    return False


if __name__ == "__main__":
    check_and_update()
    server_thread = threading.Thread(target=start_server, daemon=True)
    server_thread.start()
    wait_for_server("http://127.0.0.1:8000")

    webview.create_window(
        title="ARSES SOUND MUSİC GENERATOR PRO",
        url="http://127.0.0.1:8000",
        width=620,
        height=720,
        min_size=(480, 580),
        background_color="#0d0d0d",
    )
    webview.start()
    os._exit(0)
