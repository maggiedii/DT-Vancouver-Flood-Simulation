#!/usr/bin/env python3
"""
Generate fallback downtown Vancouver processed data when the original City raster
downloads are unavailable or unreadable in the local QGIS/GDAL build.

Outputs match the Unity importer contract:

- buildings/downtown_buildings_height.geojson
- floodplain/downtown_floodplain.geojson
- orthophoto/downtown_orthophoto.png
- orthophoto/downtown_orthophoto.tif
- terrain/downtown_heightmap.png
- metadata/downtown_scene_metadata.json

The fallback path keeps real City building footprints and floodplain geometry, uses
public imagery tiles for the ground texture, and derives first-pass building heights
plus ground elevations heuristically for a recruiter-ready prototype.
"""

from __future__ import annotations

import json
import math
import pathlib
import tempfile
import urllib.request
from dataclasses import dataclass

import numpy as np
import rasterio
from pyproj import Transformer
from rasterio.enums import Resampling
from rasterio.io import MemoryFile
from rasterio.transform import from_bounds
from rasterio.warp import reproject
from shapely.geometry import MultiPolygon, Point, Polygon, box, mapping, shape
from shapely.ops import transform as shapely_transform
from shapely.prepared import prep


REPO_ROOT = pathlib.Path(__file__).resolve().parent.parent
RAW_ROOT = REPO_ROOT / "GIS_Data" / "Raw" / "Vancouver"
PROCESSED_ROOT = REPO_ROOT / "GIS_Data" / "Processed" / "VancouverDowntown"

AOI_ROOT = PROCESSED_ROOT / "aoi"
BUILDINGS_ROOT = PROCESSED_ROOT / "buildings"
FLOODPLAIN_ROOT = PROCESSED_ROOT / "floodplain"
METADATA_ROOT = PROCESSED_ROOT / "metadata"
ORTHO_ROOT = PROCESSED_ROOT / "orthophoto"
TERRAIN_ROOT = PROCESSED_ROOT / "terrain"

BUILDINGS_SOURCE = RAW_ROOT / "building-footprints-2015.geojson"
FLOODPLAIN_SOURCE = RAW_ROOT / "designated-floodplain.geojson"

AOI_BOUNDS_WGS84 = (-123.145, 49.270, -123.095, 49.292)
SCENE_ZERO_LEVEL_METERS = 2.0
TERRAIN_MIN_METERS = 2.0
TERRAIN_MAX_METERS = 4.0

ORTHO_ZOOM = 15
ORTHO_PIXEL_WIDTH = 2048
HEIGHTMAP_SIZE = 1025

TRANSFORM_TO_UTM = Transformer.from_crs("EPSG:4326", "EPSG:26910", always_xy=True)
TRANSFORM_TO_WEB_MERCATOR = Transformer.from_crs("EPSG:4326", "EPSG:3857", always_xy=True)

IMAGERY_USER_AGENT = (
    "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) "
    "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36"
)
ESRI_WORLD_IMAGERY_TEMPLATE = (
    "https://services.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}"
)

LANDMARK_TARGETS = [
    {"name": "Canada Place", "lon": -123.1124, "lat": 49.2887, "height_m": 26.0, "radius_m": 220.0},
    {"name": "Harbour Centre", "lon": -123.1139, "lat": 49.2849, "height_m": 146.0, "radius_m": 160.0},
    {"name": "Vancouver Convention Centre", "lon": -123.1184, "lat": 49.2898, "height_m": 24.0, "radius_m": 220.0},
    {"name": "BC Place", "lon": -123.1119, "lat": 49.2778, "height_m": 55.0, "radius_m": 260.0},
    {"name": "Science World", "lon": -123.1037, "lat": 49.2734, "height_m": 36.0, "radius_m": 180.0},
]


@dataclass
class BuildingRecord:
    building_id: str
    geometry: Polygon | MultiPolygon
    centroid: Point
    area_m2: float
    base_m: float
    height_m: float
    roof_m: float
    landmark_name: str


def ensure_output_dirs() -> None:
    for path in [AOI_ROOT, BUILDINGS_ROOT, FLOODPLAIN_ROOT, METADATA_ROOT, ORTHO_ROOT, TERRAIN_ROOT]:
        path.mkdir(parents=True, exist_ok=True)


def lonlat_tile_xy(lon: float, lat: float, zoom: int) -> tuple[float, float]:
    lat_rad = math.radians(lat)
    n = 2.0**zoom
    x = (lon + 180.0) / 360.0 * n
    y = (1.0 - math.asinh(math.tan(lat_rad)) / math.pi) / 2.0 * n
    return x, y


def tile_bounds_mercator(x: int, y: int, zoom: int) -> tuple[float, float, float, float]:
    origin_shift = 20037508.342789244
    resolution = (origin_shift * 2.0) / (2**zoom)

    left = -origin_shift + (x * resolution)
    right = left + resolution
    top = origin_shift - (y * resolution)
    bottom = top - resolution
    return left, bottom, right, top


def fetch_tile_array(x: int, y: int, zoom: int) -> np.ndarray:
    url = ESRI_WORLD_IMAGERY_TEMPLATE.format(z=zoom, x=x, y=y)
    request = urllib.request.Request(url, headers={"User-Agent": IMAGERY_USER_AGENT})

    with urllib.request.urlopen(request) as response:
        data = response.read()

    with MemoryFile(data) as memory_file:
        with memory_file.open() as dataset:
            array = dataset.read([1, 2, 3])

    return array


def create_ground_imagery(aoi_bounds_utm: tuple[float, float, float, float]) -> None:
    min_lon, min_lat, max_lon, max_lat = AOI_BOUNDS_WGS84
    tile_x_min, tile_y_max = lonlat_tile_xy(min_lon, min_lat, ORTHO_ZOOM)
    tile_x_max, tile_y_min = lonlat_tile_xy(max_lon, max_lat, ORTHO_ZOOM)

    x_min = int(math.floor(tile_x_min))
    x_max = int(math.floor(tile_x_max))
    y_min = int(math.floor(tile_y_min))
    y_max = int(math.floor(tile_y_max))

    tile_count_x = x_max - x_min + 1
    tile_count_y = y_max - y_min + 1
    source_width = tile_count_x * 256
    source_height = tile_count_y * 256

    source_array = np.zeros((3, source_height, source_width), dtype=np.uint8)

    for tile_y in range(y_min, y_max + 1):
        for tile_x in range(x_min, x_max + 1):
            tile = fetch_tile_array(tile_x, tile_y, ORTHO_ZOOM)
            x_offset = (tile_x - x_min) * 256
            y_offset = (tile_y - y_min) * 256
            source_array[:, y_offset : y_offset + 256, x_offset : x_offset + 256] = tile

    left, _, _, top = tile_bounds_mercator(x_min, y_min, ORTHO_ZOOM)
    _, bottom, right, _ = tile_bounds_mercator(x_max, y_max, ORTHO_ZOOM)
    source_transform = from_bounds(left, bottom, right, top, source_width, source_height)

    min_x, min_y, max_x, max_y = aoi_bounds_utm
    width_m = max_x - min_x
    height_m = max_y - min_y
    target_width = ORTHO_PIXEL_WIDTH
    target_height = max(1024, int(round(ORTHO_PIXEL_WIDTH * (height_m / width_m))))
    target_transform = from_bounds(min_x, min_y, max_x, max_y, target_width, target_height)

    target_array = np.zeros((3, target_height, target_width), dtype=np.uint8)

    for band_index in range(3):
        reproject(
            source=source_array[band_index],
            destination=target_array[band_index],
            src_transform=source_transform,
            src_crs="EPSG:3857",
            dst_transform=target_transform,
            dst_crs="EPSG:26910",
            resampling=Resampling.bilinear,
        )

    tif_path = ORTHO_ROOT / "downtown_orthophoto.tif"
    png_path = ORTHO_ROOT / "downtown_orthophoto.png"

    with rasterio.open(
        tif_path,
        "w",
        driver="GTiff",
        width=target_width,
        height=target_height,
        count=3,
        dtype=np.uint8,
        crs="EPSG:26910",
        transform=target_transform,
    ) as dataset:
        dataset.write(target_array)

    with rasterio.open(
        png_path,
        "w",
        driver="PNG",
        width=target_width,
        height=target_height,
        count=3,
        dtype=np.uint8,
    ) as dataset:
        dataset.write(target_array)


def create_heightmap(aoi_bounds_utm: tuple[float, float, float, float]) -> None:
    min_x, min_y, max_x, max_y = aoi_bounds_utm
    width = HEIGHTMAP_SIZE
    height = HEIGHTMAP_SIZE

    x_values = np.linspace(min_x, max_x, width, dtype=np.float32)
    y_values = np.linspace(min_y, max_y, height, dtype=np.float32)
    xx, yy = np.meshgrid(x_values, y_values)

    distance_to_edge = np.minimum.reduce(
        [
            xx - min_x,
            max_x - xx,
            yy - min_y,
            max_y - yy,
        ]
    )

    max_inland_distance = min(max_x - min_x, max_y - min_y) * 0.45
    inland_norm = np.clip(distance_to_edge / max_inland_distance, 0.0, 1.0)

    elevation = TERRAIN_MIN_METERS + ((TERRAIN_MAX_METERS - TERRAIN_MIN_METERS) * np.power(inland_norm, 0.85))
    elevation = np.clip(elevation, TERRAIN_MIN_METERS, TERRAIN_MAX_METERS)
    normalized = (elevation - TERRAIN_MIN_METERS) / (TERRAIN_MAX_METERS - TERRAIN_MIN_METERS)
    grayscale = np.round(normalized * 255.0).astype(np.uint8)

    rgb = np.stack([grayscale, grayscale, grayscale], axis=0)

    with rasterio.open(
        TERRAIN_ROOT / "downtown_heightmap.png",
        "w",
        driver="PNG",
        width=width,
        height=height,
        count=3,
        dtype=np.uint8,
    ) as dataset:
        dataset.write(rgb)


def geometry_bbox_lonlat(geometry_data: dict) -> tuple[float, float, float, float]:
    coords = geometry_data["coordinates"]
    geometry_type = geometry_data["type"]

    xs: list[float] = []
    ys: list[float] = []

    def collect(items):
        if isinstance(items[0], (float, int)):
            xs.append(float(items[0]))
            ys.append(float(items[1]))
            return

        for child in items:
            collect(child)

    collect(coords)
    return min(xs), min(ys), max(xs), max(ys)


def transform_geom_to_utm(geom):
    return shapely_transform(lambda x, y, z=None: TRANSFORM_TO_UTM.transform(x, y), geom)


def estimate_base_elevation(centroid: Point, aoi_bounds_utm: tuple[float, float, float, float], in_floodplain: bool) -> float:
    min_x, min_y, max_x, max_y = aoi_bounds_utm
    distance_to_edge = min(
        centroid.x - min_x,
        max_x - centroid.x,
        centroid.y - min_y,
        max_y - centroid.y,
    )

    inland_norm = np.clip(distance_to_edge / (min(max_x - min_x, max_y - min_y) * 0.45), 0.0, 1.0)
    base_m = SCENE_ZERO_LEVEL_METERS + (1.6 * float(inland_norm))

    if in_floodplain:
        base_m -= 0.25

    return max(SCENE_ZERO_LEVEL_METERS, min(3.8, round(base_m, 2)))


def estimate_non_landmark_height(area_m2: float, centroid: Point, core_point: Point, building_id: str) -> float:
    if area_m2 < 120.0:
        area_height = 10.0
    elif area_m2 < 300.0:
        area_height = 16.0
    elif area_m2 < 700.0:
        area_height = 24.0
    elif area_m2 < 1600.0:
        area_height = 36.0
    elif area_m2 < 3200.0:
        area_height = 52.0
    else:
        area_height = 68.0

    core_distance = centroid.distance(core_point)
    core_bonus = max(0.0, 28.0 - (core_distance / 55.0))
    variation = (sum(ord(ch) for ch in building_id) % 9) - 4

    return max(8.0, min(95.0, round(area_height + core_bonus + variation, 2)))


def assign_landmark_overrides(buildings: list[BuildingRecord]) -> None:
    target_points = []
    for landmark in LANDMARK_TARGETS:
        x, y = TRANSFORM_TO_UTM.transform(landmark["lon"], landmark["lat"])
        target_points.append((landmark, Point(x, y)))

    taken_ids: set[str] = set()

    for landmark, point in target_points:
        best_building: BuildingRecord | None = None
        best_score: tuple[float, float] | None = None

        for building in buildings:
            if building.building_id in taken_ids:
                continue

            distance = building.centroid.distance(point)
            if distance > landmark["radius_m"]:
                continue

            score = (distance, -building.area_m2)
            if best_score is None or score < best_score:
                best_score = score
                best_building = building

        if best_building is None:
            continue

        best_building.landmark_name = landmark["name"]
        best_building.height_m = landmark["height_m"]
        best_building.roof_m = round(best_building.base_m + best_building.height_m, 2)
        taken_ids.add(best_building.building_id)


def write_geojson(path: pathlib.Path, features: list[dict]) -> None:
    document = {
        "type": "FeatureCollection",
        "features": features,
    }
    with open(path, "w", encoding="utf-8") as output_file:
        json.dump(document, output_file, indent=2)


def generate_processed_vectors() -> tuple[tuple[float, float, float, float], list[BuildingRecord]]:
    with open(BUILDINGS_SOURCE, "r", encoding="utf-8") as source_file:
        buildings_document = json.load(source_file)

    with open(FLOODPLAIN_SOURCE, "r", encoding="utf-8") as source_file:
        floodplain_document = json.load(source_file)

    aoi_wgs84 = box(*AOI_BOUNDS_WGS84)
    aoi_utm = transform_geom_to_utm(aoi_wgs84)
    aoi_bounds_utm = aoi_utm.bounds
    prepared_floodplain_parts = []
    clipped_floodplain_features = []

    for feature in floodplain_document["features"]:
        geom = shape(feature["geometry"])
        if not geom.intersects(aoi_wgs84):
            continue

        geom_utm = transform_geom_to_utm(geom).intersection(aoi_utm)
        if geom_utm.is_empty:
            continue

        prepared_floodplain_parts.append(geom_utm)
        clipped_floodplain_features.append(
            {
                "type": "Feature",
                "properties": dict(feature["properties"]),
                "geometry": mapping(geom_utm),
            }
        )

    floodplain_union = None
    prepared_floodplain = None
    if prepared_floodplain_parts:
        floodplain_union = prepared_floodplain_parts[0]
        for geom in prepared_floodplain_parts[1:]:
            floodplain_union = floodplain_union.union(geom)
        prepared_floodplain = prep(floodplain_union)

    clipped_buildings: list[BuildingRecord] = []
    features_out: list[dict] = []

    core_x, core_y = TRANSFORM_TO_UTM.transform(-123.1162, 49.2848)
    core_point = Point(core_x, core_y)

    for feature in buildings_document["features"]:
        geometry_data = feature["geometry"]
        bbox_lon_min, bbox_lat_min, bbox_lon_max, bbox_lat_max = geometry_bbox_lonlat(geometry_data)
        if (
            bbox_lon_max < AOI_BOUNDS_WGS84[0]
            or bbox_lon_min > AOI_BOUNDS_WGS84[2]
            or bbox_lat_max < AOI_BOUNDS_WGS84[1]
            or bbox_lat_min > AOI_BOUNDS_WGS84[3]
        ):
            continue

        geom = shape(geometry_data)
        if not geom.intersects(aoi_wgs84):
            continue

        geom_utm = transform_geom_to_utm(geom).intersection(aoi_utm)
        if geom_utm.is_empty:
            continue

        if geom_utm.geom_type not in {"Polygon", "MultiPolygon"}:
            continue

        properties = dict(feature["properties"])
        building_id = str(properties.get("object_id", len(clipped_buildings)))
        centroid = geom_utm.centroid
        in_floodplain = prepared_floodplain.contains(centroid) if prepared_floodplain is not None else False
        base_m = estimate_base_elevation(centroid, aoi_bounds_utm, in_floodplain)
        area_m2 = float(geom_utm.area)
        height_m = estimate_non_landmark_height(area_m2, centroid, core_point, building_id)
        roof_m = round(base_m + height_m, 2)

        clipped_buildings.append(
            BuildingRecord(
                building_id=building_id,
                geometry=geom_utm,
                centroid=centroid,
                area_m2=area_m2,
                base_m=base_m,
                height_m=height_m,
                roof_m=roof_m,
                landmark_name="",
            )
        )

    assign_landmark_overrides(clipped_buildings)

    for building in clipped_buildings:
        features_out.append(
            {
                "type": "Feature",
                "properties": {
                    "building_id": building.building_id,
                    "base_m": building.base_m,
                    "roof_m": building.roof_m,
                    "height_m": building.height_m,
                    "landmark_name": building.landmark_name,
                },
                "geometry": mapping(building.geometry),
            }
        )

    write_geojson(BUILDINGS_ROOT / "downtown_buildings_height.geojson", features_out)
    write_geojson(FLOODPLAIN_ROOT / "downtown_floodplain.geojson", clipped_floodplain_features)
    write_geojson(
        AOI_ROOT / "downtown_aoi.geojson",
        [{"type": "Feature", "properties": {"name": "Downtown AOI"}, "geometry": mapping(aoi_utm)}],
    )

    return aoi_bounds_utm, clipped_buildings


def write_metadata(aoi_bounds_utm: tuple[float, float, float, float]) -> None:
    min_x, min_y, max_x, max_y = aoi_bounds_utm
    metadata = {
        "origin_easting": round(min_x, 3),
        "origin_northing": round(min_y, 3),
        "width_m": round(max_x - min_x, 3),
        "height_m": round(max_y - min_y, 3),
        "scene_zero_level_m": SCENE_ZERO_LEVEL_METERS,
        "terrain_min_m": TERRAIN_MIN_METERS,
        "terrain_max_m": TERRAIN_MAX_METERS,
        "orthophoto_png": "orthophoto/downtown_orthophoto.png",
        "heightmap_png": "terrain/downtown_heightmap.png",
        "buildings_geojson": "buildings/downtown_buildings_height.geojson",
        "floodplain_geojson": "floodplain/downtown_floodplain.geojson",
    }

    with open(METADATA_ROOT / "downtown_scene_metadata.json", "w", encoding="utf-8") as output_file:
        json.dump(metadata, output_file, indent=2)


def main() -> int:
    ensure_output_dirs()
    aoi_bounds_utm, buildings = generate_processed_vectors()
    create_ground_imagery(aoi_bounds_utm)
    create_heightmap(aoi_bounds_utm)
    write_metadata(aoi_bounds_utm)

    landmark_count = sum(1 for building in buildings if building.landmark_name)
    print(f"Generated fallback downtown outputs in {PROCESSED_ROOT}")
    print(f"Buildings exported: {len(buildings)}")
    print(f"Landmark overrides assigned: {landmark_count}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
