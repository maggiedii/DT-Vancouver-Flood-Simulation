#!/usr/bin/env python3

import json
import subprocess
from pathlib import Path


PROJECT_ROOT = Path(__file__).resolve().parents[1]
RAW_DIR = PROJECT_ROOT / "GIS_Data" / "Raw" / "Vancouver"
PROCESSED_DIR = PROJECT_ROOT / "GIS_Data" / "Processed" / "VancouverDowntown"

VECTOR_EXPORTS = {
    "designated-floodplain.geojson": "https://opendata.vancouver.ca/api/explore/v2.1/catalog/datasets/designated-floodplain/exports/geojson?lang=en&timezone=America%2FVancouver",
    "building-footprints-2015.geojson": "https://opendata.vancouver.ca/api/explore/v2.1/catalog/datasets/building-footprints-2015/exports/geojson?lang=en&timezone=America%2FVancouver",
}

METADATA_EXPORTS = {
    "digital-elevation-model-metadata.json": "https://opendata.vancouver.ca/api/explore/v2.1/catalog/datasets/digital-elevation-model",
    "orthophoto-imagery-2022-metadata.json": "https://opendata.vancouver.ca/api/explore/v2.1/catalog/datasets/orthophoto-imagery-2022/records?limit=-1",
    "lidar-2022-metadata.json": "https://opendata.vancouver.ca/api/explore/v2.1/catalog/datasets/lidar-2022/records?limit=-1",
}

# Downtown Vancouver waterfront and False Creek starter extent.
DOWNTOWN_BOUNDS = {
    "min_lon": -123.145,
    "max_lon": -123.095,
    "min_lat": 49.270,
    "max_lat": 49.292,
}


def curl_download(url: str, target: Path) -> None:
    target.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(
        ["curl", "-sL", url, "-o", str(target)],
        check=True,
    )


def curl_json(url: str) -> dict:
    response = subprocess.run(
        ["curl", "-sL", url],
        check=True,
        capture_output=True,
        text=True,
    )
    return json.loads(response.stdout)


def intersects_downtown(record: dict) -> bool:
    point = record.get("geo_point_2d") or {}
    lon = point.get("lon")
    lat = point.get("lat")

    if lon is None or lat is None:
        return False

    return (
        DOWNTOWN_BOUNDS["min_lon"] <= lon <= DOWNTOWN_BOUNDS["max_lon"]
        and DOWNTOWN_BOUNDS["min_lat"] <= lat <= DOWNTOWN_BOUNDS["max_lat"]
    )


def write_downtown_tile_guides(orthophoto_path: Path, lidar_path: Path) -> None:
    orthophoto_data = json.loads(orthophoto_path.read_text())
    lidar_data = json.loads(lidar_path.read_text())

    orthophoto_tiles = []
    for record in orthophoto_data.get("results", []):
        if intersects_downtown(record):
            orthophoto_tiles.append(
                {
                    "name": record.get("name"),
                    "mrsid_url": record.get("mrsid_url"),
                    "ecw_url": record.get("ecw_url"),
                }
            )

    lidar_tiles = []
    for record in lidar_data.get("results", []):
        if intersects_downtown(record):
            lidar_tiles.append(
                {
                    "name": record.get("name"),
                    "lidar_url": record.get("lidar_url"),
                }
            )

    tile_guide = {
        "downtown_bounds": DOWNTOWN_BOUNDS,
        "orthophoto_tiles": orthophoto_tiles,
        "lidar_tiles": lidar_tiles,
    }

    guide_json_path = PROCESSED_DIR / "downtown_tile_links.json"
    guide_md_path = PROCESSED_DIR / "downtown_tile_links.md"

    guide_json_path.write_text(json.dumps(tile_guide, indent=2))

    md_lines = [
        "# Downtown Vancouver tile links",
        "",
        "These links were filtered automatically from the City of Vancouver open-data metadata using a simple downtown Vancouver bounding box.",
        "",
        "## Orthophoto 2022",
    ]

    if orthophoto_tiles:
        for tile in orthophoto_tiles:
            md_lines.append(f"- `{tile['name']}`")
            md_lines.append(f"  - MrSID: {tile['mrsid_url']}")
            md_lines.append(f"  - ECW: {tile['ecw_url']}")
    else:
        md_lines.append("- No orthophoto tiles matched the current downtown bounds.")

    md_lines.extend(["", "## LiDAR 2022"])

    if lidar_tiles:
        for tile in lidar_tiles:
            md_lines.append(f"- `{tile['name']}`")
            md_lines.append(f"  - ZIP: {tile['lidar_url']}")
    else:
        md_lines.append("- No LiDAR tiles matched the current downtown bounds.")

    guide_md_path.write_text("\n".join(md_lines) + "\n")


def write_dem_guide(dem_metadata_path: Path) -> None:
    dem_zip_url = "https://webtransfer.vancouver.ca/opendata/TIF/DEM_2013_TIF.zip"

    guide_path = PROCESSED_DIR / "digital_elevation_model_guide.md"
    guide_path.write_text(
        "\n".join(
            [
                "# Digital elevation model guide",
                "",
                "The City of Vancouver DEM is not exposed as a normal feature layer in the current portal.",
                "Use the official download below when you are ready for a large raster download.",
                "",
                f"- Official DEM ZIP: {dem_zip_url}",
                "",
                "Notes:",
                "- Source year: 2013 LiDAR-derived DEM",
                "- Coordinate system: UTM Zone 10, NAD83 (CSRS)",
                "- Portal metadata saved in `GIS_Data/Raw/Vancouver/digital-elevation-model-metadata.json`",
            ]
        )
        + "\n"
    )


def main() -> None:
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    PROCESSED_DIR.mkdir(parents=True, exist_ok=True)

    print("Downloading official Vancouver vector layers...")
    for filename, url in VECTOR_EXPORTS.items():
        target = RAW_DIR / filename
        curl_download(url, target)
        print(f"Saved {target}")

    print("Downloading official dataset metadata for tile-based sources...")
    metadata_paths = {}
    for filename, url in METADATA_EXPORTS.items():
        target = RAW_DIR / filename
        curl_download(url, target)
        metadata_paths[filename] = target
        print(f"Saved {target}")

    print("Building downtown tile guide...")
    write_downtown_tile_guides(
        metadata_paths["orthophoto-imagery-2022-metadata.json"],
        metadata_paths["lidar-2022-metadata.json"],
    )
    write_dem_guide(metadata_paths["digital-elevation-model-metadata.json"])

    print("Done.")
    print(f"Raw data folder: {RAW_DIR}")
    print(f"Processed guide folder: {PROCESSED_DIR}")


if __name__ == "__main__":
    main()
