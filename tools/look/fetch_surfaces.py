"""Fetch the free (CC0) scanned surfaces the Look Revamp uses and pack them for the world shader.

For every row: <name>_C.jpg colour, <name>_N.jpg normal (OpenGL), <name>_M.jpg mask (R ambient occlusion, G roughness,
B height, or metal when the row says so). Run with a Python that has Pillow and numpy:
    python tools/look/fetch_surfaces.py <download cache folder> [name ...]
Writes the pictures to Assets/NeonSyndicate/Resources/Look/Surfaces and the credits rows to
Assets/NeonSyndicate/Resources/Look/CREDITS_surfaces.txt.
"""
import hashlib, io, json, os, sys
from concurrent.futures import ThreadPoolExecutor
from urllib.request import Request, urlopen
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(os.path.join(HERE, "..", "..", "Assets", "NeonSyndicate", "Resources", "Look", "Surfaces"))
CACHE = sys.argv[1]
ONLY = set(sys.argv[2:])
# name: (source id, resolution, blue channel, tile size in metres)
ROWS = {
    "StoneAshlar": ("large_sandstone_blocks_01", "2k", "height", 3.0),
    "StoneOld": ("medieval_wall_02", "2k", "height", 3.5),
    "StoneRough": ("rough_block_wall", "2k", "height", 3.04),
    "StoneCastle": ("medieval_blocks_03", "2k", "height", 2.0),
    "StoneTrim": ("worn_rock_natural_01", "2k", "height", 2.0),
    "StoneMossy": ("mossy_sandstone", "2k", "height", 2.0),
    "BrickRed": ("red_brick_03", "2k", "height", 1.0),
    "BrickOld": ("brick_wall_001", "2k", "height", 3.0),
    "BrickDark": ("factory_brick", "2k", "height", 1.5),
    "Concrete": ("concrete_wall_003", "2k", "height", 3.0),
    "ConcreteWorn": ("concrete_floor_worn_001", "2k", "height", 3.0),
    "Plaster": ("beige_wall_001", "2k", "height", 3.0),
    "PlasterOld": ("painted_plaster_wall", "2k", "height", 2.0),
    "RoofSlate": ("roof_slates_03", "2k", "height", 3.0),
    "RoofClay": ("clay_roof_tiles_02", "2k", "height", 2.5),
    "RoofGravel": ("gravel_concrete_03", "2k", "height", 2.1),
    "MetalPlate": ("metal_plate", "2k", "metal", 0.5),
    "MetalPlate2": ("blue_metal_plate", "2k", "metal", 2.5),
    "MetalRust": ("rusty_metal_02", "2k", "metal", 1.0),
    "MetalPainted": ("green_metal_rust", "2k", "metal", 1.0),
    "MetalCorrugated": ("corrugated_iron_02", "2k", "metal", 2.7),
    "WoodPlanks": ("weathered_brown_planks", "2k", "height", 1.8),
    "WoodDark": ("dark_wood", "2k", "height", 2.0),
    "WoodFloor": ("wood_floor", "2k", "height", 1.7),
    "Bark": ("bark_brown_02", "2k", "height", 1.0),
    "BarkPalm": ("palm_tree_bark", "2k", "height", 1.3),
    "Asphalt": ("asphalt_02", "2k", "height", 3.0),
    "PavingSlabs": ("stone_tiles_02", "2k", "height", 2.0),
    "PavingLarge": ("large_grey_tiles", "2k", "height", 3.0),
    "Cobbles": ("cobblestone_floor_08", "2k", "height", 2.0),
    "CobblesLarge": ("cobblestone_large_01", "2k", "height", 4.0),
    "Grass": ("leafy_grass", "2k", "height", 2.0),
    "GrassSparse": ("sparse_grass", "2k", "height", 2.0),
    "ForestFloor": ("forest_ground_04", "2k", "height", 3.15),
    "Soil": ("brown_mud_leaves_01", "2k", "height", 1.3),
    "Dirt": ("dirt", "2k", "height", 2.0),
    "Sand": ("sand_01", "2k", "height", 1.5),
    "SandGravel": ("gravelly_sand", "2k", "height", 2.48),
    "RedEarth": ("red_laterite_soil_stones", "2k", "height", 2.0),
    "RockCliff": ("rock_face_03", "2k", "height", 2.7),
    "RockDry": ("rock_boulder_dry", "2k", "height", 1.8),
    "RockMossy": ("mossy_rock", "2k", "height", 3.0),
    "RiverBed": ("ganges_river_pebbles", "2k", "height", 2.16),
    "Snow": ("snow_02", "2k", "height", 2.0),
    "MarbleFloor": ("marble_01", "2k", "height", 1.5),
    "FloorTiles": ("floor_tiles_06", "2k", "height", 3.0),
    "Leather": ("brown_leather", "1k", "height", 0.4),
    "Denim": ("denim_fabric", "1k", "height", 0.1),
    "Linen": ("rough_linen", "1k", "height", 0.27),
}
HEADERS = {"User-Agent": "look-art-fetch/1.0"}


def get(url, md5=None):
    os.makedirs(CACHE, exist_ok=True)
    path = os.path.join(CACHE, hashlib.sha1(url.encode()).hexdigest() + os.path.splitext(url)[1])
    if os.path.exists(path):
        return open(path, "rb").read()
    error = None
    for _ in range(4):
        try:
            data = urlopen(Request(url, headers=HEADERS), timeout=120).read()
            if md5 and hashlib.md5(data).hexdigest() != md5:
                raise IOError("md5 differs for " + url)
            with open(path, "wb") as f:
                f.write(data)
            return data
        except Exception as e:  # try again, then say what went wrong
            error = e
    raise error


def picture(files, keys, res):
    for key in keys:
        if key in files and res in files[key]:
            f = files[key][res]
            f = f.get("jpg") or f.get("png")
            if f:
                return Image.open(io.BytesIO(get(f["url"], f["md5"])))
    return None


def gray(im, size, fallback):
    if im is None:
        return np.full((size[1], size[0]), fallback, np.uint8)
    a = np.asarray(im)
    if a.dtype != np.uint8:
        a = a.astype(np.float32)
        a = ((a - a.min()) / max(1e-6, a.max() - a.min()) * 255).astype(np.uint8)
    if a.ndim == 3:
        a = a[..., 0]
    im = Image.fromarray(a)
    return np.asarray(im if im.size == size else im.resize(size, Image.LANCZOS))


def one(name):
    source, res, blue, tile = ROWS[name]
    files = json.loads(get("https://api.polyhaven.com/files/" + source))
    info = json.loads(get("https://api.polyhaven.com/info/" + source))
    col = picture(files, ("Diffuse", "diffuse", "col_01", "Color"), res).convert("RGB")
    nor = picture(files, ("nor_gl",), res).convert("RGB")
    size = col.size
    ao = gray(picture(files, ("AO",), res), size, 255)
    rough = gray(picture(files, ("Rough",), res), size, 200)
    if blue == "metal":
        third = gray(picture(files, ("Metal",), res), size, 255)
    else:
        third = gray(picture(files, ("Displacement",), res), size, 128).astype(np.float32)
        lo, hi = np.percentile(third, 1), np.percentile(third, 99)
        third = np.clip((third - lo) / max(1.0, hi - lo) * 255, 0, 255).astype(np.uint8)
    os.makedirs(OUT, exist_ok=True)
    col.save(os.path.join(OUT, name + "_C.jpg"), quality=92, subsampling=0)
    nor.save(os.path.join(OUT, name + "_N.jpg"), quality=94, subsampling=0)
    Image.fromarray(np.dstack([ao, rough, third])).save(os.path.join(OUT, name + "_M.jpg"), quality=92, subsampling=0)
    mean = np.asarray(col.resize((64, 64), Image.BOX), np.float32).reshape(-1, 3).mean(0) / 255
    authors = ", ".join(info.get("authors", {}).keys())
    return "%s | %s | Poly Haven, by %s | CC0 | tile %.2f m | mean colour %.3f %.3f %.3f" % (
        name, source, authors, tile, mean[0], mean[1], mean[2])


names = [n for n in ROWS if not ONLY or n in ONLY]
lines, bad = [], []
with ThreadPoolExecutor(6) as pool:
    for name, job in [(n, pool.submit(one, n)) for n in names]:
        try:
            lines.append(job.result())
        except Exception as e:
            bad.append("%s: %s" % (name, e))
credits = os.path.join(OUT, "..", "CREDITS_surfaces.txt")
old = {}
if os.path.exists(credits):
    for row in open(credits, encoding="ascii"):
        if " | " in row:
            old[row.split(" | ")[0]] = row.strip()
for row in lines:
    old[row.split(" | ")[0]] = row
with open(credits, "w", encoding="ascii", newline="\n", errors="replace") as f:
    f.write("Scanned surfaces (all CC0, public domain): name | source id | creator | license | size | mean colour\n")
    for key in sorted(old):
        if key in ROWS:
            f.write(old[key] + "\n")
print("made", len(lines), "failed", bad)
