#!/usr/bin/env python3
"""Serve the iPhone WebGL test build over the local network."""

from __future__ import annotations

import argparse
import http.server
import os
import socket
from pathlib import Path


class WebGLRequestHandler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {
        **http.server.SimpleHTTPRequestHandler.extensions_map,
        ".data": "application/octet-stream",
        ".js": "text/javascript",
        ".mjs": "text/javascript",
        ".wasm": "application/wasm",
        ".json": "application/json",
    }

    def end_headers(self) -> None:
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        super().end_headers()


def local_addresses(port: int) -> list[str]:
    addresses = {"127.0.0.1"}
    try:
        addresses.update(socket.gethostbyname_ex(socket.gethostname())[2])
    except socket.gaierror:
        pass

    # /etc/hostsが127.0.1.1だけを返すLinux環境でも、実際にiPhoneから
    # 到達できる主要LANアドレスを表示します。connectでは通信は発生しません。
    try:
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
            probe.connect(("8.8.8.8", 80))
            addresses.add(probe.getsockname()[0])
    except OSError:
        pass

    return [f"http://{address}:{port}/" for address in sorted(addresses)]


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--directory",
        default="Builds/WebGL-iPhone",
        help="WebGL build directory (default: %(default)s)",
    )
    parser.add_argument("--port", type=int, default=8000)
    args = parser.parse_args()

    directory = Path(args.directory).resolve()
    if not (directory / "index.html").is_file():
        raise SystemExit(f"WebGL build was not found: {directory}")

    os.chdir(directory)
    server = http.server.ThreadingHTTPServer(
        ("0.0.0.0", args.port),
        WebGLRequestHandler,
    )
    print("iPhone Safariで次のLANアドレスを開いてください:")
    for address in local_addresses(args.port):
        print(f"  {address}")
    print("終了: Ctrl+C")
    server.serve_forever()


if __name__ == "__main__":
    main()
