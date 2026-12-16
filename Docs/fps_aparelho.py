"""Captura tempos de frame de um app Android via 'dumpsys SurfaceFlinger --latency'.

Uso: python fps_capture.py <adb> <serial> <segundos> <saida.json>
Junta amostras a cada ~1 s (a janela do SurfaceFlinger guarda ~128 frames) e deduplica por timestamp.
"""
import json
import re
import statistics
import subprocess
import sys
import time

adb, serial, seconds, out = sys.argv[1], sys.argv[2], float(sys.argv[3]), sys.argv[4]
PKG = "com.vanguard.projectvanguard/com.unity3d.player.UnityPlayerGameActivity"


def sh(cmd):
    return subprocess.run([adb, "-s", serial, "shell", cmd], capture_output=True, text=True).stdout


def layer_name():
    text = sh("dumpsys SurfaceFlinger --list")
    m = re.search(r"RequestedLayerState\{(\w+ SurfaceView\[" + re.escape(PKG) + r"\]\(BLAST\)#\d+)", text)
    return m.group(1) if m else None


name = layer_name()
if not name:
    sys.exit("camada do app nao encontrada")

seen = set()
presents = []
t0 = time.time()
while time.time() - t0 < seconds:
    rows = sh(f"dumpsys SurfaceFlinger --latency '{name}'").split("\n")[1:]
    for row in rows:
        parts = row.split()
        if len(parts) != 3:
            continue
        present = int(parts[1])
        if present <= 0 or present >= 9_000_000_000_000_000_000 or present in seen:
            continue
        seen.add(present)
        presents.append(present)
    time.sleep(1.0)

presents.sort()
deltas = [(b - a) / 1e6 for a, b in zip(presents, presents[1:]) if 0 < (b - a) < 1e9]
if not deltas:
    sys.exit("sem amostras")

# Janelas de 10 s para ver se cai ao longo do tempo.
windows = []
start = presents[0]
bucket = []
for a, b in zip(presents, presents[1:]):
    d = (b - a) / 1e6
    if not (0 < d < 1000):
        continue
    if a - start >= 10e9:
        if bucket:
            windows.append(bucket)
        bucket, start = [], a
    bucket.append(d)
if bucket:
    windows.append(bucket)


def stats(ds):
    ds_sorted = sorted(ds)
    n = len(ds_sorted)
    return {
        "frames": n,
        "fps_medio": round(1000.0 / statistics.mean(ds), 1),
        "ms_medio": round(statistics.mean(ds), 2),
        "ms_p95": round(ds_sorted[int(n * 0.95) - 1], 2),
        "ms_p99": round(ds_sorted[int(n * 0.99) - 1], 2),
        "ms_pior": round(ds_sorted[-1], 2),
        "frames_acima_20ms": sum(1 for d in ds if d > 20.0),
        "frames_acima_33ms": sum(1 for d in ds if d > 33.4),
    }


result = {"total": stats(deltas), "janelas_10s": [stats(w) for w in windows if len(w) > 20]}
with open(out, "w") as f:
    json.dump(result, f, indent=2)
print(json.dumps(result, indent=2))
