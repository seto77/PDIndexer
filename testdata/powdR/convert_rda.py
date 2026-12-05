# Writes the text files of this folder from original/*.rda (R data of the package powdR 1.3.0).
# Usage: python convert_rda.py original .   (requires: pip install rdata)
import sys, os, warnings, rdata
warnings.filterwarnings("ignore")
src, dst = sys.argv[1], sys.argv[2]
def load(name):
    p = rdata.parser.parse_file(os.path.join(src, name + ".rda"))
    return rdata.conversion.convert(p, default_encoding="utf8")[name]
def num(v):
    v = float(v)
    return str(int(v)) if v == int(v) else repr(round(v, 6))
mix = load("rockjock_mixtures")
os.makedirs(os.path.join(dst, "rockjock_mixtures"), exist_ok=True)
for k, df in mix.items():
    with open(os.path.join(dst, "rockjock_mixtures", f"{k}.xy"), "w", newline="\n") as f:
        for t, c in zip(df["tth"], df["counts"]): f.write(f"{num(t)} {num(c)}\n")
    print(k, len(df), df["tth"].min(), df["tth"].max(), df["counts"].min(), df["counts"].max())
w = load("rockjock_weights")
w.to_csv(os.path.join(dst, "rockjock_weights.csv"), index=False, lineterminator="\n")
lib = load("rockjock")
xrd, tth, ph = lib["xrd"], lib["tth"], lib["phases"]
with open(os.path.join(dst, "rockjock_library.csv"), "w", newline="\n") as f:
    f.write("tth," + ",".join(map(str, xrd.columns)) + "\n")
    for i in range(len(tth)): f.write(num(tth[i]) + "," + ",".join(num(v) for v in xrd.iloc[i].values) + "\n")
ph.to_csv(os.path.join(dst, "rockjock_library_phases.csv"), index=False, lineterminator="\n")
print("library", xrd.shape, float(tth[0]), float(tth[-1]))
