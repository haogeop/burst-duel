#!/usr/bin/env python3
"""Slice a character part-sheet PNG into transparent individual part PNGs.
Usage: python slice_parts.py <src.png> <out_dir> [min_px]
White background is removed; connected components become individual sprites.
"""
import sys, os
import numpy as np
from PIL import Image
from collections import deque

def label_components(mask):
    h, w = mask.shape
    lbl = np.zeros((h, w), dtype=np.int32)
    cur = 0
    for sy in range(h):
        for sx in range(w):
            if mask[sy, sx] and lbl[sy, sx] == 0:
                cur += 1
                q = deque([(sy, sx)])
                lbl[sy, sx] = cur
                while q:
                    y, x = q.popleft()
                    for dy, dx in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)):
                        ny, nx = y+dy, x+dx
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and lbl[ny, nx] == 0:
                            lbl[ny, nx] = cur
                            q.append((ny, nx))
    return lbl, cur

def main():
    src, out = sys.argv[1], sys.argv[2]
    min_px = int(sys.argv[3]) if len(sys.argv) > 3 else 3000
    os.makedirs(out, exist_ok=True)
    img = Image.open(src).convert("RGB")
    a = np.array(img).astype(int)
    mask = a.sum(axis=2) < 720  # non-white-ish
    # dilate mask a bit to merge parts of same piece (hair gap etc.)
    m2 = mask.copy()
    m2[1:] |= mask[:-1]; m2[:-1] |= mask[1:]
    m2[:,1:] |= mask[:,:-1]; m2[:,:-1] |= mask[:,1:]
    lbl, n = label_components(m2)
    sizes = np.bincount(lbl.ravel())
    keep = [i for i in range(1, n+1) if sizes[i] >= min_px]
    boxes = []
    for i in keep:
        ys, xs = np.where(lbl == i)
        boxes.append((xs.min(), ys.min(), xs.max(), ys.max(), int(sizes[i])))
    boxes.sort(key=lambda b: -b[4])
    print(f"{n} components, kept {len(boxes)}")
    rgba = np.array(img.convert("RGBA"))
    rgba[..., 3] = np.where(mask, 255, 0)
    im2 = Image.fromarray(rgba)
    for idx, (x0, y0, x1, y1, s) in enumerate(boxes):
        pad = 6
        crop = im2.crop((max(0, x0-pad), max(0, y0-pad),
                         min(img.width, x1+pad), min(img.height, y1+pad)))
        p = os.path.join(out, f"part_{idx:02d}.png")
        crop.save(p)
        print(f"part_{idx:02d}.png  bbox=({x0},{y0},{x1},{y1}) px={s} size={crop.size}")

if __name__ == "__main__":
    main()
