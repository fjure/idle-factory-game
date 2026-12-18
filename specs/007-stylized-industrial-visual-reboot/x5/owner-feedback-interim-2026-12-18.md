# F007-X5 – Interim Owner Feedback (2026-12-18)

Source: owner, relayed verbatim by the session "F007-X2 Visual identity and living factory" after the interim review `x5/review-zwischenstand/`. Binding alongside `brief-x5-integrated-production-experience.md` and `brief-x5-performance-addendum.md`. Owner instruction on sequencing: "Parallel" (independent work continues alongside the T700 regression and the device measurements).

---
F007-X5 – Interim Owner Feedback
The current X5 interim exploration is approved as a conceptual foundation. The existing X5 implementation brief and Performance Addendum remain fully applicable.

UI/UX decision
Develop a refined hybrid of Variant A (Armatur) and Variant C (Ton), provisionally named Industrial Craft.
Combine:
* A's distinctive industrial identity and warm material palette.
* C's modern typography, soft shapes, clear hierarchy and comfortable interactions.
* Restrained brass and copper accents.
* Dark framing with warm, readable information surfaces.
* Large, satisfying primary actions.
Avoid excessive gold borders, glossy gradients, heavy wood textures, outdated mobile-game aesthetics, generic casual-game styling and the angular dashboard appearance of Variant B.
The interface must remain compatible with all technological prestige eras.
Do not simply combine A's existing layout with C's purchase button. Develop a coherent visual language.
Address the following findings:
* X5-01: Restore the previously required ×25 purchase option.
* X5-02: Reduce permanent HUD screen consumption.
* X5-03: Provide clear access to the global inventory.
* X5-04: Distinguish estimated production value from actual realized cash income according to the existing economic semantics.
* X5-05: Ensure the UI identity remains appropriate across all technological eras.
* X5-06: Improve information accessibility at 200% text size and reduce unnecessary scrolling.
* X5-07: Evaluate research dependency visualization if required by the actual research structure.
* X5-08: Demonstrate complete interactive player flows rather than static screen representations.
Preserve all previous accessibility and interaction requirements.

Camera decision
Proceed with Variant C: close production-focused framing with an optional factory overview.
Prioritize machine readability and animation visibility.
Provide pinch zoom, pan, accessible alternative controls, selection-aware framing and restoration of the previous view after closing contextual controls.
Preserve the player's camera preference across application restarts where the current factory structure permits it.
Avoid unsolicited camera movements.
Validate the complete twelve-machine factory, including maximum-size machine variants and the final UI.
The game remains strictly portrait-only.

Animation decision
Approve the proposed purposeful production cycles as a conceptual foundation.
Select the balanced animation intensity, but allow individual machine families to express different mechanical characteristics.
Production activity should communicate weight, force, precision, heat and material transformation.
Allow three bounded visual throughput levels. Do not rely exclusively on animation speed to communicate increasing production power.
Use representative material quantities, additional mechanical activity and more sophisticated production sequences where appropriate.
Develop era-specific mechanical and technological animation characteristics.
Ensure visualized production processes remain consistent with actual recipes, simulation states and global inventory semantics.
Do not consider storyboards sufficient implementation evidence.

Performance and integration
Continue the prepared rendering-cost isolation benchmark and sustained device measurements.
Do not relax the existing performance budgets.
Investigate the animation CPU measurements independently. Do not assume the measured p99 overhead is profiling noise without evidence.
Proceed with the independent T700 integration after the complete regression run.
Preserve the successful technical foundations of X3.1 and X4 without blindly promoting DevTools code into production.
The mandatory scalability gate remains in effect.
Independent UI, camera, animation and architecture work may continue in parallel.

Next review
The next owner review should include:
* Refined Industrial Craft interface.
* Interactive representative player flows.
* Actual X4-quality Unity production animations.
* Adaptive portrait camera evidence.
* X4 rendering-cost isolation results.
* Dense-factory scalability results.
* Updated requirement and finding traceability.
Do not restart the complete design exploration.
Continue improving the strongest existing directions and demonstrate their quality together in the integrated Unity experience.
---

Process note (owner, 2026-12-18): before the first Pixel adb command of a measurement series, the parent tells the starting session and waits for the owner's OK.
