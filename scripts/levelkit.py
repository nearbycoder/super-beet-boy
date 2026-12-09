"""Tiny authoring helper for Super Beet Boy ASCII levels.

Coordinates: x grows right, y grows UP (y=0 is the bottom row), matching the game sim.

    from levelkit import Level
    L = Level(160, 18)
    L.ground(0, 30, 2)          # solid columns x0..x1 (inclusive) with top surface at y=2 (rows 0..1 filled)
    L.put(5, 2, 'P')            # entities sit in the cell whose bottom is the ground top
    L.save("w01", name=..., enemies="1=0 2=1", signs=[...])

See SuperBeetBoyUnity/Assets/Scripts/Sim/LevelData.cs for the full legend.
"""
import os

LEVEL_DIR = os.path.join(os.path.dirname(__file__), "..", "SuperBeetBoyUnity", "Assets", "Resources", "Levels")


class Level:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.g = [["." for _ in range(w)] for _ in range(h)]

    # -- primitives -----------------------------------------------------
    def put(self, x, y, ch):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.g[y][x] = ch

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.g[y][x]
        return "#"

    def rect(self, x0, y0, x1, y1, ch="#"):
        for y in range(min(y0, y1), max(y0, y1) + 1):
            for x in range(min(x0, x1), max(x0, x1) + 1):
                self.put(x, y, ch)

    def ground(self, x0, x1, top, ch="#"):
        """Fill columns x0..x1 from y=0 up to (top-1): the walkable surface is at y=top."""
        self.rect(x0, 0, x1, top - 1, ch)

    def clear(self, x0, y0, x1, y1):
        self.rect(x0, y0, x1, y1, ".")

    def row(self, x, y, s):
        for i, ch in enumerate(s):
            if ch != " ":
                self.put(x + i, y, ch)

    def hline(self, x0, x1, y, ch):
        for x in range(x0, x1 + 1):
            self.put(x, y, ch)

    def vline(self, x, y0, y1, ch):
        for y in range(y0, y1 + 1):
            self.put(x, y, ch)

    def coins_arc(self, x0, y0, n, rise=2, ch="o"):
        """A jump-shaped arc of n coins starting at (x0, y0)."""
        for i in range(n):
            t = i / max(1, n - 1)
            dy = int(round(rise * 4 * t * (1 - t)))
            self.put(x0 + i, y0 + dy, ch)

    def water(self, x0, y0, x1, y1, ch="~"):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if self.get(x, y) == ".":
                    self.put(x, y, ch)

    def surface(self, x):
        """Lowest empty y above solid ground in column x (top of the topmost contiguous ground from the bottom)."""
        y = 0
        while y < self.h and self.g[y][x] in "#^rciBtx?HU":
            y += 1
        return y

    # -- output ---------------------------------------------------------
    def text(self):
        return "\n".join("".join(self.g[y]) for y in range(self.h - 1, -1, -1))

    def save(self, file_id, name, enemies="", signs=(), par=None, notes=()):
        lines = [f"name: {name}"]
        if enemies:
            lines.append(f"enemies: {enemies}")
        if par:
            lines.append(f"par: {par}")
        for s in signs:
            lines.append(f"sign: {s}")
        for n in notes:
            lines.append(f"// {n}")
        lines.append("---")
        lines.append(self.text())
        path = os.path.join(LEVEL_DIR, f"{file_id}.txt")
        with open(path, "w") as f:
            f.write("\n".join(lines) + "\n")
        return path
