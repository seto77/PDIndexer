# Release notes

<!-- 261202Cl 新設: GitHub の Release ページには 1 行の要約とダウンロードの表だけを載せ、各版の詳細はこの頁に書く (作者指示。ReciPro と同じ)。
     「Earlier versions」は PDIndexer/Version.cs の History から機械で写した (英語の頁では、日本語だけの古い項目を省いた)。
     次の版の番号と日付は、公開のときに入れる。 -->

This page describes what changed in each version of PDIndexer. The [release page on GitHub](https://github.com/seto77/PDIndexer/releases) gives only a one-line summary and the download links for each version; the details are written here.

## Next version

PDIndexer now runs on .NET 11 and has a new window, **Phase Finder**, which searches the database for phases from the peaks of a profile. Many errors in the calculations and in the handling of files were corrected, so some values change.

### New functions

- **Phase Finder** (`Ctrl+Shift+K`): searches AMCSD, and optionally COD, for the phases that account for the peaks, and lists them from the most likely one. For profiles measured in 2θ with monochromatic X-rays, the intensities of the lines are compared, too. You can specify the elements, allow the lattice to be scaled (high pressure, high temperature), pick peaks by hand, and look for the next phase after excluding the peaks of the phases already known. See [Phase Finder](9-phase-finder.md).
- **nxs files**: the coefficients of each detector can be chosen from a calibration history file, and the detector number is added to the name of the profile.
- **Profile list**: several selected profiles can be moved up and down together.
- **Exports**: CSV and TSV files can be written with the log10 intensity; existing files are confirmed together.

### Values that change

- **nxs (energy-dispersive)**: the calibration coefficients a0, a1, a2 and the low-energy cutoff are in eV, regardless of the displayed unit. If you entered coefficients corresponding to keV, multiply all three by 1000 (e.g. 0, 0.0666, 0 → 0, 66.6, 0). Sums of frames no longer overflow.
- **pdi2 files**: the points of zero intensity at both ends, the errors, wavelengths longer than 1 nm and the background settings are read as they were saved. Only a background taken from a reference profile starts turned off.
- **2θ calibration**: the correction is applied to the measured 2θ, before the conversion of the horizontal axis and before its shift, so it also takes effect on d, q, radians, centidegrees and other wavelengths. The calibration with an internal standard does not depend on the shift, and does not change the coefficients when there are fewer reflections than coefficients or when the ones in use are better.
- **Intensity axis**: logarithm and CPS are applied to profiles at once when they are read. Profile operations, the removal of peaks and the CSV, TSV and GSAS exports use the linear intensity.
- **Peak fitting**: `Simple` measures only the position of the maximum (intensity, width and errors are blank). A flat window is treated as not measured. In the pattern decomposition, peaks whose search ranges overlap are always solved together.
- **Sequential analysis**: values that could not be determined are `NaN` (previously the values of the preceding profile could remain).
- **Lattice refinement, equations of state, electron intensities, searches**: weights, error propagation and trigonal crystals with rhombohedral axes, the formulas of the equations of state, the Kirkland electron scattering factors, and the searches of the crystal database.
- **Profile operations**: points calculated from a profile without errors have no error (`NaN`).
- **GSAS export**: when the intensity is in CPS and the errors were not measured, the error is √(I/T). A file is not written when a point without an error has a negative intensity.

### Operations that change

- **Database (cdb4)**: the databases now contain powder diffraction lines. COD is downloaded without asking when it is missing or not the latest. Older versions of PDIndexer cannot read the new COD.
- **Neutrons**: the energy axis cannot be used until its conversion is corrected. Please use TOF or d.
- **Files**: when the crystal list or the settings cannot be read, a copy is kept before continuing. Deleting a profile used as a background is confirmed. Old `.pdi`, `.pdi2` and `cdb2` files written with BinaryFormatter cannot be read.
- **.NET Desktop Runtime 11** is required for the installer version (the installer guides you). The portable ZIP contains the runtime.

## Earlier versions

One-line summaries, the same as `Help` ▸ `Version History`.

### 2026

- **ver4.465** (2026/10/26) Added a chemical composition window (oxide/halide/sulfide conversion with valences) to the crystal right-click menu, and updated atomic weights to CIAAW 2024.
- **ver4.464** (2026/07/03) Added an arm64 distribution package. Various bug fixes.
- **ver4.463** (2026/06/25) Migrated the installer to WiX, improved resource disposal around startup and image handling, and fixed a WinForms designer issue.
- **ver4.462** (2026/06/01) Updated tooltips and added a portable ZIP package as an alternative distribution format.
- **ver4.461** (2026/04/14) Refactored the macro API to access FormMain via public properties instead of raw WinForms controls, and fixed typos in Help attributes.
- **ver4.460** (2026/04/06) Reduced the size of the installer package.
- **ver4.459** (2026/03/17) Overall code optimization and removal of deprecated syntax.

### 2025

- **ver4.458** (2025/12/12) Fixed bugs on program update and crystal database functions.
- **ver4.457** (2025/12/03) Added new horizontal axis units (centi-degree and milli-radian).
- **ver4.456** (2025/11/26) Fixed a minor bug.
- **ver4.455** (2025/11/20) Fixed a minor bug.
- **ver4.453** (2025/11/19) Added a new EOS for NaCl B1 (Skelton et al. 1984). The framework has been changed to .Net Desktop Runtime 10.0.
- **ver4.452** (2025/09/26) Fixed bugs on loading crystal database.
- **ver4.451** (2025/06/04) Fixed a minor bug on the 'Fitting Diffraction Peaks'. Crystal Database has been updated.

### 2024

- **ver4.450** (2024/12/07) Fixed a minor bug on the clipboard operation.
- **ver4.449** (2024/12/06) Fixed a minor bug when loading/saving the version number. (thx to Loïc Toraille-san)
- **ver4.448** (2024/12/03) Further bug fixes have been made regarding the decimal separator issue. (thx to Loïc Toraille-san)
- **ver4.447** (2024/12/02) The framework has been changed to .Net Desktop Runtime 9.0. Fixed bugs on decimal separator symbols (thx to Loïc Toraille-san, see github.com/seto77/PDIndexer/issues/2).
- **ver4.446** (2024/06/30) Fixed a bug where the app icon was not displayed. Updated the crystal database.

### 2023

- **ver4.445** (2023/12/06) Fixed bugs when loading \*.npd files (thx to Shibasaki-san).
- **ver4.443** (2023/11/27) The target framework has been changed to .Net Desktop Runtime 8.0. Fixed a minor bug (thx to Okazaki-san).
- **ver4.442** (2023/10/07) Update crystal database. Fixed minor bugs.
- **ver4.441** (2023/07/01) Fixed a bug on loading \*.pdi2 format files.
- **ver4.440** (2023/05/24) Improved registry read/write.The registry is cleared the first time this version is launched.
- **ver4.439** (2023/05/23) Fixed bugs on loading txt-format profiles.
- **ver4.438** (2023/05/18) Fixed a minor bug on loading edx profiles.
- **ver4.437** (2023/04/22) Fixed a problem where changes in horizontal axis units were not working. Changed the profile format to '\*.pdi2'.
- **ver4.436** (2023/03/18) Fixed minor bugs.
- **ver4.435** (2023/03/07) Fixed bugs on the 'Macro function'.
- **ver4.434** (2023/02/13) Improved 'Sequential Analysis'.
- **ver4.433** (2023/02/10) Improved 'Sequential Analysis'.
- **ver4.432** (2023/02/06) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.431** (2023/01/31) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.430** (2023/01/30) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.428** (2023/01/27) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.427** (2023/01/26) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.426** (2023/01/25) Improved peak fitting accuracy.
- **ver4.425** (2023/01/24) Fixed bugs on 'Fitting peaks'.
- **ver4.424** (2023/01/20) Improved 'Fitting peaks'. Fixed design bugs on Japanese mode.
- **ver4.423** (2023/01/19) Improved macro functions. Improved 'Sequential Analysis'
- **ver4.421** (2023/01/18) Fixed a minor bug on 'Fitting Diffraction Peaks'.
- **ver4.420** (2023/01/07) Improved 'Sequential Analysis'.
- **ver4.418** (2023/01/06) Improved 'Sequential Analysis' (former 'Stress Analysis').

### 2022

- **ver4.416** (2022/12/08) Fixed a minor bug in loading CIF files.
- **ver4.415** (2022/11/30) Fixed a minor bug in 'Crystal Database' function.
- **ver4.414** (2022/11/28) Fixed a minor bug.
- **ver4.413** (2022/11/16) Target framework has been changed to .Net Desktop Runtime 7.0.
- **ver4.412** (2022/06/30) Added a new EOS for Pb (Strässle et al., 2014).
- **ver4.411** (2022/06/22) Fixed a bug related to multiplicity calculations for point group -3 (hexagonal setting).
- **ver4.410** (2022/06/21) Improved: Support for \*.xy file.
- **ver4.409** (2022/06/17) Improved decoding of CIF files.
- **ver4.408** (2022/06/16) Fixed an issue where Wykoff positions were incorrectly displayed in some space groups. Support for CIF containing "D" (deuterium)
- **ver4.407** (2022/04/19) Fixed a minor bug on loading \*.npd, \*.rpt, and \*.xbm files.

### 2021

- **ver4.406** (2021/12/15) Renewed the crystal database.
- **ver4.405** (2021/11/12) Target framework is changed to .Net 6.0.
- **ver4.404** (2021/10/15) Fixed minor bugs on the Macro function.
- **ver4.403** (2021/07/28) Fixed a minor bug when loading CSV file. Renewed AMCSD database.
- **ver4.402** (2021/07/09) Fixed a minor bug when fitting peaks.
- **ver4.401** (2021/07/06) Fixed a minor bug when loading MPLOT FILE files.
- **ver4.400** (2021/07/05) Fixed a minor bug when loading gsa files.
- **ver4.399** (2021/07/02) Target framework is changed to .Net 5.0. Added new EOSs (Fratanduono+ 2021).
- **ver4.398** (2021/05/13) Fixed a bug on loading 'NPD' format files.
- **ver4.397** (2021/05/01) Fixed minor bugs and improved computation speed on 'Stress Analysis'.
- **ver4.396** (2021/04/04) Fixed a minor bug on the recent update.
- **ver4.395** (2021/04/04) Improved loading of multiple-EDX.  Added EOSs of molybdenum.

### 2020

- **ver4.394** (2020/12/02) Fixed a GUI bug. Added the option: 'Save the crystal list when closing'
- **ver4.393** (2020/12/01) Fixed a minor bug when loading crystal list.
- **ver4.392** (2020/10/22) Added: 3rd order Vinet equation to the EOS function.
- **ver4.391** (2020/10/17) Improved: Macro functions.
- **ver4.390** (2020/10/16) Improved: Speed up drawing profiles. Added: New macro functions.
- **ver4.388** (2020/10/15) Added new EOS formulae (4th BM, AP2, Keane).
- **ver4.387** (2020/10/14) Added three EOS for Re (Thank you, Dr. Sakai), and fixed minor bugs.
- **ver4.386** (2020/09/04) Fixed minor bugs. Thank you, Dr. Farla!
- **ver4.385** (2020/09/03) Fixed minor bugs.
- **ver4.384** (2020/07/30) Added the AMCSD crystal database to 'Crystal Parameter' window.
- **ver4.383** (2020/05/01) Fixed GUIs.
- **ver4.382** (2020/04/26) Fixed a problem on loading Neutron TOF data.
- **ver4.381** (2020/03/27) Refixed a bug on loading multiple profiles.
- **ver4.380** (2020/03/22) Fixed a bug on loading multiple profiles.
- **ver4.379** (2020/03/03) Fixed a minor bug on distribution problem.
- **ver4.378** (2020/03/01) Changed: Download site is changed to GitHub.

### 2019

- **ver4.377** (2019/11/08) Fixed a minor bug on 'Fitting Diffraction Peaks'.
- **ver4.376** (2019/11/07) Minor improvements when loading nxs format.
- **ver4.375** (2019/10/06) Improved. nxs format is available.
- **ver4.367** (2019/06/11) Minor improvements.
- **ver4.365** (2019/06/10) Minor improvements.
- **ver4.364** (2019/05/21) Fixed minor bugs.
- **ver4.362** (2019/04/10) Changed the installer. ClickOnce version will be not maintained in the future.
- **ver4.351** (2019/03/21) Minor improvement.
- **ver4.350** (2019/03/19) Fixed a bug on loading irregular space groups.
- **ver4.349** (2019/03/18) Added an option when exporting profiles.
- **ver4.348** (2019/02/20) Changed .Net framework version to 4.7.2.

### 2018

- **ver4.347** (2018/12/20) Fixed minor bugs.
- **ver4.346** (2018/11/20) Modified some inconsistencies.
- **ver4.345** (2018/10/29) Fixed a minor bug.
- **ver4.344** (2018/10/21) Renewed libraries.
- **ver4.343** (2018/02/21) Fixed a minor bug.
- **ver4.342** (2018/01/26) Improved a compatibility of CSV file format.

### 2017

- **ver4.341** (2017/11/27) Fixed a minor bug.
- **ver4.34** (2017/11/18) Added a new function '2 theta offset' in 'Profile parameter' form. It is designed for Bragg-Brentano diffractmetry, and possible to calibrate the offset parameters using internal standard.
- **ver4.329** (2017/11/17) Moved 'Remove K\_Alpha2' option to the 'Profile parameter' form.

### 2016

- **ver4.328** (2016/12/04) Fixed a minor bug.
- **ver4.327** (2016/12/02) Fixed a digit separator (, or .) problem.
- **ver4.326** (2016/11/29) Fixed a digit separator (, or .) problem.
- **ver4.325** (2016/11/28) Minor improvements.
- **ver4.324** (2016/11/25) Minor improvements.
- **ver4.323** (2016/11/17) Minor improvements.
- **ver4.322** (2016/11/11) Added a shortcut key of Ctrl + Alt + Space, which changes a checked state of a selected plane in 'FormFitting'.
- **ver4.321** (2016/11/07) Added a shortcut key of Ctrl + Shift + Space, which changes a checked state of a selected crystal.
- **ver4.32** (2016/06/15) Improved to read a '\*.xbm' (XRayBinFile) files. Fixed minor bugs.
- **ver4.316** (2016/06/13) Fixed minor bugs.

### 2015

- **ver4.315** (2015/12/23) Fixed a bugs on initial loading.
- **ver4.314** (2015/12/21) Added: Initializing steps are displayed.
- **ver4.313** (2015/12/18) Fixed a minor bug on input form for rhombohedral settings.
- **ver4.312** (2015/12/11) Fixed a minor bug on Wyckoff position.
- **ver4.312** (2015/12/09) Fixed minor bugs.
- **ver4.311** (2015/11/30) Fixed minor bugs.
- **ver4.31** (2015/10/31) Added: EOS of MgO (Tange+ 2009) and Pt, Au (Yokoo+ 2009).
- **ver4.306** (2015/08/28) Fixed a minor bug.
- **ver4.305** (2015/03/18) Fixed a bug about the calculation of Debye-Waller factor
- **ver4.304** (2015/03/06) Fixed: a bug on editing monoclinic crystal. (thx Niwa-san)
- **ver4.303** (2015/03/04) Improved macro functions.
- **ver4.302** (2015/03/02) Improved macro functions.
- **ver4.301** (2015/01/25) Fixed: a minor bug on an initial loading for ZIP version.

### 2014

- **ver4.30** (2014/12/26) Added macro functions.
- **ver4.297** (2014/12/03) Fixed a minor bugs on the clipboard operation.
- **ver4.296** (2014/11/20) Fixed bugs on the refinements of cell constants for triclinic symmetry.
- **ver4.295** (2014/11/14) Fixed minor bugs.
- **ver4.294** (2014/11/10) Fixed minor bugs.
- **ver4.293** (2014/11/08) Fixed a minor bug on UI. Added blinking mode, by right double clicks on crystal list
- **ver4.292** (2014/10/28) Added: EOS of NaCl B1 (Matsui et al 2012) and NaCl B2 (Ueda et al. 2008).
- **ver4.291** (2014/10/08) Fixed minor bugs.
- **ver4.29** (2014/10/06) Improved: possible to receive multi profiles from IPAnalyzer
- **ver4.28** (2014/05/15) Improved: 'Fitting parameter' design. Fixed: load error on neutron TOF data format.
- **ver4.273** (2014/02/13) Fixed minor bugs.
- **ver4.272** (2014/02/12) Fixed minor bugs.
- **ver4.271** (2014/01/31) Fixed minor bugs.
- **ver4.27** (2014/01/30) Added: Unit q (wavenumber) has been available as horizontal axis units.

### 2013

- **ver4.264** (2013/12/26) Fixed minor bugs.
- **ver4.263** (2013/12/25) Fixed minor bugs.
- **ver4.262** (2013/12/17) Improved: Language option.
- **ver4.261** (2013/11/10) Fixed a minor bug when profile reading
- **ver4.26** (2013/11/10) Added: Comment option for profiles. A button which checks/unchecks all profiles
- **ver4.255** (2013/11/10) Fixed a bug on design.
- **ver4.254** (2013/11/06) Fixed minor bug on a clipboard operation.
- **ver4.253** (2013/10/01) Fixed minor bug on an FFT calculation.
- **ver4.252** (2013/09/30) Fixed minor bug on form designs.
- **ver4.251** (2013/07/15) Fixed minor bug on CIF file conversion.
- **ver4.25** (2013/06/14) Added: EOS of NaCl (B2) (Sakai et al. 2011) and Pt (Matsui et al., 2009) into 'EOS form'.
- **ver4.242** (2013/03/11) Fixed small bug.
- **ver4.241** (2013/02/26) Changed address of help page.
- **ver4.24** (2013/02/25) Added: Update check function.
- **ver4.23** (2013/02/21) Added: CIF file export function
- **ver4.22** (2013/02/09) Improved: GSAS export function
- **ver4.21** (2013/01/25) Improved: speed of bandpass function
- **ver4.20** (2013/01/23) Added: Remove Kalpha2 function
- **ver4.19** (2013/01/07) Added 'Mask and Interpolation' function, and 'Remove diffraction peaks' function.

### 2012

- **ver4.184** (2012/12/27) Fixed minor bugs.
- **ver4.183** (2012/12/05) Fixed minor bugs.
- **ver4.182** (2012/11/29) Fixed bugs about 'Profile Operation'.
- **ver4.181** (2012/11/28) Fixed: many minor bugs.
- **ver4.18** (2012/11/26) Added: Algebraic operation of profile(s). Fixed many bugs.
- **ver4.17** (2012/11/25) Improved: Appearance of profile list box, bug fixed: zoom out behabiour.
- **ver4.161** (2012/11/12) Improved: Appearance of vertical and horizontal unit.
- **ver4.16** (2012/07/18) Added: A function to shift x-axis.
- **ver4.15** (2012/06/29) Added: Error bar option.
- **ver4.141** (2012/06/29) Fixed A tiny bug .
- **ver4.14** (2012/06/28) Added: Export GSAS-ESD format function.
- **ver4.131** (2012/06/28) Fixed: problems when reading CIF files.
- **ver4.13** (2012/05/23) Added: Logarithm intensity mode.
- **ver4.12** (2012/05/22) Added: Conunts per second mode for vertical axis.

### 2011

- **ver4.11** (2011/12/25) Fixed: a multiplicity calculation for trigonal symmetry was corrected.
- **ver4.02** (2011/11/14) Fixed: infinite loop error on EOS calculation and diffraction peak error of flexible crystal mode (thanks motty).
- **ver4.01** (2011/10/31) Fixed: crystal control design in Japanese mode (thanks riko).
- **ver4.00** (2011/10/21) Added language option (English/Japanese).

117 older versions are described only in Japanese; see the Japanese page.
