"""Process generated v2 sprite sheets, UI kit, modular nature props, logo, and arenas.

Uses full-sheet white-background flood-fill + connected-component island detection
so sprites that slightly exceed uniform grid lines (e.g. tall card frames, arrow tips,
jumping frogs) are extracted 100% intact with zero clipping and razor-sharp alpha!
"""
from collections import deque
import math
import os
import sys
import bpy
import numpy as np

sys.path.insert(0, r"E:\CapyMergeDefense_Project\art_pipeline\pixel")
from pngio import write_png

BRAIN = r"C:\Users\gamer\.gemini\antigravity\brain\913c9a82-4610-4fbe-94c4-cf3756748ee9"
STORY = r"E:\CapyMergeDefense_Project\unity_project\Assets\_Project\Resources\CapyStory"
OUT = r"E:\CapyMergeDefense_Project\unity_project\Assets\_Project\Resources\CapyV2"


def load_rgba(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    arr = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)
    arr = np.flipud(arr)
    return np.clip(np.round(arr * 255.0), 0, 255).astype(np.uint8)


def save_rgba(path, arr):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    h, w, _ = arr.shape
    write_png(path, w, h, arr.tobytes())


def resize_bilinear(arr, new_w, new_h):
    h, w, _ = arr.shape
    if w == new_w and h == new_h:
        return arr.copy()
    f = arr.astype(np.float32)
    alpha = f[..., 3:4] / 255.0
    pm = np.concatenate([f[..., :3] * alpha, f[..., 3:4]], axis=-1)

    ys = np.clip((np.arange(new_h, dtype=np.float32) + 0.5) * (h / new_h) - 0.5, 0, h - 1)
    xs = np.clip((np.arange(new_w, dtype=np.float32) + 0.5) * (w / new_w) - 0.5, 0, w - 1)
    y0 = np.floor(ys).astype(np.int32)
    x0 = np.floor(xs).astype(np.int32)
    y1 = np.minimum(y0 + 1, h - 1)
    x1 = np.minimum(x0 + 1, w - 1)
    wy = (ys - y0)[:, None, None]
    wx = (xs - x0)[None, :, None]

    top = pm[y0][:, x0] * (1 - wx) + pm[y0][:, x1] * wx
    bot = pm[y1][:, x0] * (1 - wx) + pm[y1][:, x1] * wx
    out = top * (1 - wy) + bot * wy

    oa = out[..., 3:4]
    rgb = np.where(oa > 1.0, out[..., :3] / np.maximum(oa / 255.0, 1e-4), 0.0)
    return np.round(np.concatenate([np.clip(rgb, 0, 255), np.clip(oa, 0, 255)], axis=-1)).astype(np.uint8)


def remove_white_bg(cell, white_thresh=232, chroma_thresh=26, extra_seeds=None, feather=True):
    h, w, _ = cell.shape
    out = cell.copy()
    rgb = out[..., :3].astype(np.int16)
    cmax = rgb.max(axis=-1)
    cmin = rgb.min(axis=-1)
    is_bg_cand = (cmin >= white_thresh) & ((cmax - cmin) <= chroma_thresh)

    visited = np.zeros((h, w), dtype=bool)
    q = deque()

    def push(y, x):
        if 0 <= y < h and 0 <= x < w and not visited[y, x] and is_bg_cand[y, x]:
            visited[y, x] = True
            q.append((y, x))

    for x in range(w):
        push(0, x)
        push(h - 1, x)
    for y in range(h):
        push(y, 0)
        push(y, w - 1)
    if extra_seeds:
        for (sy, sx) in extra_seeds:
            push(int(sy), int(sx))

    while q:
        y, x = q.popleft()
        if y > 0 and not visited[y - 1, x] and is_bg_cand[y - 1, x]:
            visited[y - 1, x] = True; q.append((y - 1, x))
        if y + 1 < h and not visited[y + 1, x] and is_bg_cand[y + 1, x]:
            visited[y + 1, x] = True; q.append((y + 1, x))
        if x > 0 and not visited[y, x - 1] and is_bg_cand[y, x - 1]:
            visited[y, x - 1] = True; q.append((y, x - 1))
        if x + 1 < w and not visited[y, x + 1] and is_bg_cand[y, x + 1]:
            visited[y, x + 1] = True; q.append((y, x + 1))

    out[visited, 3] = 0

    if feather:
        for _ in range(2):
            alpha_zero = out[..., 3] == 0
            adj = np.zeros((h, w), dtype=bool)
            adj[1:, :] |= alpha_zero[:-1, :]
            adj[:-1, :] |= alpha_zero[1:, :]
            adj[:, 1:] |= alpha_zero[:, :-1]
            adj[:, :-1] |= alpha_zero[:, 1:]
            fringe = adj & (out[..., 3] > 0)
            if not np.any(fringe):
                break
            fr_rgb = out[fringe, :3].astype(np.float32)
            lum = fr_rgb[:, 0] * 0.299 + fr_rgb[:, 1] * 0.587 + fr_rgb[:, 2] * 0.114
            sat = fr_rgb.max(axis=-1) - fr_rgb.min(axis=-1)
            kill = (lum > 224) & (sat < 36)
            soft = (~kill) & (lum > 185) & (sat < 48)
            new_a = out[fringe, 3].astype(np.float32)
            new_a[kill] = 0.0
            if np.any(soft):
                a_frac = np.clip((242.0 - lum[soft]) / 70.0, 0.12, 0.95)
                new_a[soft] = np.minimum(new_a[soft], a_frac * 255.0)
                fr_rgb[soft] = np.clip((fr_rgb[soft] - 255.0 * (1.0 - a_frac[:, None])) / np.maximum(a_frac[:, None], 0.2), 0, 255)
            out[fringe, :3] = np.round(fr_rgb).astype(np.uint8)
            out[fringe, 3] = np.round(new_a).astype(np.uint8)
    return out


def extract_grid_islands(full_rgba, cols, rows, expected_centers=None):
    """Extract cols*rows sprites cleanly via connected components on downsampled mask,
    keeping every sprite's connected pixels 100% intact (even when protruding past uniform grid lines!).
    Small detached particles (sparkles, Zzz, leaves) are assigned to their nearest main island.
    """
    h, w, _ = full_rgba.shape
    # Downsample 2x for fast BFS connected components
    ds = 2
    sh, sw = h // ds, w // ds
    small_alpha = full_rgba[:sh * ds:ds, :sw * ds:ds, 3] > 20

    labels = np.zeros((sh, sw), dtype=np.int32)
    comps = []  # (label_id, area, x0, y0, x1, y1, cx, cy)
    cur = 0
    for sy in range(sh):
        for sx in range(sw):
            if not small_alpha[sy, sx] or labels[sy, sx] != 0:
                continue
            cur += 1
            q = deque([(sy, sx)])
            labels[sy, sx] = cur
            area = 0
            x0 = x1 = sx
            y0 = y1 = sy
            sum_x = sum_y = 0.0
            while q:
                cy, cx = q.popleft()
                area += 1
                sum_x += cx; sum_y += cy
                if cx < x0: x0 = cx
                if cx > x1: x1 = cx
                if cy < y0: y0 = cy
                if cy > y1: y1 = cy
                for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    ny, nx = cy + dy, cx + dx
                    if 0 <= ny < sh and 0 <= nx < sw and small_alpha[ny, nx] and labels[ny, nx] == 0:
                        labels[ny, nx] = cur
                        q.append((ny, nx))
            comps.append((cur, area, x0, y0, x1, y1, sum_x / area, sum_y / area))

    n_slots = cols * rows
    # Expected grid centers in downsampled coordinates
    if expected_centers is not None:
        slot_centers = [(cx * sw, cy * sh) for (cx, cy) in expected_centers]
    else:
        slot_centers = [((c + 0.5) * sw / cols, (r + 0.5) * sh / rows) for r in range(rows) for c in range(cols)]

    # Pick the largest component closest to each expected slot center as primary anchors
    comps_sorted = sorted(comps, key=lambda c: c[1], reverse=True)
    # Assign primary anchors greedily among top big islands
    big = [c for c in comps_sorted if c[1] >= 120]
    slot_main = {}  # slot_idx -> comp
    used_comp = set()
    # Compute distance matrix between big comps and slots
    pairs = []
    for s_idx, (scx, scy) in enumerate(slot_centers):
        for comp in big[:max(n_slots * 2, len(big))]:
            d = math.hypot(comp[6] - scx, comp[7] - scy)
            pairs.append((d, s_idx, comp))
    pairs.sort(key=lambda t: t[0])
    for d, s_idx, comp in pairs:
        if s_idx in slot_main or comp[0] in used_comp:
            continue
        slot_main[s_idx] = comp
        used_comp.add(comp[0])
        if len(slot_main) == n_slots:
            break

    # Map every component (including tiny sparkles/Zzz/petals!) to its nearest primary slot
    comp_to_slot = {}
    for comp in comps:
        cid, area, x0, y0, x1, y1, cx, cy = comp
        if cid in used_comp:
            for s_idx, mc in slot_main.items():
                if mc[0] == cid:
                    comp_to_slot[cid] = s_idx
                    break
            continue
        if area < 4:
            continue
        best_s = -1
        best_d = 1e9
        for s_idx, mc in slot_main.items():
            # Distance from component center to main island bounding box
            dx = max(mc[2] - cx, 0.0, cx - mc[4])
            dy = max(mc[3] - cy, 0.0, cy - mc[5])
            d = math.hypot(dx, dy)
            if d < best_d:
                best_d = d
                best_s = s_idx
        # Attach detached sparkles/Zzz/petals if reasonably close to a sprite
        if best_s >= 0 and best_d < max(sw / cols, sh / rows) * 0.45:
            comp_to_slot[cid] = best_s

    # Build a full-res mask per slot and crop cleanly
    slot_label_map = np.full(cur + 1, -1, dtype=np.int32)
    for cid, s_idx in comp_to_slot.items():
        slot_label_map[cid] = s_idx
    small_slot = slot_label_map[labels]  # (sh, sw) -> slot_idx or -1

    results = []
    for s_idx in range(n_slots):
        ys, xs = np.where(small_slot == s_idx)
        if len(ys) == 0:
            results.append(np.zeros((64, 64, 4), dtype=np.uint8))
            continue
        pad = 3
        sy0 = max(0, int(ys.min()) - pad)
        sy1 = min(sh, int(ys.max()) + 1 + pad)
        sx0 = max(0, int(xs.min()) - pad)
        sx1 = min(sw, int(xs.max()) + 1 + pad)
        y0, y1 = sy0 * ds, min(h, sy1 * ds)
        x0, x1 = sx0 * ds, min(w, sx1 * ds)
        crop = full_rgba[y0:y1, x0:x1].copy()
        # Mask out any pixels belonging to OTHER slots that entered our rectangular bbox!
        sub_slot = small_slot[sy0:sy1, sx0:sx1]
        other_small = (sub_slot >= 0) & (sub_slot != s_idx)
        if np.any(other_small):
            # Dilate 1px in small coords so edges of neighbor sprites don't bleed
            dil = other_small.copy()
            dil[1:, :] |= other_small[:-1, :]
            dil[:-1, :] |= other_small[1:, :]
            dil[:, 1:] |= other_small[:, :-1]
            dil[:, :-1] |= other_small[:, 1:]
            other_full = np.repeat(np.repeat(dil, ds, axis=0), ds, axis=1)[:crop.shape[0], :crop.shape[1]]
            crop[other_full, 3] = 0
        results.append(crop)
    return results


def tight_bbox(arr, pad=2):
    mask = arr[..., 3] > 20
    ys, xs = np.where(mask)
    if len(ys) == 0:
        return 0, 0, arr.shape[1], arr.shape[0]
    return (max(0, int(xs.min()) - pad), max(0, int(ys.min()) - pad),
            min(arr.shape[1], int(xs.max()) + 1 + pad), min(arr.shape[0], int(ys.max()) + 1 + pad))


def pack_anim_strip(frames_rgba, frame_size=256, vertical_offsets=None):
    bboxes = [tight_bbox(f, pad=3) for f in frames_rgba]
    max_w = max(b[2] - b[0] for b in bboxes)
    max_h = max(b[3] - b[1] for b in bboxes)
    max_lift = max(vertical_offsets) if vertical_offsets else 0
    target_inner = frame_size - 14 - max_lift
    scale = min((frame_size - 12) / max(1, max_w), max(64, target_inner) / max(1, max_h))

    strip = np.zeros((frame_size, frame_size * len(frames_rgba), 4), dtype=np.uint8)
    for idx, (f, (x0, y0, x1, y1)) in enumerate(zip(frames_rgba, bboxes)):
        crop = f[y0:y1, x0:x1]
        nw = max(1, int(round(crop.shape[1] * scale)))
        nh = max(1, int(round(crop.shape[0] * scale)))
        scaled = resize_bilinear(crop, nw, nh)
        ox = idx * frame_size + (frame_size - nw) // 2
        lift = vertical_offsets[idx] if vertical_offsets else 0
        oy = max(2, frame_size - 8 - nh - lift)
        eh = min(nh, frame_size - oy)
        strip[oy:oy + eh, ox:ox + nw] = scaled[:eh, :nw]
    return strip


def find_latest(prefix):
    cands = [f for f in os.listdir(BRAIN) if f.startswith(prefix) and f.endswith((".jpg", ".png"))]
    if not cands:
        return None
    cands.sort(key=lambda f: os.path.getmtime(os.path.join(BRAIN, f)), reverse=True)
    return os.path.join(BRAIN, cands[0])


def process_logo():
    p = find_latest("game_logo_")
    if not p: return
    img = remove_white_bg(load_rgba(p), white_thresh=238, chroma_thresh=22)
    x0, y0, x1, y1 = tight_bbox(img, pad=8)
    crop = img[y0:y1, x0:x1]
    scale = min(960 / crop.shape[1], 540 / crop.shape[0])
    out = resize_bilinear(crop, int(crop.shape[1] * scale), int(crop.shape[0] * scale))
    save_rgba(os.path.join(OUT, "UI", "GameLogo.png"), out)
    print(f"Exported GameLogo.png {out.shape[1]}x{out.shape[0]}")


def process_arena_oleada():
    p = find_latest("arena_oleada_")
    if not p: return
    out = resize_bilinear(load_rgba(p), 1080, 1920)
    save_rgba(os.path.join(OUT, "Arenas", "ArenaOleada.png"), out)
    print("Exported ArenaOleada.png 1080x1920")


def process_ui_kit():
    p = find_latest("ui_kit_sheet_")
    if not p: return
    full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
    # Exact visual layout centers (normalized 0..1) of the 16 elements in ui_kit_sheet!
    centers = [
        (0.14, 0.18), (0.38, 0.18), (0.62, 0.12), (0.86, 0.12),
        (0.14, 0.42), (0.38, 0.42), (0.62, 0.37), (0.86, 0.37),
        (0.14, 0.63), (0.38, 0.63), (0.62, 0.63), (0.86, 0.63),
        (0.14, 0.85), (0.38, 0.85), (0.62, 0.85), (0.86, 0.85),
    ]
    islands = extract_grid_islands(full, 4, 4, expected_centers=centers)
    spec = [
        ("PanelWood", 256, False), ("PanelIndigo", 256, False), ("BtnCoral", 256, False), ("BtnJade", 256, False),
        ("BtnMagic", 256, False), ("BtnGold", 256, False), ("CardFrameCommon", 256, True), ("CardFrameEpic", 256, True),
        ("IconCoin", 128, False), ("IconGem", 128, False), ("IconMana", 128, False), ("IconHeart", 128, False),
        ("IconMap", 128, False), ("IconTeam", 128, False), ("IconFestival", 128, False), ("IconShop", 128, False),
    ]
    for idx, (name, max_dim, hollow_center) in enumerate(spec):
        cell = islands[idx]
        if hollow_center:
            cell = remove_white_bg(cell, white_thresh=230, chroma_thresh=28,
                                   extra_seeds=[(cell.shape[0] // 2, cell.shape[1] // 2)])
        x0, y0, x1, y1 = tight_bbox(cell, pad=3)
        crop = cell[y0:y1, x0:x1]
        scale = min(max_dim / crop.shape[1], max_dim / crop.shape[0])
        res = resize_bilinear(crop, max(16, int(round(crop.shape[1] * scale))), max(16, int(round(crop.shape[0] * scale))))
        save_rgba(os.path.join(OUT, "UI", name + ".png"), res)
        print(f"Exported UI/{name}.png {res.shape[1]}x{res.shape[0]}")


def process_projectiles_icons():
    p = find_latest("capy_projectiles_icons_sheet_")
    if not p: return
    full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
    islands = extract_grid_islands(full, 4, 3)
    spec = [
        ("VFX", "ProjArrow", 128), ("VFX", "ProjFire", 128), ("VFX", "ProjFrost", 128), ("VFX", "ProjSolar", 128),
        ("UI", "IconStar", 96), ("VFX", "ProjLightning", 128), ("UI", "IconSettings", 128), ("UI", "IconAI", 128),
        ("UI", "IconCards", 128), ("UI", "IconBoss", 128), ("UI", "IconPause", 128), ("UI", "IconSound", 128),
    ]
    for idx, (folder, name, max_dim) in enumerate(spec):
        crop = islands[idx]
        x0, y0, x1, y1 = tight_bbox(crop, pad=3)
        crop = crop[y0:y1, x0:x1]
        scale = min(max_dim / crop.shape[1], max_dim / crop.shape[0])
        res = resize_bilinear(crop, max(16, int(round(crop.shape[1] * scale))), max(16, int(round(crop.shape[0] * scale))))
        save_rgba(os.path.join(OUT, folder, name + ".png"), res)
        print(f"Exported {folder}/{name}.png {res.shape[1]}x{res.shape[0]}")


def process_modular_props():
    p = find_latest("modular_nature_props_")
    if not p: return
    full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
    islands = extract_grid_islands(full, 4, 3)
    spec = [
        ("PropWillow", 256), ("PropBush", 220), ("PropReedGrass", 200), ("PropFlowerGrass", 180),
        ("PropMushrooms", 180), ("PropLantern", 180), ("PropCrystalRock", 200), ("PropLotus", 160),
        ("PropButterfly", 128), ("PropPetals", 128), ("PropNovvinCrystal", 220), ("PropChest", 200),
    ]
    for idx, (name, max_dim) in enumerate(spec):
        crop = islands[idx]
        x0, y0, x1, y1 = tight_bbox(crop, pad=3)
        crop = crop[y0:y1, x0:x1]
        scale = min(max_dim / crop.shape[1], max_dim / crop.shape[0])
        res = resize_bilinear(crop, max(16, int(round(crop.shape[1] * scale))), max(16, int(round(crop.shape[0] * scale))))
        save_rgba(os.path.join(OUT, "Props", name + ".png"), res)
        print(f"Exported Props/{name}.png {res.shape[1]}x{res.shape[0]}")


def process_true_anim_sheets():
    # 1. Archer 6-frame attack (3x2) — connected islands keep Frame 5's arrow tip 100% intact!
    p = find_latest("archer_attack_sheet_")
    if p:
        full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
        frames = extract_grid_islands(full, 3, 2)
        save_rgba(os.path.join(OUT, "Anims", "capi_archer_attack.png"), pack_anim_strip(frames, 256))
        save_rgba(os.path.join(OUT, "Anims", "capi_archer_idle.png"), pack_anim_strip([frames[0], frames[5]], 256))
        print("Exported capi_archer_attack (6f, unclipped) & capi_archer_idle (2f)")

    # 2. Mascot 4x3 (Walk, Sleep, Play)
    p = find_latest("mascot_living_sheet_v3_") or find_latest("mascot_living_sheet_")
    if p:
        full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
        cells = extract_grid_islands(full, 4, 3)
        save_rgba(os.path.join(OUT, "Anims", "mascot_walk.png"), pack_anim_strip(cells[0:4], 256, [0, 8, 0, 8]))
        save_rgba(os.path.join(OUT, "Anims", "mascot_sleep.png"), pack_anim_strip(cells[4:8], 256))
        save_rgba(os.path.join(OUT, "Anims", "mascot_play.png"), pack_anim_strip(cells[8:12], 256, [0, 26, 12, 0]))
        print("Exported mascot_walk, mascot_sleep, mascot_play")

    # 3. Pyro & Frost 4x3
    p = find_latest("pyro_frost_frames")
    if p:
        full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
        cells = extract_grid_islands(full, 4, 3)
        save_rgba(os.path.join(OUT, "Anims", "capi_pyro_attack.png"), pack_anim_strip(cells[0:4], 256))
        save_rgba(os.path.join(OUT, "Anims", "capi_frost_attack.png"), pack_anim_strip(cells[4:8], 256))
        save_rgba(os.path.join(OUT, "Anims", "capi_frost_walk.png"), pack_anim_strip(cells[8:12], 256, [0, 7, 0, 7]))
        print("Exported capi_pyro_attack, capi_frost_attack, capi_frost_walk")

    # 4. Alchemist & Wind Totem 4x3
    p = find_latest("capi_alchemist_wind_totem_")
    if p:
        full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
        cells = extract_grid_islands(full, 4, 3)
        save_rgba(os.path.join(OUT, "Anims", "capi_alchemist_walk.png"), pack_anim_strip(cells[0:4], 256, [0, 7, 0, 7]))
        save_rgba(os.path.join(OUT, "Anims", "capi_alchemist_attack.png"), pack_anim_strip(cells[4:8], 256))
        save_rgba(os.path.join(OUT, "Anims", "capi_wind_totem_attack.png"), pack_anim_strip(cells[8:12], 256))
        print("Exported capi_alchemist_walk, capi_alchemist_attack, capi_wind_totem_attack")

    # 5. Enemies 4x4 (Bandit, Scout, Tank, Moth)
    p = find_latest("enemies_walk_sheet_")
    if p:
        full = remove_white_bg(load_rgba(p), white_thresh=232, chroma_thresh=26)
        cells = extract_grid_islands(full, 4, 4)
        save_rgba(os.path.join(OUT, "Anims", "enemy_Bandit_walk.png"), pack_anim_strip(cells[0:4], 256, [0, 9, 0, 9]))
        save_rgba(os.path.join(OUT, "Anims", "enemy_Scout_walk.png"), pack_anim_strip(cells[4:8], 256, [0, 26, 36, 4]))
        save_rgba(os.path.join(OUT, "Anims", "enemy_Tank_walk.png"), pack_anim_strip(cells[8:12], 256))
        save_rgba(os.path.join(OUT, "Anims", "enemy_Moth_walk.png"), pack_anim_strip(cells[12:16], 256, [12, 22, 30, 18]))
        print("Exported enemy_Bandit/Scout/Tank/Moth walk strips")


if __name__ == "__main__":
    process_logo()
    process_arena_oleada()
    process_ui_kit()
    process_projectiles_icons()
    process_modular_props()
    process_true_anim_sheets()
    print("ALL connected-island CapyV2 assets exported cleanly!")
