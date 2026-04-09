# GIS Data Workspace

Keep raw and processed GIS source files here so Unity does not try to import large downloads directly into `Assets`.

## Folders

- `Raw/Vancouver` for official unedited downloads from the City of Vancouver
- `Processed/VancouverDowntown` for QGIS clips, filtered tile guides, and cleaned exports

## Recommended workflow

1. Run `python3 tools/download_vancouver_gis_data.py`
2. Open the downloaded files in QGIS
3. Clip them to your downtown Vancouver area of interest
4. Move only the smaller files you really need into Unity later

## Why this folder is outside `Assets`

Unity becomes slow and cluttered if you import large raw GIS downloads directly into the project.
