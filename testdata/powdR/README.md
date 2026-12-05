# RockJock mixtures and reference patterns (from the R package powdR)

Test data for tuning and checking the Phase Finder (automatic phase identification) of PDIndexer.
These files are **not** part of the PDIndexer program or its installer.

## Source

- R package **powdR 1.3.0** (B. Butler, S. Hillier; contributors D. Beaudette, D. Eberl), CRAN archive:
  <https://cran.r-project.org/src/contrib/Archive/powdR/powdR_1.3.0.tar.gz>
  (downloaded 2026-12-05, SHA-256 `7c691e45c28ef12626f908123b3b5031eeedadf81edb096f7cff19d2fa207dae`).
  Repository: <https://github.com/benmbutler/powdR>.
- Datasets used: `rockjock_mixtures`, `rockjock_weights` and `rockjock`
  (documentation: <https://search.r-project.org/CRAN/refmans/powdR/html/rockjock_mixtures.html>).
- The measurements originate from RockJock: Eberl, D.D., 2003. *User's guide to RockJock - A program for determining
  quantitative mineralogy from powder X-ray diffraction data.* Boulder, CA.
- powdR: Butler, B.M., Hillier, S., 2021. powdR: An R package for quantitative mineralogy using full pattern summation of
  X-ray powder diffraction data. *Computers & Geosciences* 147, 104662. <https://doi.org/10.1016/j.cageo.2020.104662>

## License

powdR is distributed under **GPL-2** (`License: GPL-2 | file LICENSE` in its DESCRIPTION).
The files in this folder are taken or converted from that package and remain under its terms;
they are kept separately from the MIT-licensed source code of PDIndexer.

## Files

| File | Contents |
|---|---|
| `rockjock_mixtures/Mix1.xy` … `Mix8.xy` | 8 measured synthetic mixtures, as published. Two columns: 2θ (degrees) and counts. 5–65°, step 0.02° (3001 points). Cu Kα (Kα1 and Kα2 not separated; powdR states only "Cu K-alpha"). |
| `rockjock_mixtures_corrected/Mix1.xy` … `Mix8.xy` | The same mixtures with the 2θ zero-point error corrected (see below). **Use these for testing the Phase Finder.** |
| `rockjock_weights.csv` | Weighed composition of the mixtures (wt%). Every mixture contains 20 wt% corundum. |
| `rockjock_library.csv` | 168 reference patterns of the RockJock library on the same 2θ grid (first column `tth`, then one column per phase ID). powdR normalised each pattern to 10,000 counts at its maximum. |
| `rockjock_library_phases.csv` | Phase ID, phase name and reference intensity ratio (RIR, corundum = 1) of each reference pattern. |
| `original/*.rda` | The unchanged R data files from the package (`data/` folder). |
| `convert_rda.py` | The script that wrote the text files from `original/*.rda` (uses the Python package `rdata`). |
| `correct_2theta.py` | The script that wrote `rockjock_mixtures_corrected/` from `rockjock_mixtures/` (uses numpy and scipy). |

Composition (wt%; Q = quartz, Kfs = K-feldspar "ORDERED_MICROCLINE", Pl = plagioclase "LABRADORITE",
Kln = kaolinite "KAOLINITE_DRY_BRANCH", Sme = dioctahedral smectite "MONTMORILLONITE_WYO", Ill = illite "ILLITE_1M_RM30", Crn = corundum):

| | Q | Kfs | Pl | Kln | Sme | Ill | Crn |
|---|---|---|---|---|---|---|---|
| Mix1 | 0 | 4 | 20 | 12 | 36 | 8 | 20 |
| Mix2 | 4 | 8 | 36 | 20 | 0 | 12 | 20 |
| Mix3 | 8 | 12 | 0 | 36 | 4 | 20 | 20 |
| Mix4 | 12 | 20 | 4 | 0 | 8 | 36 | 20 |
| Mix5 | 20 | 36 | 8 | 4 | 12 | 0 | 20 |
| Mix6 | 36 | 0 | 12 | 8 | 20 | 4 | 20 |
| Mix7 | 0 | 8 | 40 | 4 | 12 | 16 | 20 |
| Mix8 | 8 | 4 | 4 | 0 | 24 | 40 | 20 |

## 2θ correction

In the published mixtures the peaks lie about 0.15–0.2° (2θ) **below** their calculated positions
(e.g. corundum 104 at 34.96° instead of 35.15°): a zero-point error of the measurement.
The reference patterns of the library do not show this shift.

`rockjock_mixtures_corrected/` removes this error with the corundum that every mixture contains (20 wt%) as an internal standard:

1. Six strong corundum reflections (012, 104, 110, 113, 024, 116) are each fitted with a pseudo-Voigt doublet
   (Cu Kα1 1.5405929 Å and Kα2 1.5444274 Å, intensity ratio 2:1) on a linear background.
2. The calculated 2θ(Kα1) comes from a = 4.7596 Å, c = 12.9922 Å
   (the median of the room-condition corundum entries of the AMCSD database bundled with PDIndexer).
3. The correction of a mixture is the median of (calculated − fitted) over the six reflections, rounded to 0.001°,
   and is added to every 2θ value. The counts are unchanged.

| | Mix1 | Mix2 | Mix3 | Mix4 | Mix5 | Mix6 | Mix7 | Mix8 |
|---|---|---|---|---|---|---|---|---|
| Correction (°) | +0.193 | +0.189 | +0.181 | +0.195 | +0.144 | +0.189 | +0.189 | +0.190 |

Check: after the correction, quartz 101 and 112 (a = 4.9134 Å, c = 5.4052 Å) lie within 0.03° of their calculated positions
in the six mixtures that contain quartz. The six corundum differences of a mixture still fall by about 0.02° from 25° to 58°;
this is small against the tolerance of the Phase Finder, so a single constant per mixture is used.

## Notes for use with PDIndexer

- Open a file of `rockjock_mixtures_corrected/` and set the X-ray wavelength to **Cu Kα1 (0.15406 nm)**,
  the wavelength the correction was made for.
- The smectite (turbostratic, broad and asymmetric bands) cannot be identified from peak positions;
  the other phases can.
- Weak minor phases (4 wt% K-feldspar in Mix1 and Mix8, 4 wt% kaolinite in Mix5) are at the limit of detection.
