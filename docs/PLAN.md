# DM-VR Implementation Roadmap

## Goal

Build a classic fantasy dungeon demo in which the VR player fights toward a prize while the PC player spends limited resources to place defenses in real time. Both players use the existing same-PC setup. The first priority is a complete playable match; additional rooms and defenses make it a richer course demo.

## Implementation order

1. **Prove concurrent play.** Verify that both existing views and controls work simultaneously in a build: the VR player can move through the dungeon while the PC player can navigate and select locations. Establish a simple way to start and restart a shared match.
2. **Complete the basic match loop.** Add VR player health, a prize or exit, win and loss conditions, and clear feedback for both players. Use temporary hazards if needed so a match can already be played from start to finish.
3. **Build one complete combat encounter.** Give the VR player one melee weapon and create one monster that can detect, approach, and damage them. Add weapon-hit detection, monster health, and clear hit and defeat feedback.
4. **Add the PC player's core interaction.** Let the PC player spend a limited resource budget to place the monster and one trap during the run. Show available resources, valid placement locations, and enough feedback for the PC player to understand the result.
5. **Playtest the complete loop.** Test the two roles together and tune health, damage, placement limits, resource availability, and dungeon length. Address problems that make either role confusing, powerless, or overwhelming before expanding content.
6. **Expand the course demo.** Add several dungeon rooms and a small variety of monsters and traps using the proven systems. Introduce them progressively so the PC player has meaningful choices and the VR player encounters different challenges.
7. **Polish and presentation.** Improve dungeon visuals, sound cues, animations, UI, and onboarding. Finish with a reliable start-to-finish demo, including restart and a visible result for both players.

## Checks at each milestone

- Test on the actual PC and headset together, especially after changes to input, views, combat, or performance.
- Confirm that both players see the consequences of placement, damage, victory, and defeat.
- Run repeated matches to check restart behavior, resource limits, and whether either player can prevent the match from ending.
- Preserve a working build after each complete milestone so the project remains demoable.

## Assumptions and fallback

- The desktop player places defenses **during** the VR player's run using limited resources; the exact budget and replenishment rules can be tuned during playtesting.
- The initial combat system uses one melee weapon. Multiple rooms and defense types follow only after the complete loop works.
- If scope becomes tight, keep the playable match and reduce the number of rooms, monster types, traps, and visual details first.

Based on [the project pitch](COMP590%20Project%20Pitch.pdf).
