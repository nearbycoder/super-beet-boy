#!/usr/bin/env python3
"""Build a self-contained HTML preview showcase for Super Beet Boy assets.

- Keeps original lossless HD PNGs untouched in assets/
- Generates lightweight transparent WebP preview images in assets/previews/thumbs/
  so html_preview/html_render stays well under the 25 MiB inlined limit while
  preserving 2x Retina sharpness and native alpha transparency.
"""
import argparse
import html
import json
from pathlib import Path
from PIL import Image


def inspect_and_thumb(path: Path, thumb_dir: Path, max_dim: int = 640):
    img = Image.open(path)
    w, h = img.size
    mode = img.mode
    if "A" in mode:
        alpha = img.getchannel("A")
        hist = alpha.histogram()
        pct = round(100.0 * hist[0] / (w * h), 1)
    else:
        pct = 0.0

    thumb_dir.mkdir(parents=True, exist_ok=True)
    thumb_path = thumb_dir / f"{path.parent.name}__{path.stem}.webp"
    thumb = img.convert("RGBA")
    if max(w, h) > max_dim:
        thumb.thumbnail((max_dim, max_dim), Image.Resampling.LANCZOS)
    thumb.save(thumb_path, format="WEBP", quality=88, method=4)
    return w, h, mode, pct, thumb_path.resolve()


def build_html(title: str, subtitle: str, items: list, out_path: Path):
    thumb_dir = out_path.parent / "thumbs"
    cards_html = []
    for item in items:
        p = Path(item["path"]).resolve()
        w, h, mode, alpha_pct, thumb_path = inspect_and_thumb(p, thumb_dir, max_dim=640)
        kind = item.get("kind", "sheet")
        badge = f"{w}×{h} · {mode} · {alpha_pct}% α=0"
        anim_block = ""
        if kind == "sprite_4x2":
            anim_block = """
            <div class="anim-strip two-anim">
              <div class="anim-box bg-checker">
                <canvas class="sprite-anim" data-cols="4" data-rows="2" data-frames="0,1,2,3" width="96" height="96"></canvas>
                <span class="anim-label">Walk / Run</span>
              </div>
              <div class="anim-box bg-checker">
                <canvas class="sprite-anim" data-cols="4" data-rows="2" data-frames="4,5,6,7" width="96" height="96"></canvas>
                <span class="anim-label">Actions</span>
              </div>
            </div>
            """
        elif kind == "sprite_4x4":
            labels = item.get("rowLabels", ["Idle", "Move", "Action", "Special"])
            anim_boxes = []
            for r_idx in range(4):
                f_str = ",".join(str(r_idx * 4 + c) for c in range(4))
                lbl = labels[r_idx] if r_idx < len(labels) else f"Row {r_idx + 1}"
                anim_boxes.append(f"""
              <div class="anim-box bg-checker">
                <canvas class="sprite-anim" data-cols="4" data-rows="4" data-frames="{f_str}" width="96" height="96"></canvas>
                <span class="anim-label">{html.escape(lbl)}</span>
              </div>""")
            anim_block = f'<div class="anim-strip">{"".join(anim_boxes)}</div>'

        cards_html.append(f"""
        <div class="asset-card">
          <div class="card-head">
            <div>
              <div class="asset-title">{html.escape(item["title"])}</div>
              <div class="asset-sub">{html.escape(item.get("desc", ""))}</div>
            </div>
            <span class="badge">{html.escape(badge)}</span>
          </div>
          <div class="stage bg-checker">
            <img src="{html.escape(str(thumb_path))}" alt="{html.escape(item['title'])}" loading="eager" />
          </div>
          {anim_block}
        </div>
        """)

    two_col_cls = "two-col" if len(items) >= 4 else ""
    doc = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>{html.escape(title)}</title>
<style>
  * {{ box-sizing: border-box; }}
  html, body {{
    margin: 0;
    padding: 0;
    font-family: var(--font-sans, system-ui, -apple-system, sans-serif);
    color: var(--foreground, #111);
  }}
  .wrap {{
    display: flex;
    flex-direction: column;
    gap: 12px;
    width: 100%;
  }}
  .toolbar {{
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
  }}
  .toolbar-meta {{
    font-size: 12px;
    color: var(--muted-foreground, #666);
  }}
  .bg-pills {{
    display: flex;
    gap: 6px;
    flex-wrap: wrap;
  }}
  .pill {{
    border: 1px solid var(--border, #ccc);
    background: var(--card, #fff);
    color: var(--foreground, #111);
    font-size: 11px;
    padding: 3px 9px;
    border-radius: 999px;
    cursor: pointer;
    font-family: inherit;
  }}
  .pill.active {{
    background: var(--primary, #4f46e5);
    color: var(--primary-foreground, #fff);
    border-color: var(--primary, #4f46e5);
  }}
  .grid {{
    display: grid;
    grid-template-columns: 1fr;
    gap: 12px;
  }}
  .grid.two-col {{
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }}
  @media (max-width: 560px) {{
    .grid.two-col {{
      grid-template-columns: 1fr;
    }}
  }}
  .asset-card {{
    background: var(--card, #fff);
    border: 1px solid var(--border, #e5e7eb);
    border-radius: var(--radius, 12px);
    padding: 10px;
    display: flex;
    flex-direction: column;
    gap: 8px;
  }}
  .card-head {{
    display: flex;
    justify-content: space-between;
    align-items: flex-start;
    gap: 6px;
    flex-wrap: wrap;
  }}
  .asset-title {{
    font-size: 13px;
    font-weight: 700;
    line-height: 1.25;
  }}
  .asset-sub {{
    font-size: 11px;
    color: var(--muted-foreground, #666);
    margin-top: 2px;
    line-height: 1.3;
  }}
  .badge {{
    font-family: var(--font-mono, ui-monospace, monospace);
    font-size: 10px;
    padding: 2px 6px;
    border-radius: 5px;
    background: var(--secondary, #f3f4f6);
    color: var(--secondary-foreground, #374151);
    white-space: nowrap;
  }}
  .stage {{
    border-radius: 8px;
    overflow: hidden;
    border: 1px solid var(--border, #e5e7eb);
    padding: 6px;
    display: flex;
    align-items: center;
    justify-content: center;
  }}
  .stage img {{
    display: block;
    width: 100%;
    height: auto;
  }}
  .bg-checker {{
    background-color: #d8dce3;
    background-image:
      linear-gradient(45deg, #b8bec9 25%, transparent 25%),
      linear-gradient(-45deg, #b8bec9 25%, transparent 25%),
      linear-gradient(45deg, transparent 75%, #b8bec9 75%),
      linear-gradient(-45deg, transparent 75%, #b8bec9 75%);
    background-size: 14px 14px;
    background-position: 0 0, 0 7px, 7px -7px, -7px 0;
  }}
  .bg-sky {{
    background: linear-gradient(180deg, #4db8ff 0%, #9ce0ff 72%, #c9f2ff 100%);
  }}
  .bg-cavern {{
    background: linear-gradient(180deg, #1b1730 0%, #2c214a 100%);
  }}
  .anim-strip {{
    display: grid;
    grid-template-columns: repeat(4, minmax(0, 1fr));
    gap: 5px;
  }}
  .anim-strip.two-anim {{
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }}
  .anim-box {{
    display: flex;
    flex-direction: column;
    align-items: center;
    padding: 4px;
    border-radius: 6px;
    border: 1px solid var(--border, #e5e7eb);
    gap: 2px;
  }}
  .anim-box canvas {{
    width: 56px;
    height: 56px;
    display: block;
  }}
  .anim-label {{
    font-size: 9.5px;
    font-weight: 600;
    color: #111;
    background: rgba(255,255,255,0.88);
    padding: 1px 4px;
    border-radius: 4px;
    text-align: center;
    white-space: nowrap;
  }}
</style>
</head>
<body>
  <div class="wrap">
    <div class="toolbar">
      <div class="toolbar-meta">{html.escape(subtitle)}</div>
      <div class="bg-pills">
        <button class="pill active" onclick="setBg('bg-checker', this)">Alpha Checker</button>
        <button class="pill" onclick="setBg('bg-sky', this)">16-bit Sky</button>
        <button class="pill" onclick="setBg('bg-cavern', this)">Dark Cavern</button>
      </div>
    </div>
    <div class="grid {two_col_cls}">
      {''.join(cards_html)}
    </div>
  </div>
<script>
  function setBg(cls, btn) {{
    document.querySelectorAll('.pill').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    document.querySelectorAll('.stage, .anim-box').forEach(el => {{
      el.classList.remove('bg-checker', 'bg-sky', 'bg-cavern');
      el.classList.add(cls);
    }});
  }}
  document.querySelectorAll('canvas.sprite-anim').forEach(canvas => {{
    const ctx = canvas.getContext('2d');
    const cols = parseInt(canvas.dataset.cols, 10);
    const rows = parseInt(canvas.dataset.rows, 10);
    const frames = canvas.dataset.frames.split(',').map(n => parseInt(n, 10));
    const card = canvas.closest('.asset-card');
    const sheetImg = card ? card.querySelector('.stage img') : null;
    if (!sheetImg) return;
    let tick = 0;
    function draw() {{
      if (!sheetImg.complete || !sheetImg.naturalWidth) return;
      const cw = sheetImg.naturalWidth / cols;
      const ch = sheetImg.naturalHeight / rows;
      const f = frames[tick % frames.length];
      const col = f % cols;
      const row = Math.floor(f / cols);
      ctx.clearRect(0, 0, canvas.width, canvas.height);
      const scale = Math.min(canvas.width / cw, canvas.height / ch);
      const dw = cw * scale;
      const dh = ch * scale;
      ctx.drawImage(sheetImg, col * cw, row * ch, cw, ch, (canvas.width - dw) / 2, (canvas.height - dh) / 2, dw, dh);
      tick++;
    }}
    sheetImg.addEventListener('load', draw);
    draw();
    setInterval(draw, 220);
  }});
</script>
</body>
</html>
"""
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(doc, encoding="utf-8")
    print(f"Wrote {out_path}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--config", required=True)
    parser.add_argument("--out", required=True)
    args = parser.parse_args()
    cfg = json.loads(Path(args.config).read_text(encoding="utf-8"))
    build_html(cfg["title"], cfg["subtitle"], cfg["items"], Path(args.out))
