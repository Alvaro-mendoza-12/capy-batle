"""Process v1.7.0 Commercial UI Kit Expansion, Sanctuary Relics & Hub Backdrop.

Cleanly flood-fills white backgrounds with anti-aliased fringe removal, crops tight
with 2px margin, resizes with premultiplied-alpha bilinear filtering, and exports
crisp transparent PNGs ready for Unity 9-slice UI & Resources.Load.
"""
from collections import deque
import os
import sys
import bpy
import numpy as np

sys.path.insert(0, r"E:\CapyMergeDefense_Project\art_pipeline\pixel")
from pngio import write_png

BRAIN = r"C:\Users\gamer\.gemini\antigravity\brain\913c9a82-4610-4fbe-94c4-cf3756748ee9"
UI_OUT = r"E:\CapyMergeDefense_Project\unity_project\Assets\_Project\Resources\CapyV2\UI"
LODGE_OUT = r"E:\CapyMergeDefense_Project\unity_project\Assets\_Project\Resources\CapyStory\Lodge"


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
    print(f"Saved {os.path.basename(path)}: {w}x{h}")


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


def remove_white_bg(cell, white_thresh=232, chroma_thresh=26):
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

    # 2-pass anti-aliased white-fringe cleanup along alpha border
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
            fr_rgb[soft] = np.clip(
                (fr_rgb[soft] - 255.0 * (1.0 - a_frac[:, None])) / np.maximum(a_frac[:, None], 0.2),
                0, 255
            )
        out[fringe, :3] = np.round(fr_rgb).astype(np.uint8)
        out[fringe, 3] = np.round(new_a).astype(np.uint8)
    return out


def tight_crop(arr, pad=2):
    mask = arr[..., 3] > 14
    ys, xs = np.where(mask)
    if len(ys) == 0:
        return arr
    y0 = max(0, int(ys.min()) - pad)
    y1 = min(arr.shape[0], int(ys.max()) + 1 + pad)
    x0 = max(0, int(xs.min()) - pad)
    x1 = min(arr.shape[1], int(xs.max()) + 1 + pad)
    return arr[y0:y1, x0:x1]


def fit_square_canvas(arr, size=256, margin=8):
    crop = tight_crop(arr, pad=2)
    h, w, _ = crop.shape
    max_dim = size - margin * 2
    scale = min(max_dim / max(1, w), max_dim / max(1, h))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    resized = resize_bilinear(crop, nw, nh)
    canvas = np.zeros((size, size, 4), dtype=np.uint8)
    ox = (size - nw) // 2
    oy = (size - nh) // 2
    canvas[oy:oy + nh, ox:ox + nw] = resized
    return canvas


def fit_max_side(arr, max_w, max_h):
    crop = tight_crop(arr, pad=2)
    h, w, _ = crop.shape
    scale = min(max_w / max(1, w), max_h / max(1, h))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    return resize_bilinear(crop, nw, nh)


def split_quads(sheet, split_y_frac=0.5, split_x_top=0.5, split_x_bot=0.5):
    h, w, _ = sheet.shape
    my = int(round(h * split_y_frac))
    mxt = int(round(w * split_x_top))
    mxb = int(round(w * split_x_bot))
    return (
        sheet[:my, :mxt],
        sheet[:my, mxt:],
        sheet[my:, :mxb],
        sheet[my:, mxb:],
    )


def main():
    # 1. Sanctuary Relics (Relic0..3.png)
    relics_raw = load_rgba(os.path.join(BRAIN, "sanctuary_relics_2x2_sheet_1795261728317.jpg"))
    r_quads = split_quads(relics_raw, 0.5, 0.5, 0.5)
    for i, q in enumerate(r_quads):
        clean = remove_white_bg(q)
        out = fit_square_canvas(clean, size=256, margin=10)
        save_rgba(os.path.join(LODGE_OUT, f"Relic{i}.png"), out)

    # 2. UI Kit Expansion (CardFrameRare, CardFrameLegendary, HeaderRibbon, BtnClose)
    # Note: HeaderRibbon extends slightly past x=0.5 on bottom row; BtnClose starts around x=0.70!
    exp_raw = load_rgba(os.path.join(BRAIN, "ui_kit_expansion_sheet_1795261736522.jpg"))
    rare_q, leg_q, ribbon_q, close_q = split_quads(exp_raw, split_y_frac=0.60, split_x_top=0.50, split_x_bot=0.70)
    save_rgba(os.path.join(UI_OUT, "CardFrameRare.png"), fit_max_side(remove_white_bg(rare_q), 256, 256))
    save_rgba(os.path.join(UI_OUT, "CardFrameLegendary.png"), fit_max_side(remove_white_bg(leg_q), 256, 256))
    save_rgba(os.path.join(UI_OUT, "HeaderRibbon.png"), fit_max_side(remove_white_bg(ribbon_q), 512, 160))
    save_rgba(os.path.join(UI_OUT, "BtnClose.png"), fit_square_canvas(remove_white_bg(close_q), size=192, margin=6))

    # 3. UI Kit Polish (PanelCard, PanelFeatured, WheelNeedle, TabInactive)
    pol_raw = load_rgba(os.path.join(BRAIN, "ui_kit_polish_sheet_1795261883200.jpg"))
    card_q, feat_q, needle_q, tab_q = split_quads(pol_raw, split_y_frac=0.50, split_x_top=0.50, split_x_bot=0.45)
    save_rgba(os.path.join(UI_OUT, "PanelCard.png"), fit_max_side(remove_white_bg(card_q), 256, 256))
    save_rgba(os.path.join(UI_OUT, "PanelFeatured.png"), fit_max_side(remove_white_bg(feat_q), 256, 256))
    save_rgba(os.path.join(UI_OUT, "WheelNeedle.png"), fit_max_side(remove_white_bg(needle_q), 160, 320))
    save_rgba(os.path.join(UI_OUT, "TabInactive.png"), fit_max_side(remove_white_bg(tab_q), 256, 128))

    # 4. Vertical Twilight Sanctuary Hub Backdrop (720x1280 crisp painterly texture)
    bg_raw = load_rgba(os.path.join(BRAIN, "capy_merge_menu_backdrop_v2_1795261749837.jpg"))
    bg_resized = resize_bilinear(bg_raw, 720, 1280)
    bg_resized[..., 3] = 255
    save_rgba(os.path.join(UI_OUT, "HubBackdrop.png"), bg_resized)


if __name__ == "__main__":
    main()
