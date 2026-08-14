# Mattz Art FREE Cat — admitted DACK subset

- Creator: Mattz Art
- Source: <https://xzany.itch.io/cat-2d-pixel-art>
- Original archive: `FREE_Cat 2D Pixel Art.zip`
- DACK actor ID: `mattz-cat-free`
- DACK category: `Ambient / Desk Pets`
- Intended role: built-in Ambient actor and Laser Pointer Chase/pounce seed
- Credit: `Cat art by Mattz Art — https://xzany.itch.io/cat-2d-pixel-art`

## Distribution boundary

These files are admitted only as a functional part of DACK/DACK Player and
compiled playable projects. They are not a creator-facing asset pack. DACK must
not expose source frames, offer loose/derived art export, or place this directory
inside an editable asset bundle. Ordinary levels should store the built-in actor
ID rather than copy the pixels.

The bundled copy is previewable as a working actor. Sprite Studio may edit DACK
animation metadata—labels, endpoints, exact frame sequences, timing/loop flags,
and timeline events—because the license permits modification and this does not
emit the artwork. Pixel editing, Save Sprite, loose-frame extraction, atlas
export, and other reusable-art output remain disabled. Gameplay properties and
actor-instance settings are editable.

## Imported files

All runtime files are byte-identical renames of the source PNG strips.

| Runtime file | Original file | Frames | SHA-256 |
| --- | --- | ---: | --- |
| `idle.png` | `IDLE.png` | 8 | `770E87328D8CA77F733FB31866D94FAF02E2CD976499764E1A13F7ECA16EF01B` |
| `walk.png` | `WALK.png` | 12 | `0E107FD77CCA3420130314D197D0F31BB7A1C29A5104F0477F780E2A3F7F43F7` |
| `run.png` | `RUN.png` | 8 | `9FA7112DAEA54DE664F8DA0E59A0D7F3D44EF2FFF15537CAAF61C02FF98929C8` |
| `attack-1.png` | `ATTACK 1.png` | 8 | `679FA027E97BB462C81CEEE46224FFC210C47BE303E60DB3CA0ACD5B0C51599F` |
| `hurt.png` | `HURT.png` | 4 | `9625D845AEFFED700F1642AECBE2F039522CF48E85BADF644D24DA6DF218B246` |
| `jump.png` | `JUMP.png` | 3 | `B0E8A68BE4E3341E6A93C2DAC3ECB0171DADBF94566215339B0BD616384934B1` |
| `running-jump.png` | `RUNNING JUMP.png` | 3 | `7A8EAC170DD3F56DA3DB715BF51815B7CA65258F4F4401BD5D7F9624AFDDD743` |

The source uses 80×64 frame canvases around approximately 32×32 art. DACK
renders a stable shared 64×40 crop at source offset `(4,12)`, preserving feet,
tail reach, attack reach, and pounce motion without per-frame trimming.
