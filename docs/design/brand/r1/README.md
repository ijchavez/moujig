# MouJig — Brand Kit R1

**Status:** `APPROVED_BY_OWNER_BRAND_R1` — December 1, 2026.

The owner approved preserving the complete R1 brand kit in the repository. The original candidate archive is retained byte for byte, including its original status labels and provenance. Approval covers the brand direction and asset collection; Windows rendering and production integration remain subject to their milestone checks.

## Original delivery

- [MouJig_Brand_Kit_R1_candidate.zip](MouJig_Brand_Kit_R1_candidate.zip)
- SHA-256: `6d27416c68899db0e40fcd99de21e6d9d5cf1ad06ea4a5e6c54dfabf45ac278f`
- Git blob SHA-1: `4796cbd2b5298d16a29d2023b6a78569c75ba9df`
- Size: 718,118 bytes; 126 files under `moujig-brand-r1/`.
- Contents: 20 SVG masters, 13 multi-resolution ICOs, 87 individual icon PNG frames, screenshot, HTML catalog and static landing page, generation script, README and SHA-256 manifest.
- The archive and all 125 manifest entries were checked before publication. The stored Git blob matches the source file exactly.

## Review and integration

Extract the archive to a temporary directory, verify the SHA-256 manifest, then open `brand-preview.html` and `website/index.html` locally. Retain the SVG sources and generation script when selecting runtime assets. Obsidian is the recommended app-icon candidate. Validate tray icons at actual Windows sizes and backgrounds before embedding them in H02.2/H02.4.

The landing page is a development preview, not a live deployment or approved release. No product download is advertised. Its screenshot comes from the owner-provided December 1 desktop preview. Do not deploy the website or change repository Pages settings in this delivery.

Source: owner-approved R1 design in [PR #5](https://github.com/ijchavez/moujig/pull/5), originally reviewed at commit [d40b267](https://github.com/ijchavez/moujig/commit/d40b2675c2f71ce2a3e02a84a2c13c04374fa336).

This delivery does not modify production code, dependencies, CI, release settings, or PR #5. Extract and select the approved resources during the corresponding implementation milestone. No additional product libraries are required.
