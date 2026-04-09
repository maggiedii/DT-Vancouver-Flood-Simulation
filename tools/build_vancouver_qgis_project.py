#!/usr/bin/env python3
"""
Create a QGIS project for the downtown Vancouver flood workflow.

The project always adds the available City vector layers and automatically picks up:

- raw orthophoto rasters and LiDAR point clouds when they exist
- processed fallback outputs such as the generated downtown orthophoto, AOI, clipped
  buildings, and clipped floodplain

This keeps Phase 2 and the fallback Phase 3 preprocessing repeatable.
"""

from __future__ import annotations

import pathlib
import sys

from qgis.core import (
    QgsCoordinateReferenceSystem,
    QgsLayerTreeGroup,
    QgsPointCloudLayer,
    QgsProject,
    QgsRasterLayer,
    QgsVectorLayer,
)


REPO_ROOT = pathlib.Path(__file__).resolve().parent.parent
RAW_ROOT = REPO_ROOT / "GIS_Data" / "Raw" / "Vancouver"
ORTHO_ROOT = RAW_ROOT / "Orthophoto2022"
LIDAR_ROOT = RAW_ROOT / "LiDAR2022"
PROCESSED_ROOT = REPO_ROOT / "GIS_Data" / "Processed" / "VancouverDowntown"
PROJECT_PATH = PROCESSED_ROOT / "VancouverDowntown.qgz"
PROCESSED_ORTHO_TIF = PROCESSED_ROOT / "orthophoto" / "downtown_orthophoto.tif"
PROCESSED_AOI = PROCESSED_ROOT / "aoi" / "downtown_aoi.geojson"
PROCESSED_BUILDINGS = PROCESSED_ROOT / "buildings" / "downtown_buildings_height.geojson"
PROCESSED_FLOODPLAIN = PROCESSED_ROOT / "floodplain" / "downtown_floodplain.geojson"

VECTOR_FILES = [
    ("Building Footprints 2015", RAW_ROOT / "building-footprints-2015.geojson"),
    ("Designated Floodplain", RAW_ROOT / "designated-floodplain.geojson"),
]

ORTHO_SUFFIXES = {".tif", ".tiff", ".ecw", ".sid", ".jp2", ".jpeg", ".jpg", ".png"}
LIDAR_SUFFIXES = {".las", ".laz"}


def add_vector_layers(project: QgsProject, root: QgsLayerTreeGroup) -> None:
    group = root.addGroup("City Vector Layers")

    for display_name, path in VECTOR_FILES:
        if not path.exists():
            continue

        layer = QgsVectorLayer(str(path), display_name, "ogr")
        if not layer.isValid():
            print(f"Skipping invalid vector layer: {path}")
            continue

        project.addMapLayer(layer, False)
        group.addLayer(layer)


def add_raster_layers(project: QgsProject, root: QgsLayerTreeGroup) -> int:
    group = root.addGroup("Raw Orthophoto 2022")
    count = 0

    for path in sorted(ORTHO_ROOT.rglob("*")):
        if not path.is_file() or path.suffix.lower() not in ORTHO_SUFFIXES:
            continue

        layer = QgsRasterLayer(str(path), path.stem)
        if not layer.isValid():
            print(f"Skipping invalid raster layer: {path}")
            continue

        project.addMapLayer(layer, False)
        group.addLayer(layer)
        count += 1

    return count


def add_point_cloud_layers(project: QgsProject, root: QgsLayerTreeGroup) -> int:
    group = root.addGroup("Raw LiDAR 2022")
    count = 0

    for path in sorted(LIDAR_ROOT.rglob("*")):
        if not path.is_file() or path.suffix.lower() not in LIDAR_SUFFIXES:
            continue

        layer = QgsPointCloudLayer(str(path), path.stem, "pdal")
        if not layer.isValid():
            print(f"Skipping invalid point-cloud layer: {path}")
            continue

        project.addMapLayer(layer, False)
        group.addLayer(layer)
        count += 1

    return count


def add_processed_outputs(project: QgsProject, root: QgsLayerTreeGroup) -> None:
    basemap_group = root.insertGroup(0, "Fallback Basemap")
    outputs_group = root.addGroup("Processed Downtown Outputs")

    if PROCESSED_ORTHO_TIF.exists():
        raster = QgsRasterLayer(str(PROCESSED_ORTHO_TIF), "Downtown Orthophoto (Fallback)")
        if raster.isValid():
            project.addMapLayer(raster, False)
            basemap_group.addLayer(raster)
        else:
            print(f"Skipping invalid processed orthophoto raster: {PROCESSED_ORTHO_TIF}")

    processed_vectors = [
        ("Downtown AOI", PROCESSED_AOI),
        ("Downtown Buildings (Fallback Heights)", PROCESSED_BUILDINGS),
        ("Downtown Floodplain (Clipped)", PROCESSED_FLOODPLAIN),
    ]

    for display_name, path in processed_vectors:
        if not path.exists():
            continue

        layer = QgsVectorLayer(str(path), display_name, "ogr")
        if not layer.isValid():
            print(f"Skipping invalid processed vector layer: {path}")
            continue

        project.addMapLayer(layer, False)
        outputs_group.addLayer(layer)


def main() -> int:
    PROCESSED_ROOT.mkdir(parents=True, exist_ok=True)

    project = QgsProject.instance()
    project.clear()
    project.setFileName(str(PROJECT_PATH))
    project.setCrs(QgsCoordinateReferenceSystem("EPSG:26910"))
    project.setTitle("Vancouver Downtown Flood Data")

    root = project.layerTreeRoot()
    add_processed_outputs(project, root)
    add_vector_layers(project, root)
    raster_count = add_raster_layers(project, root)
    lidar_count = add_point_cloud_layers(project, root)

    root.addGroup("Expected Downloads")

    if not project.write(str(PROJECT_PATH)):
        print(f"Failed to write QGIS project: {PROJECT_PATH}")
        return 1

    print(f"Saved QGIS project: {PROJECT_PATH}")
    print(f"Orthophoto layers added: {raster_count}")
    print(f"LiDAR layers added: {lidar_count}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
