#!/usr/bin/env python3
"""
Download the compact downtown Vancouver orthophoto and LiDAR tile zips listed in
GIS_Data/Processed/VancouverDowntown/downtown_tile_links.json.

This helper keeps the raw downloads outside Unity's Assets folder.
"""

from __future__ import annotations

import json
import os
import pathlib
import subprocess
import sys
import urllib.request


REPO_ROOT = pathlib.Path(__file__).resolve().parent.parent
LINKS_JSON = REPO_ROOT / "GIS_Data" / "Processed" / "VancouverDowntown" / "downtown_tile_links.json"
RAW_ROOT = REPO_ROOT / "GIS_Data" / "Raw" / "Vancouver"
ORTHOPHOTO_ROOT = RAW_ROOT / "Orthophoto2022"
LIDAR_ROOT = RAW_ROOT / "LiDAR2022"


def download(url: str, destination: pathlib.Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)

    if destination.exists():
        print(f"Skipping existing file: {destination}")
        return

    request = urllib.request.Request(
        url,
        headers={
            "User-Agent": "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36"
        },
    )

    print(f"Downloading {url}")

    try:
        with urllib.request.urlopen(request) as response, open(destination, "wb") as target_file:
            target_file.write(response.read())
    except Exception as error:
        if destination.exists():
            destination.unlink()

        print(f"urllib download failed, falling back to curl: {error}")

        subprocess.run(
            [
                "curl",
                "-L",
                "-f",
                "-A",
                "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36",
                "-o",
                str(destination),
                url,
            ],
            check=True,
        )

    print(f"Saved {destination}")


def main() -> int:
    if not LINKS_JSON.exists():
        print(f"Missing tile-link file: {LINKS_JSON}")
        return 1

    with open(LINKS_JSON, "r", encoding="utf-8") as source_file:
        links = json.load(source_file)

    orthophoto_tiles = links.get("orthophoto_tiles", [])
    lidar_tiles = links.get("lidar_tiles", [])

    for tile in orthophoto_tiles:
        tile_name = tile["name"]
        url = tile.get("ecw_url") or tile.get("mrsid_url")
        if not url:
            continue
        extension = os.path.splitext(url)[1] or ".zip"
        download(url, ORTHOPHOTO_ROOT / f"{tile_name}{extension}")

    for tile in lidar_tiles:
        tile_name = tile["name"]
        url = tile.get("lidar_url")
        if not url:
            continue
        extension = os.path.splitext(url)[1] or ".zip"
        download(url, LIDAR_ROOT / f"{tile_name}{extension}")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
