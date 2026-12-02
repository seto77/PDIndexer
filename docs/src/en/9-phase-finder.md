<!-- 261201Cl added -->
# Phase Finder

![Phase Finder](../assets/cap-en-manual/FormPhaseFinder.png)

`Phase Finder` searches the database (AMCSD, and optionally COD) for crystals that account for the peaks of a profile, and lists them from the most likely one. When you select a candidate, its diffraction lines are overlaid on the profile, so that you can check it before adding it to the crystal list.

Open it with the `Phase Finder (K)` button on the toolbar of the main window, or with `Ctrl+Shift+K`.

!!! note "Horizontal axis"
    The search uses d-spacings, so the radiation source and the wavelength (the take-off angle for EDX, the flight path for TOF, etc.) must be set correctly. Check them in [Profile parameter](4-profile-parameter.md).

## Basic procedure

1. Select a profile in the main window.
2. Press `Search`. The peaks are detected automatically (red circles) and the candidates are listed. The first time, preparing the database takes a while.
3. Select a candidate to show its diffraction lines on the profile.
4. Press `▸` at the left of a name to open the entries of the phase (different authors, temperatures, pressures and compositions). Select an entry to show the lines for its lattice constants.
5. Press `Add to crystal list` to add the selected candidate to the crystal list. The list is not changed until you press it.

## Peaks to search with

| Setting | Description |
| --- | --- |
| `Automatic` | Detects peaks automatically, strongest first. The number depends on `Sensitivity` (up to 8, 14 and 24 for low, medium and high). |
| `Manual` | Press `Pick on profile` and pick peaks on the profile. Even a single peak can be used. |
| `Copy automatic peaks` | Copies the automatically detected peaks to the manual selection, so that you can edit them before searching. |
| `Exclude peaks of the checked crystals (N)` | Does not use the peaks explained by the crystals checked in the crystal list ([Finding the next phase](#next)). It is shown only when a crystal with atoms is checked. |

In the manual selection, use the following operations. Press `Esc` to finish.

| Operation | Function |
| --- | --- |
| `Ctrl`+click or double-click | Add a peak (it snaps to the nearby top, except while `Alt` is pressed) |
| Click | Select a peak |
| `Ctrl`+right-click | Delete a peak |

After the first search, the result is updated automatically every time you pick a peak.

## Elements

`Elements...` opens the periodic table. Choose the elements that must be included (blue) and those that must not (red), and press `OK`. When the elements of the sample are known, specifying them reduces the candidates considerably. To allow only, e.g., Si and O, set all the elements to red and then set Si and O back to yellow.

## Options

| Option | Description |
| --- | --- |
| `d-spacing tolerance` | An observed d-spacing matches one in the database when their relative difference is within this tolerance. The default is 0.5 %. |
| `Lattice scaling` | For samples whose lattice is contracted or expanded (high pressure, high temperature, etc.), all the d-spacings of a candidate are scaled by the same ratio. A larger range also increases accidental matches. |
| `Sensitivity` | A higher sensitivity detects weaker peaks. |
| `Compare the lines of candidates with the profile` | Uses the intensities as well as the positions of the lines to rank the candidates (only for profiles measured in 2θ with monochromatic X-rays). Turn it off when the intensities are not reliable, e.g. with strong preferred orientation. |
| `Search again whenever something changes` | After the first search, searches again automatically whenever the peaks, elements, etc. are changed. |
| `Search COD, too` | Searches COD (about 500,000 entries) in addition to AMCSD. It is downloaded without asking when it is missing or not the latest, and loaded at the first use after each start. Both take a while (`Stop` does not stop the download). COD contains many compounds (including organic ones) that explain only some of the peaks and can rank high by chance, so specify the elements (e.g. exclude C). Loading COD takes about a minute and uses about 3 GB of memory. |

## Result table

| Column | Description |
| --- | --- |
| `Crystal` | Entries with the same name and space group are grouped into one phase. The number of entries is shown in parentheses. |
| `Matched` | Number of matched peaks / number of peaks used in the search. The peaks are compared with the 16 strongest lines of the candidate in the measured range. |
| `Agreement` | 0 to 100. How much of the heights of the peaks used in the search the phase covers, minus the expected lines that are missing in the profile. Lines hidden by other peaks are not penalized. |
| `Deviation` | RMS of the relative d-spacing differences of the matched peaks. |
| `Scaling` | Scaling of the candidate lattice to fit the observation (when `Lattice scaling` is used). |

Phases much less likely than the others, and the phases of the checked crystals (while their peaks are excluded), are normally hidden. Press `Show N more` to list them.

!!! warning "Meaning of the agreement"
    The agreement is neither a probability nor a phase fraction, and cannot be compared between profiles.

When a candidate is selected, the marks on the profile have the following meanings. When the candidates were not compared with the profile (the option is off, or EDX, TOF, neutrons, electrons, etc.), all the lines are drawn with an orange ◇, whether or not there is a peak.

| Mark | Meaning |
| --- | --- |
| Orange ◇ | There is a corresponding peak |
| Gray ◇ | Undecided (hidden by other peaks, or weak) |
| Red × | Lower than expected, or no peak |

## Finding the next phase {#next}

In a mixture, you can exclude the peaks of the phases already found and look for the next phase with the remaining peaks.

1. Press `Add to crystal list` for a candidate. `Exclude peaks of the checked crystals (N)` is turned on automatically (unless you have switched it yourself), and the marks of the peaks explained by the phase become hollow.
2. The candidates for the remaining peaks are listed. The excluded peaks are replaced with the next strongest ones.
3. Add the phase you have found, and repeat this until no unexplained peak remains.

The excluded peaks are those explained by the **checked crystals** of the crystal list. A material that is known from the beginning, such as a pressure standard, can be excluded by checking it in the crystal list. Uncheck a crystal to bring its peaks back. The better its lattice constants fit the profile, the more accurately its peaks are excluded.

!!! tip "When the second or later phase is not found"
    In samples with many overlapping lines (e.g. rocks), the second and later phases may not come to the top. Try specifying the elements, picking only the peaks that do not overlap with others, or raising `Sensitivity`.

## How the candidates are ranked

When `Compare the lines of candidates with the profile` is on, the candidates are sorted by the following score.

$$ \text{score} = \frac{K}{n} + 2A - 0.25\,\frac{\delta}{t} $$

Here \(n\) is the number of peaks used in the search, \(K\) the number of matched peaks, \(A\) the agreement (0 to 1), \(\delta\) the deviation and \(t\) the tolerance. For the agreement, the intensities of the candidate are multiplied by a common scale \(s\), which is chosen to maximize the following value.

$$ A = \max_s \frac{\sum_p \min(H_p,\; s\,C_p) - 2\sum_j \max(0,\; 0.7\,s\,I_j - h_j - 3\sigma_j)}{\sum_p H_p} $$

\(H_p\) and \(C_p\) are the observed and calculated heights of the peaks used in the search. While the peaks of the checked crystals are excluded, \(H_p\) is the height that remains after subtracting the contribution of those crystals (\(h_j\) is not changed). \(I_j\), \(h_j\) and \(\sigma_j\) are the calculated height of a line of the candidate, the observed height at its position, and the noise. The second term is the penalty for expected lines that are missing. Observed heights larger than the calculated ones, caused by the lines of other phases, are not penalized, so that it can be used for mixtures.

When the option is off, the candidates are sorted by the number of matched peaks, the deviation, and whether the matched lines are strong ones of the candidate. For EDX, TOF, neutrons and electrons, they are sorted only by the number of matched peaks and the deviation.

## Notes

- Only profiles measured in 2θ with monochromatic X-rays can be compared. For EDX, TOF, neutrons and electrons, only the positions are used, and they are compared with the 16 lines that are strong for X-rays.
- The database contains only lines with d > 0.8 Å. Peaks with smaller d-spacings cannot match any candidate; leave them out of the manual selection.
- Phases with the same structure and similar lattices (solid solutions, etc.) may be difficult to distinguish. Consider the lattice constants and the chemical composition, too.
- Phases that are not in the database cannot be found.
- The candidates are only candidates. Confirm them, e.g. by refining the lattice constants in [Fitting diffraction peaks](6-fitting-diffraction-peaks.md) or by a Rietveld analysis.
