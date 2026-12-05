# Corrects the 2θ zero-point error of the RockJock mixtures with their internal standard (20 wt% corundum)
# and writes rockjock_mixtures_corrected/MixN.xy (2θ + correction).
# Usage: python correct_2theta.py rockjock_mixtures rockjock_mixtures_corrected   (requires numpy and scipy)
#
# Each strong corundum reflection (012 104 110 113 024 116) is fitted with a pseudo-Voigt doublet (Cu Kα1 + Kα2, ratio 2:1)
# on a linear background. The correction of a mixture is the median of (calculated 2θ(Kα1) − fitted 2θ(Kα1)).
# Corundum: a = 4.7596 Å, c = 12.9922 Å (median of the 8 room-condition corundum entries of the bundled AMCSD).
# Check: quartz (a = 4.9134 Å, c = 5.4052 Å) 101 and 112 after the correction.
import sys, os
import numpy as np
from scipy.optimize import least_squares

src, dst = sys.argv[1], sys.argv[2]
L1, L2 = 1.5405929, 1.5444274  # Cu Kα1, Kα2 (Å; Hölzer et al. 1997)


def spacing(a, c, h, k, l):
    return 1 / np.sqrt(4 / 3 * (h * h + h * k + k * k) / a ** 2 + l * l / c ** 2)


def two_theta(d, lam=L1):
    return 2 * np.degrees(np.arcsin(lam / 2 / d))


def pseudo_voigt(x, x0, w, eta):
    u = (x - x0) / (w / 2)
    return eta / (1 + u * u) + (1 - eta) * np.exp(-np.log(2) * u * u)


def fit(x, y, center, half=0.55):
    """2θ(Kα1) of the doublet near center"""
    m = (x > center - half) & (x < center + half)
    xx, yy = x[m], y[m]

    def model(p):
        x0, height, w, eta, b0, b1 = p
        x2 = 2 * np.degrees(np.arcsin(np.sin(np.radians(x0 / 2)) * L2 / L1))
        return height * (pseudo_voigt(xx, x0, w, eta) + 0.5 * pseudo_voigt(xx, x2, w, eta)) + b0 + b1 * (xx - center)

    p0 = [float(np.clip(xx[np.argmax(yy)], center - 0.29, center + 0.29)), yy.max() - yy.min(), 0.12, 0.5, yy.min(), 0]
    lo, hi = [center - 0.3, 0, 0.03, 0, -1e5, -1e5], [center + 0.3, 1e6, 0.6, 1, 1e6, 1e6]
    r = least_squares(lambda p: (model(p) - yy) / np.sqrt(np.maximum(yy, 1)), p0, bounds=(lo, hi))
    return r.x[0], r.x[1]


corundum = [(0, 1, 2), (1, 0, 4), (1, 1, 0), (1, 1, 3), (0, 2, 4), (1, 1, 6)]
quartz = [(1, 0, 1), (1, 1, 2)]
weights = [r.split(",") for r in open(os.path.join(os.path.dirname(os.path.abspath(src)), "rockjock_weights.csv")).read().split()]
has_quartz = {r[0]: float(r[weights[0].index("Quartz")]) > 0 for r in weights[1:]}
os.makedirs(dst, exist_ok=True)
print("sample  correction  (corundum: calculated - observed for 012 104 110 113 024 116)  quartz after correction (101 112)")
for n in range(1, 9):
    lines = open(os.path.join(src, f"Mix{n}.xy")).read().split()
    xy = np.array(lines, dtype=float).reshape(-1, 2)
    x, y = xy[:, 0], xy[:, 1]
    diffs = []
    for hkl in corundum:
        t = two_theta(spacing(4.7596, 12.9922, *hkl))
        diffs.append(t - fit(x, y, t - 0.18)[0])
    z = round(float(np.median(diffs)), 3)
    check = []
    for hkl in quartz if has_quartz[f"Mix{n}"] else []:
        t = two_theta(spacing(4.9134, 5.4052, *hkl))
        x0, height = fit(x + z, y, t, 0.5)
        check.append(f"{t - x0:+.3f}" if height > 50 else "  -   ")
    check = check or ["(no quartz)"]
    print(f"Mix{n}    {z:+.3f}     " + " ".join(f"{d:+.3f}" for d in diffs) + "     " + " ".join(check))
    with open(os.path.join(dst, f"Mix{n}.xy"), "w", newline="\n") as f:
        for i, row in enumerate(lines[0::2]):
            f.write(f"{float(row) + z:.3f} {lines[2 * i + 1]}\n")
