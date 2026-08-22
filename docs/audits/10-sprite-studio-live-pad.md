# Audit 10: Sprite Studio and Live Pixel Pad

**Date:** 2026-08-15  
**Verdict:** Green

`SpriteStudioSession` owns target identity, complete frames, focused clip,
current frame, playback, and dirty state. The live pixel pad has an exact draft
baseline: edits preview immediately, Cancel restores it, and Apply creates one
Undoable command. The focused animation and inspected frame are separate views
of the same session rather than independent editors.

Foundation fixtures prove sequence/frame wrapping, dirty ownership, exact pixel
Cancel, Apply, Undo, and source rebinding. UI smoke proves the focused Sprite
Studio scene and Apply/Cancel/draft status controls mount under the Assets
workspace. Closing authority remains with the shell.

Green for clip and pixel work. Wider compiler admission remains Audit 09.
