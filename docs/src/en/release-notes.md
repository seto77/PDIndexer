# Release notes

<!-- 261202Cl 新設、同日 ReciPro と同じ形に作り直し: GitHub の Release ページと Version.cs の History には 1 行の要約だけを載せ、各版の詳細はこの頁に書く (作者指示)。
     v.4.459 以降の節は History の 1 行と git の履歴 (本体と共有ライブラリのコミット) から書いた。
     「Earlier versions」は PDIndexer/Version.cs の History から機械で写し、2011 年までの日本語の 117 項目は、この英語の頁でだけ英訳に置き換えた (日本語の頁と Version.cs は原文のまま)。
     次の版の日付は、公開のときに入れる。生成: .project-guidance の rn3.py。 -->

This page describes what changed in each version of PDIndexer. The [release page on GitHub](https://github.com/seto77/PDIndexer/releases) gives only a one-line summary and the download links for each version; the details are written here. Versions from v.4.459 on have a section of their own; older versions are listed with their one-line summary.

## v.4.466 (2026-12-XX)

Moved to .NET 11 (the MSI build needs .NET Desktop Runtime 11.0). Added 'Phase Finder', which searches the crystal databases (new format, cdb4) for the phases of a profile. Fixed many errors in calculations and file handling; some values change.

Many of the errors were found in reviews of the code and the manual in November 2026, and some are old. Recalculate results made under the conditions below. PDIndexer, ReciPro, CSManager and IPAnalyzer are released together; crystals cannot be passed between old and new versions, so update all of them.


- **Runtime**: PDIndexer runs on .NET 11. The MSI installer needs the .NET Desktop Runtime 11.0 (not only the .NET Runtime); the portable ZIP includes the runtime.
- **Phase Finder (new)**: `Ctrl+Shift+K` or `Phase Finder (K)` on the toolbar. It searches AMCSD, and optionally COD, for the phases that account for the peaks of a profile (detected automatically or picked by hand), lists them from the most likely one and draws the lines of the selected candidate on the profile. For profiles measured in 2θ with monochromatic X-rays, the intensities of the lines are compared too. Elements can be required or excluded, the lattice can be scaled (up to ±10 %, for high pressure or temperature), and the peaks of the crystals checked in the crystal list can be left out to look for the next phase. See [Phase Finder](9-phase-finder.md).
- **Crystal database (cdb4)**: each crystal holds its powder diffraction lines (position and X-ray intensity). The bundled AMCSD was rebuilt from the originals (21,588 crystals, 122 of them new; in 5,985 crystals U13 and U23 had been swapped). COD is downloaded without asking when it is missing or not the latest. `.cdb3` files are no longer read. The d-value search compares the 16 strongest lines for Cu Kα, so it can find other crystals than before; the search by cell constants, which never found anything (Å and degrees were compared with nm and radians), works, and deuterated crystals count as containing H.
- **Lattice refinement (fix)**: the errors of the cell constants and the volume are propagated with the full covariance matrix (the volume error had the wrong dimensions in every crystal system except triclinic, e.g. √3·a·σa instead of 3a²·σa for cubic; the errors of the monoclinic cell constants and the triclinic angle errors were also wrong); the cell constants are not changed by this. Reflections are weighted by 1/sin²(2θ), as the manual states (1/sin²θ under-weighted high-angle reflections; in a Monte Carlo test with reflections up to 2θ ≈ 150° the errors were 6–15 % too large, with reflections only below about 105° at most 3 %), and on the centidegree and milliradian axes the results no longer depend on the unit (up to 163 % before). Trigonal crystals on rhombohedral axes are refined as a and α (before, e.g. corundum gave a = 7.66 Å, γ = 120°).
- **Peak fitting (fix)**: `X Err` is the standard error of the fitted position (the old value did not depend on the noise and scaled inversely with the intensity, so it had no fixed relation to the actual error; in synthetic tests it was 160–330 times too large). The integral of Split Pearson VII was wrong when the exponents of the two sides differ (about 5 % in a test) and diverged at A = −1, the pseudo-Voigt fits used a derivative that was π times too large, and the R column could show the residual of another trial. When a reflection entered or left the list of a crystal (for example the first one, after the range changed), the settings of the reflections (search range, FWHM, function, check) and their fitted values moved to the neighbouring reflection. `Simple` searches the whole `Search Range` (it was 1/4 of it with Cu Kα on a degree axis) and measures only the position of the maximum. In `Pattern Decomposition`, `in each crystal` groups the peaks crystal by crystal (before, it pooled the peaks of all checked crystals, like `between crystals`), and peaks whose search ranges overlap are always solved together.
- **2θ offset and Kα2**: the 2θ offset (`1. 2θ offset`) is applied to the measured 2θ, before the conversion of the horizontal axis and before the `Shift`, so it now takes effect correctly on every axis (before, it was added to the displayed value after the conversion and the shift: it had no effect on d and q axes, and on radian, centidegree and other-wavelength axes it was added in the wrong unit or at the wrong angle, e.g. a0 = 1 added 1 rad on a radian axis). The calibration with an internal standard needs the axis in 2θ (degrees) at the measured wavelength and the standard checked in the crystal list; with the shift on, the shifted positions are fitted to the standard (as before). The coefficients are kept when fewer reflections than coefficients are found, when the correction would not be monotonic, or when the current coefficients are better. `5. Remove Kα2` works only when the horizontal axis is 2θ (degrees) at the measured wavelength and the intensity axis is linear; otherwise the status bar names the profiles from which Kα2 was not removed (before, it was subtracted at wrong positions on other axes).
- **Crystals and calculated intensities (fix)**: anisotropic U had no effect in their off-diagonal terms in cells with right angles (U12 was halved in hexagonal cells) and none at all in crystals read from a crystal list, and in hexagonal settings the U of atoms generated by a two-fold axis along [210] or [120], or by a mirror normal to one of these axes, were oriented as for the other axis. CIF files without a Hall symbol opened in the first setting of their space-group number (299 of the 530 settings were affected); Hall symbols were compared without their spaces, so P312 became P3₂ and P622 P6₂; and coordinates with an uncertainty were lost when the origin was shifted. Trigonal and hexagonal coordinates near multiples of 1/12 lost their sign (36 AMCSD entries). Reflections could be missing in strongly oblique cells. Electron intensities of neutral atoms use Kirkland's scattering factors instead of Peng's (Peng's fit is off by 2–4 % up to s = 2 Å⁻¹). Negative displacement parameters are treated as zero, so the temperature factor never exceeds 1 (before, the intensities of such crystals grew at high angles; the lines of 349 AMCSD and 1,283 COD entries change). Crystals received from ReciPro or CSManager lost values with uncertainties. Import affected crystals again.
- **Identical d-spacings (new option)**: the Crystal Parameter window has `Combine peaks with identical d-spacings`, on by default. Reflections that are not crystallographically equivalent but have exactly the same d (e.g. (hkl) and (−h−k−l) of a crystal without a centre of symmetry, (120) and (210) in point group 23, or (333) and (511) of a cubic crystal) are drawn as one line with their intensities added, and all their indices are shown (e.g. `1 1 1 + 1 1 -1`); uncheck it to see them as separate lines. From v.4.459 to v.4.465, (hkl) and (−h−k−l) of crystals without a centre of symmetry were drawn as two lines with half the height each unless `Combine adjacent peaks` was on.
- **Equations of state (fix)**: MgO (Tange et al. 2009) gave wrong pressures at low temperature (−2.39 GPa instead of −0.67 GPa at V/V₀ = 1 and 50 K; NaN at 0 K); Pt (Matsui et al. 2009) gives 0 GPa at the reference state also when T₀ is not 300 K; the 3rd-order Vinet equation with temperature-dependent K₀ and V₀ always gave 0 GPa, and a Mie–Grüneisen equation with q = 0 lost its thermal pressure. The gold scale of Shim et al. (2002) was labelled 'Sim (02)'. In the EOS tab of a crystal, the Vinet parameters (η, β, ψ) were not restored when another crystal was selected.
- **nxs and energy-dispersive files**: for nxs, the calibration coefficients a0, a1, a2 and the low-energy cutoff are in eV whatever the displayed unit; if you entered coefficients for keV, multiply all three by 1000 (e.g. 0, 0.0666, 0 → 0, 66.6, 0). Frames are summed without overflow, detectors are named `ch00`, `ch01` (both were named '… - System.Int32[,]' and their CSV files overwrote each other), and the coefficients can be taken from a calibration history file. For XBM, RPT and NPD files the default take-off angle is 5° (it was 0°), and the take-off angles written in RPT and NPD files are read correctly with a decimal comma (4.95 was read as 495).
- **pdi2, crystal lists and exports**: opening a `.pdi2` file keeps the points of zero intensity at both ends, the errors, wavelengths longer than 1 nm and the background settings (only a background taken from a reference profile starts turned off). Opening a `.pdi` or `.pdi2` file or a crystal list no longer rewrites it (in profile files every 'pt' became 'Pt'), and these files are saved through a temporary file. CSV and TSV files use '.' as the decimal separator; on a logarithmic intensity axis they hold the linear intensity unless the log10 file type is chosen in the save dialog (before, the log10 values were written without notice). GSAS files convert 2θ to centidegrees from the displayed unit (it was multiplied by 100 whatever the unit), keep measured errors and fill only missing ones with √I, or √(I/T) in CPS. Settings are no longer all erased (macros and instrument coefficients included) when their version number is missing or unreadable; settings of versions before 4.440 are copied to `PDIndexer_backup` before they are cleared, and a crystal list (`default.xml`) or macros that cannot be read are copied before PDIndexer continues.
- **Sequential analysis and profiles**: the sequential analysis takes d from the displayed axis and writes 2θ in degrees (on d, radian and centidegree axes both were wrong); values that cannot be determined are NaN (before, those of the preceding profile could remain). Logarithm and CPS are applied to new profiles at once. On a logarithmic intensity axis, profile operations, the removal of fitted peaks and the GSAS export use the linear (not logarithmic) intensity, with CPS kept (before, the log10 values were used). Error bars use the converted errors (in CPS with a 10 s exposure they were ten times too long). Products and quotients of profiles propagate their errors (the relative error used was always 1).
- **Other changes**: several profiles can be moved up and down together in the Profile Parameter window. The neutron energy axis cannot be used until its conversion is corrected (use TOF or d), and TOF read in ns is no longer divided by 1000 twice. Switching the wavelength box among X-rays, electrons and neutrons restores the last energy of each (Cu Kα became an electron of about 0.063 keV). `Watch File` detects `.pdi2` files written by IPAnalyzer, and Radial profiles from IPAnalyzer keep the azimuth χ as the horizontal value (before, it was converted as a diffraction angle when another axis, such as d, was displayed). Cell Finder is 1.3–6 times faster per trial, and Send d-values sends the observed d-spacings. In the shared windows, Symmetry information, Beam interaction, the crystal panel (B and U are converted when switched) and the number boxes (with a decimal comma) were corrected. F1 opens the manual in the language of the program, and messages are translated into all 11 languages.

## v.4.465 (2026-10-26)

Added a chemical composition window (oxide/halide/sulfide conversion with valences) to the crystal right-click menu, and updated atomic weights to CIAAW 2024.

- **Chemical composition**: right-click the crystal information of the Crystal Parameter window and choose `Details of the chemical composition` for the wt%, at% and normalized number of atoms of each element, and for a formal conversion to oxides, halides or sulfides with editable valences (the Σ=0 button of an element sets its valence so that the charge per unit cell sums to zero).
- **Atomic weights**: CIAAW 2024 standard atomic weights. The formula and density calculation no longer fails or hangs with zero or negative occupancies.
- **Calculated values (fix)**: X-ray and electron intensities were wrong when consecutive sites of the same element had different occupancies (the scattering factor of the first site was reused). Smoothing had no effect on profiles with unevenly spaced points.
- **Crystals (fix)**: CIF and AMC files with the space group written Pn3n opened as Pm-3m (now Pn-3n), I2₁/a-3 was not recognized in CIF files, and a CIF with an unknown space-group name is identified by its number. Symmetry information has Operations, Properties and Settings tabs and opens Group relations. The d-value search of the crystal database used the tolerance of the 3rd d-value for the 2nd.
- **Other fixes**: once opened, windows that only hide when closed (Crystal Parameter, Fitting diffraction peaks, Equation of state and others) made Windows report that PDIndexer was preventing shutdown or restart. Dropping a table CSV saved by the Fitting diffraction peaks window back on it turned `Split Pearson VII` peaks into `Split Pseudo Voigt`, and the 2θ calibration dialog stayed disabled when no reflection could be used. In a dialog, pressing Enter right after typing a number used the previous value; the Up/Down arrow keys step the value of a numeric box again (they had not worked since the up/down buttons were replaced in v.4.461).

## v.4.464 (2026-07-03)

Added an arm64 distribution package. Various bug fixes.

- **Windows on Arm**: Arm64 packages, `PDIndexer-setup_arm64.msi` and `PDIndexer-v.<ver>_arm64.zip`, are published. The MSI needs the Arm64 build of the .NET Desktop Runtime 10 (the ZIP contains the runtime), and the update check downloads the installer that matches the running build.
- **11 languages**: menus, windows, tooltips and most messages are available in English, Japanese, German, French, Spanish, Italian, Russian, Simplified and Traditional Chinese, Korean and Portuguese. Choose the language from the `Language` menu; PDIndexer asks and then restarts. Labels and buttons that were cut off in eight windows were widened.
- **Manual**: `Help (web)` opens the online manual (before, it opened the bundled Japanese PDF, and nothing in English). The bundled PDF manuals were removed, and the algorithms became an appendix of the online manual. The online manual is also available in these languages; from PDIndexer, F1 and `Help (web)` still open the English pages except in Japanese.

## v.4.463 (2026-06-25)

Migrated the installer to WiX, improved resource disposal around startup and image handling, and fixed a WinForms designer issue.

- **Installer**: it is built with WiX. The recommended file is `PDIndexer-setup.msi`; `PDIndexerSetup.msi` is published as an identical copy so that the update check of older versions can still update. The portable ZIP is now `PDIndexer-v.<ver>.zip`, and the checksum file is no longer published.
- **Beam interaction**: the Scattering factor window of the Crystal Parameter window is now Beam interaction. Its former table is the Reflections tab, and new tabs show scattering factors, attenuation and transport (X-ray, electron and neutron) and fluorescence, using the bundled xraylib 4.2.1. The Crystal Parameter window also shows the mean atomic number (by number and by mass), the mean atomic weight and the atomic and electron number densities.
- **Help**: F1 opens the page of the online manual for the window in use, and title bars show “(F1: Help)”.
- **Exit (fix)**: closing PDIndexer could raise an error from an image still shown in the main window. Crystal lists are saved without default values, so the files are smaller.

## v.4.462 (2026-06-01)

Updated tooltips and added a portable ZIP package as an alternative distribution format.

- **Portable ZIP**: a no-install package for Windows x64 that contains the .NET runtime, for PCs where the MSI cannot be used. Extract it to a folder you can write to; settings are still kept under AppData. Program Updates is hidden in the ZIP package; download a new ZIP to update.
- **Tooltips**: English and Japanese tooltips for the menus and toolbar of the main window, the Profile Parameter, Equation of state, Sequential analysis and Cell Finder windows, and most of the Crystal Parameter window and Symmetry information; Japanese tooltips for the main window and the Fitting diffraction peaks window (English ones existed). They stay for 10 s.
- **Macro editor**: line numbers, automatic indentation, the line and column in the status bar, a `*` in the title for unsaved changes and a question whether to save them when you switch to another macro, syntax errors with line numbers, and a `Stop` button that interrupts step-by-step runs. `Show samples` shows 10 sample macros in the language of the display (English or Japanese). Macros from IPAnalyzer need IPAnalyzer v.3.978 or later.
- **Symmetry information and neutron scattering lengths**: Symmetry information draws ITC-style diagrams of the symmetry elements and general positions (copy as BMP or EMF) and typesets the reflection conditions. Space group No. 7 in the setting P 1 1 b (short symbol Pb) used a wrong symmetry operation (−x, y, z+½ instead of x, y+½, −z), so its equivalent positions were wrong. Neutron scattering lengths follow periodictable 2.1.0, so calculated neutron intensities can change.

## v.4.461 (2026-04-14)

Refactored the macro API to access FormMain via public properties instead of raw WinForms controls, and fixed typos in Help attributes.

- **Macros**: the help in the macro editor was corrected and expanded (typos; `PDI.Drawing.StartY` and `EndY` were described upside down). `PDI.CrystalList.GetCellVolume` returned the number of crystals; it returns the cell volume (Å³) of the selected crystal.
- **Macros from IPAnalyzer**: PDIndexer receives them again (after the move to .NET 9 they had been ignored without a message). This version receives macros from IPAnalyzer v.3.977; IPAnalyzer v.3.978 and later need PDIndexer v.4.462 or later.
- **Number boxes**: the up/down buttons were replaced with a new button drawn at the height of the box (the Up/Down arrow keys no longer changed the value, until v.4.465).

## v.4.460 (2026-04-06)

Reduced the size of the installer package.

- **High-DPI displays**: the start-up dialog (also when it shows the license, the version history or hints) and the X-ray element box of the wavelength settings follow the Windows display scale; their sizes were fixed in pixels.

## v.4.459 (2026-03-17)

Overall code optimization and removal of deprecated syntax.

- **Crystal Parameter window**: on the Basic Info. tab the cell constants can be shown in Å or nm (new Å/nm buttons), and the cell volume is shown in nm³ beside Å³. The Scattering factor window can list d in Å or nm.
- **Japanese tooltips**: added to the Crystal Parameter window (name, formula, density and volume boxes, Basic Info. and Atom Info. tabs), the wavelength box and some horizontal-axis settings.

## Earlier versions

The one-line summaries below are the version history that PDIndexer also shows in `Help` ▸ `About Me`. Entries up to ver3.91 (August 2011) were written in Japanese; they are given here in English translation (the Japanese page keeps the original text).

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
- **ver4.1** (2011/11/15) Improved: color of diffraction peaks is shown next to the crystal name.
- **ver4.02** (2011/11/14) Fixed: infinite loop error on EOS calculation and diffraction peak error of flexible crystal mode (thanks motty).
- **ver4.01** (2011/10/31) Fixed: crystal control design in Japanese mode (thanks riko).
- **ver4.00** (2011/10/21) Added language option (English/Japanese).
- **ver3.91** (2011/08/21) Fixed a bug where the positions of diffraction lines could not be shown when the horizontal axis was set to angle (thanks to Ohfuji-san).
- **ver3.90** (2011/07/22) Introduced the calculation of neutron diffraction intensities. The horizontal-axis settings have changed considerably, so please let me know if you find any bugs.
- **ver3.82** (2011/07/04) Enhanced the 'Detailed Information' function in 'Crystal information'.
- **ver3.815** (2011/03/23) Fixed a bug where the initial FWHM was not applied in FormFitting.
- **ver3.814** (2011/03/22) Changed the internal handling so that values such as '.66667', as written in some CIF files, are read as '2/3' and so on.
- **ver3.813** (2011/03/16) Fixed a miscalculation of the multiplicity for crystals of the point group 6/m.
- **ver3.812** (2011/01/19) Fixed a bug that sometimes made the program crash when reading a file containing Japanese names. The garbled characters themselves are not fixed yet.

### 2010

- **ver3.811** (2010/12/08) Improved the behavior around FormEOS. It now shows only the crystals checked in MainForm.
- **ver3.81** (2010/12/06) Unrolled images can now be received from IPAnalyzer and displayed.
- **ver3.80** (2010/11/08) Native code is now generated in the background at the first start, so the second and later starts are faster.
- **ver3.701** (2010/11/08) Fixed a problem where the symmetry of the triclinic system could not be set properly.
- **ver3.7** (2010/11/07) Faster start-up.
- **ver3.68** (2010/05/09) Added tentative support for receiving RadialPattern data from IPAnalyzer. I plan to add some more of the functions that are needed.
- **ver3.674** (2010/04/18) LPO (sector) data from IPAnalyzer are now received all at once at the end. This should let even slow PCs receive them reliably.
- **ver3.673** (2010/04/05) Improved 'Stress Analysis': Singh's formula is now fitted, following Nishihara et al. (2009). A detailed explanation will follow later.
- **ver3.672** (2010/04/01) Improved 'Stress Analysis': the lattice constants are optimized at every fitting so that peaks are not missed (?).
- **ver3.671** (2010/03/31) Improved 'Stress Analysis': FWHM and intensity are now also output.
- **ver3.67** (2010/03/31) Added a 'Stress Analysis' function on a trial basis. It can be started with Ctrl+Shift+S, but it is still being tested.
- **ver3.66** (2010/03/28) Added a function to delete the registry entries (in 'Option'). Fixed a problem where LPO data could not be received properly.
- **ver3.65** (2010/03/03) An 'AtomicPositionFinder' function is being implemented. Still far from complete, but released for now.
- **ver3.64** (2010/01/25) Files in the NPD (Nippon high Pressure Data Format) format can now be read.

### 2009

- **ver3.63** (2009/12/28) Fixed some errors in the calculation of diffraction intensities.
- **ver3.62** (2009/10/26) Fixed a bug where crystals could not be selected in FormFitting. A common SearchRange and FWHM can now be set in FormFitting.
- **ver3.61** (2009/10/20) Indices of the rhombohedral system are now calculated properly. For cubic crystals, indices are now shown so that h is the largest, e.g. 100 instead of 001.
- **ver3.61** (2009/09/24) Fixed a bug where the background color was not applied when saving a Metafile. The background color and other settings are now remembered.
- **ver3.60** (2009/09/17) Fixed a bug where the check marks were not restored when reading a crystal list. Added more elements and lines of characteristic X-rays (thanks to Nagasako-san).
- **ver3.59** (2009/09/03) Added support for 64-bit operating systems.
- **ver3.58** (2009/08/19) The Vinet EOS can now be used.
- **ver3.57** (2009/08/18) An EOS can now be used for each crystal.
- **ver3.56** (2009/08/03) Fixed a bug where diffraction intensities were sometimes not shown when 'Scalable Intensity' was checked.
- **ver3.55** (2009/07/23) Fixed a bug where the crystal selection was not properly synchronized between MainForm and FormFitting.
- **ver3.54** (2009/07/06) Fixed a bug where crystal information could not be imported from CSManager (thanks to Hitomi-san).
- **ver3.53** (2009/03/12) Fixed a bug where 'All Clear' did not work, and a bug where the reserved crystals (blue and red labels) could be deleted.
- **ver3.52** (2009/03/11) The positions of labels and other options can now be chosen when printing.
- **ver3.51** (2009/03/10) Fixed a problem in importing CIF files, and fixed minor bugs (thanks to Nagasako-san).
- **ver3.50** (2009/02/27) Added Ar (Jephcoat) to EOS, though I am not very confident about it.
- **ver3.49** (2009/02/23) Major changes around the crystal list. Added Ar (Ross et al.) and Re (Zha et al.) to EOS. Many other changes.

### 2008

- **ver3.48** (2008/10/29) Diffraction peaks outside the range are no longer shown. Added a function to reset all temperature factors to 0 at once.
- **ver3.47** (2008/09/13) Fixed the data-reading part. Fixed lines that were sometimes broken in the profile display.
- **ver3.46** (2008/07/06) Added CellFinder, a function to estimate lattice constants from a list of d-values. Still under development.
- **ver3.45** (2008/06/20) Changed the contact details and other information because the author moved to a new position.
- **ver3.44** (2008/04/29) Corrected the lattice constants of SiO2 (CaCl2 structure) in the initial crystal file.
- **ver3.43** (2008/04/27) The name of the output profile is now printed at the top left when printing.
- **ver3.42** (2008/04/22) The crystals to be read or written can now be selected. The first six crystals are reserved for EOS and are always checked. Right-clicking in the atom list box now shows the equivalent positions of the atom.
- **ver3.41** (2008/04/04) Fixed a bug in the routine that judges the equivalence of planes for the point groups 4, -4 and 4/m.
- **ver3.40** (2008/02/27) Fixed a bug where files could not be read correctly.
- **ver3.39** (2008/02/24) Slightly faster calculation of X-ray diffraction intensities.
- **ver3.38** (2008/02/11) Improved cooperation with other software.
- **ver3.37** (2008/02/07) The line width of profiles can now be changed in 'Profile Setting'.
- **ver3.36** (2008/02/06) Images can now be saved in EMF (Enhanced Windows Metafile) format. They can (should) be read by various drawing programs.
- **ver3.35** (2008/01/25) Added tooltips at start-up. Minor bug fixes.
- **ver3.34** (2008/01/24) Fixed the screen design, which looked wrong.
- **ver3.33** (2008/01/22) The folder opened last time is now remembered.
- **ver3.32** (2008/01/21) Changed the publisher.
- **ver3.31** (2008/01/19) Added icon buttons.
- **ver3.30** (2008/01/15) Slightly changed the design.
- **ver3.29** (2008/01/07) Changed the internal format; added support for the errors of lattice constants and atomic positions.

### 2007

- **ver3.28** (2007/12/20) Added output in CSV format (in the File menu).
- **ver3.27** (2007/12/08) Added the calculation of electron wavelengths.
- **ver3.26** (2007/12/07) Fixed a bug related to saving. Profiles are now zoomed by dragging with the right button.
- **ver3.25** (2007/12/07) Fixed a bug related to the axis conversion.
- **ver3.24** (2007/12/06) Multiple profiles can now be saved and read.
- **ver3.23** (2007/12/05) Major update. Added support for EDX (gennie). The horizontal axis can now be converted between angle, energy and d-value (d-spacing).
- **ver3.22** (2007/11/25) Handled an exception that rarely occurred when a crystal was selected. Fixed a bug where part of the Crystal Parameter window was hard to see.
- **ver3.21** (2007/11/16) In Fitting Diffraction Peaks, added a function to copy the fitting results to the clipboard.
- **ver3.20** (2007/11/14) Slightly changed the design.
- **ver3.19** (2007/10/27) Separated the common forms and controls into a DLL.
- **ver3.18** (2007/10/08) Added a function to watch files and read them automatically (from 'Option').
- **ver3.17** (2007/09/17) Corrected the display of diffraction intensity ratios, which was wrong.
- **ver3.16** (2007/08/16) Corrected the calculation of diffraction intensities, which was wrong.
- **ver3.15** (2007/08/10) Fixed a bug in the automatic background search.
- **ver3.14** (2007/07/11) Fixed a bug in showing the diffraction lines of the selected crystal and plane.
- **ver3.13** (2007/07/05) Fixed a bug in the calculation of crystal axes.
- **ver3.12** (2007/06/22) Changed the home page address.
- **ver3.11** (2007/06/21) Fixed a problem in the atom color settings of the initially distributed file.
- **ver3.10** (2007/06/20) Fixed drag and drop, which did not work properly; minor bug fixes.
- **ver3.09** (2007/06/19) Data in CIF and AMC formats can now be imported from the File menu.
- **ver3.08** (2007/06/15) Added keyboard shortcuts. They are listed at the bottom of the main window.
- **ver3.07** (2007/06/10) Fixed a bug where the multiplicity was calculated wrongly for the Laue group m3.
- **ver3.06** (2007/06/06) Profile data and crystal list data can now be received by drag and drop.
- **ver3.05** (2007/06/06) Changed and expanded the initial crystal list; changed the design of the EOS window.
- **ver3.04** (2007/06/04) Fixed a display bug with multiple profiles.
- **ver3.03** (2007/06/03) Fixed a bug where diffraction lines disappeared.
- **ver3.02** (2007/05/25) Changed the appearance of FormCrystal.
- **ver3.02** (2007/04/09) Fixed bugs in and improved the behavior of the horizontal axis (HorizontalAxis).
- **ver3.01** (2007/03/19) Fixed a bug in the fitting of lattice constants for the tetragonal system.
- **ver3.00** (2007/02/28) Intensities of planes that are not equivalent but have the same d-spacing are now calculated correctly.
- **ver2.99** (2007/02/16) Calculations related to symmetry and crystal structure are slightly faster.
- **ver2.98** (2007/02/07) Fixed a bug where the function below (ver2.97) did not work properly.
- **ver2.97** (2007/02/06) The window size and position, and parameters such as wavelength and camera length, are now restored from the previous session.
- **ver2.96** (2007/02/05) Fixed a bug where Crystal Data could not be read correctly. Faster start-up.
- **ver2.95** (2007/02/03) Reissued the program's signature because it had expired.
- **ver2.94** (2007/01/22) Separated the Database function and released it as a separate program (CSManager).
- **ver2.93** (2007/01/17) The horizontal axis can now show d-spacing and length as well as 2θ.
- **ver2.92** (2007/01/15) The intensity of a profile can now be normalized.

### 2006

- **ver2.91** (2006/12/14) The controls of the main window are now placed in split containers.
- **ver2.90** (2006/12/09) Introduced Split Pseudo Voigt as a fitting function.
- **ver2.82** (2006/11/28) Changed the mouse cursor; the view can now be moved by dragging with the middle button.
- **ver2.81** (2006/11/27) When 'Confirm' is pressed in FittingParameter, data that can be pasted into Excel are now copied to the clipboard.
- **ver2.80** (2006/11/26) Expanded EOS: NaCl\_B1 (Brown 99), Au (Tsuchiya 03), etc. Start-up has become slow...
- **ver2.71** (2006/11/23) Improved the convergence of fitting. It is slightly slower.
- **ver2.70** (2006/11/19) Introduced PearsonIV (symmetric/asymmetric) as a fitting function. The math was hard...
- **ver2.64** (2006/11/14) FittingParameter now shows the FWHM and other values.
- **ver2.63** (2006/11/12) Peak separation mode can now separate peaks between crystals.
- **ver2.62** (2006/11/05) Improved PseudoVoigt fitting. The convergence is much better.
- **ver2.61** (2006/11/03) FittingParameter can now calculate the errors of lattice constants.
- **ver2.60** (2006/11/02) Updated the database functions; added a peak-separation fitting function (it is slow!).
- **ver2.57** (2006/11/01) More bug fixes around FittingParameter. I don't really understand it...
- **ver2.56** (2006/10/31) Improved and fixed bugs around FittingParameter. Is it fixed now!?
- **ver2.55** (2006/10/12) Fixed bugs around CrystalParameter and ProfileSetting.
- **ver2.54** (2006/09/11) Fixed the display, where intensity and d-value were swapped.
- **ver2.53** (2006/09/08) Fixed a bug where a profile could not be deleted.
- **ver2.52** (2006/07/13) Fixed parts around CrystalParameter.
- **ver2.51** (2006/06/04) Improved the automatic subtraction of the background.
- **ver2.50** (2006/05/12) Changed the GUI (a bit cleaner, I hope?); added automatic subtraction of the background.
- **ver2.41** (2006/04/24) Improvements around fitting; improved the display of SimpleSearch.
- **ver2.40** (2006/04/10) Added a function to obtain the volume ratios of crystals from intensity ratios (no absorption correction yet).
- **ver2.30** (2006/04/08) Faster PseudoVoigt fitting.
- **ver2.20** (2006/04/??) Many bug fixes; added automatic recognition of pattern files.
- **ver2.10** (2006/04/??) Added automatic updates through ClickOnce; added a database function (tentative).
- **ver2.00** (2006/01/01) Added Multi Pattern Mode; added cooperation with IPAnalyzer.

### 2005

- **ver1.20** (2005/07/??) Added the calculation of diffraction intensities.
- **ver1.00** (2005/06/??) Made a first version that works.
