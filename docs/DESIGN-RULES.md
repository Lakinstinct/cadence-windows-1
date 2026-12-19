# Cadence for Windows: design rules for Tempo, motion and effects

**Status:** binding on every phase from here on. Anything that draws Tempo, animates a control or paints a surface follows this file, and a change to a value in here is a token change, not a view change.

**Where each value comes from, in this order:**

1. The port's own token dictionaries in `src/Cadence.App/Tokens/`: `Motion.xaml`, `Marks.xaml`, `Symbols.xaml`, `Colors.xaml`, `Colors.Light.xaml`, `Spacing.xaml`, `Typography.xaml`, `TokenSheet.xaml`. Every number below is quoted from one of those files.
2. The macOS source, read in the plan chat and recorded there: `CadenceMotion.swift`, `CadenceMarkTokens.swift`, `CadenceColor.swift`, `CadenceSpace.swift`, `TempoView.swift`, `TempoSpec.swift`, `TempoPose.swift`, `TempoProps.swift`, and the SPEC sections those files cite. Where a token file gives the value and the Swift file gives its purpose, both are quoted, because the XAML dictionaries carry values only.
3. Nothing else. Where neither settles a point it is written **TO CONFIRM** and listed in section 6 with the question stated. No value in this file was invented, and no gap was smoothed over.

A rule of the source that governs everything below, from `CadenceMotion.swift` line 1:

```
// Motion tokens (docs/SPEC.md sections 4.1 and 5.7). Motion confirms and then stops; Reduce Motion removes every
// animation and keeps the end states.
```

---

## 1. Tempo, the mascot

### 1.1 Who Tempo is

Tempo is the character in Cadence. The macOS source names it in the first line of `TempoView.swift`:

> `// Tempo, the character (docs/SPEC.md sections 5.3 and 5.7).`

It is not decoration bolted onto a screen: it is the app's face. `TempoView.swift` also defines `TempoAppIcon` as

> `/// The app's face, for notifications and the capture bar: Tempo's "icon" pose on a soft tile.`

So Tempo appears in the app's own surfaces (section 1.6), as the app icon, and as the icon on notifications and the capture bar.

Tempo is composed from the day, never looked up (`TempoSpec.swift`, first line):

```
// Tempo is composed from the day, never looked up (docs/SPEC.md section 5.3). A state picks a pose, then the day's
// own numbers adapt it: the water is plan progress, the walking poses keep the pace of the count against usual by now,
// and the time of day changes what Tempo does. This mirrors the approved prototype's `tempoFor`.
```

### 1.2 The drawing box, the overflow margin and sizing

The drawing's box is fixed, and everything else is a multiple of it.

| What | Value | Source |
|---|---|---|
| The drawing box | `100` wide by `124` tall | `TempoView.swift`: `/// The height for a given width: the drawing's box is 100 by 124.` (`CadenceTempoTokens.viewBox`) |
| Height for a given width | `width * 124 / 100`, i.e. 1.24 × the width | `TempoView.swift`: "Tempo drawn `size` points wide; it is 1.24 times as tall." |
| Overflow margin, every side | `width * CadenceTempoTokens.overflow / CadenceTempoTokens.viewBox.width` | `TempoView.swift`, `TempoCanvas`. **The `overflow` value is TO CONFIRM** (section 6, item 1). |

The overflow margin is not slack, it is part of the drawing:

```
/// One frame of Tempo. With no elapsed time it is the held pose. Like the prototype's SVG, it draws past its box
/// (a wrench, a plug, a body lying down), so the canvas reaches beyond the frame by an overflow margin on every side.
```

**Rule:** a Tempo surface must clip nothing. Size the host for the drawing box plus the overflow margin on all four sides, and let the pose draw into it.

Sizes in use:

| Size | Value | Source |
|---|---|---|
| Panel Tempo | `44` | `Spacing.xaml`: `<sys:Double x:Key="SizePanelTempo">44</sys:Double>`; macOS `CadenceSize.panelTempo = 44` |
| Insights chapter Tempo | `InsightsMetrics.tempo` | `InsightsView.swift` usage; **the number is TO CONFIRM** (section 6, item 2) |
| Settings about-header Tempo | `SettingsMetrics.tempo` | `SettingsView.swift` usage; **the number is TO CONFIRM** (section 6, item 2) |
| Inbox empty-state Tempo | `Metrics.tempo` | `InboxView.swift` usage; **the number is TO CONFIRM** (section 6, item 2) |

**Known fault in the current port:** `src/Cadence.App/TempoView.xaml` sizes its placeholder with `{StaticResource SizeMark}`, which is `28`. Nothing in the macOS source sizes Tempo with a mark size: the mark itself is 18 points (`MarkSide`), the known Tempo size is 44 (`SizePanelTempo`), and the rest come from each view's own metrics. This must be corrected when `TempoView` is built for real.

The app-icon tile, from `TempoView.swift`:

```
TempoCanvas(spec: TempoSpec(pose: .icon), elapsed: nil)
    .frame(width: width, height: size)
    .frame(width: size, height: size)
    .background(LinearGradient(colors: [tile.top, tile.bottom], startPoint: Self.start, endPoint: Self.end))
    .clipShape(RoundedRectangle(cornerRadius: size * tile.cornerFraction, style: .circular))
```

with the gradient line running through the centre at `CadenceTempoTokens.Tile.angle`. `tile.top`, `tile.bottom`, `Tile.angle` and `Tile.cornerFraction` are **TO CONFIRM** (section 6, item 3). The `icon` pose itself is in the pose table: water level `0.55`, no gesture, "App icon: Tempo at rest".

### 1.3 How a pose is chosen: the composition rules

These are the rules, in the order the source applies them (`TempoSpec.compose`). The port must reproduce this order.

1. **A day state picks the base pose.** `TempoPose.name(for:)` maps each `DayStory.State` to one pose. The full mapping is in the table in section 1.4 under "state".
2. **The hour changes two of them.** `if state == .morning, hour >= CadenceTempoTokens.ponderHour { name = .ponder }` and `if state == .fewerThanUsual, hour >= CadenceTempoTokens.lanternHour { name = .lantern }`. `ponderHour` and `lanternHour` are **TO CONFIRM** (section 6, item 4).
3. **A finished plan wins, except where the day keeps its own pose.** `if input.planned > 0, input.resolved >= input.planned, input.sealedAt == nil, !keepsItsPose(state) { name = .tada }`. The states that keep their pose are exactly: `.leave, .sick, .holiday, .weekend, .storeProblem, .planSettled, .sealed, .editedAfterWrapUp`.
4. **The water is plan progress.** `spec.level = min(1, Double(max(0, input.resolved)) / Double(input.planned))`. A sealed day is `1`. On first sync it is `imported.done / imported.total`, or `0` when the total is `0`. With no plan at all it is the pose's own level.
5. **Only four poses walk to the count's pace:** `static let walkers: Set<TempoPose.Name> = [.walk, .brisk, .mug, .lantern]`.

   The pace rule, quoted from the source comment, because it is the whole intent:

   > `// Pace follows the count against your usual range: never a reward, only a tempo.`

   ```
   over  > 0  →  period = max(briskFloor, briskBase - over * briskStep),  surface = .choppy, bubbles = min(bubbleCap, over)
   under > 0  →  period = min(slowCeiling, slowBase + under * slowStep),  surface = .calm,   bubbles = 0
   neither    →  period = rhythmBase + (hour - rhythmNoon) * rhythmStep,  surface = .wave,   bubbles = 0
   ```
   and `if name == .walk, over > 0 { spec.name = .brisk }`, `if name == .brisk, over <= 0 { spec.name = .walk }`. Every one of those constants (`briskFloor`, `briskBase`, `briskStep`, `slowCeiling`, `slowBase`, `slowStep`, `rhythmBase`, `rhythmNoon`, `rhythmStep`, `bubbleCap`) lives in `CadenceTempoTokens.Pace`, which is **TO CONFIRM** (section 6, item 5).

6. **Nothing else changes Tempo.** No random pose, no pose by click, no pose by streak length. If a state is not in the mapping, it does not get a Tempo pose.

### 1.4 The poses

49 poses in four moments, in the prototype's order (`TempoPose.all`). The columns are the pose's own fields: `period` is milliseconds per beat (`nil` means the pose has no period of its own and takes `CadenceTempoTokens.Motion.defaultPeriod`), `level` is the water when the day has no plan of its own, `gesture` is the one gesture it plays, and `props` names where the held, worn and front props sit (`hl` left hand, `hr` right hand, `head` on the head, `front` in front of the glass).

**Day states (25)**: the pose a `DayStory.State` picks.

| Pose | State it serves | Period ms | Water | Gesture | Surface | Badge | Legs | Eyes | Mouth | Props | Tilt | Note |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `hello` | firstRun | 520 | 0 | right: 16 |   |   | stand | happy | grin |   | 0 | First run: waves hello |
| `sync` | firstSync | 1100 | 0.3 | body: .breathe | dotted |   | sit | open | o | front:hourglass | 0 | First sync: waits with an hourglass |
| `learn` | learning | 1200 | 0.3 | body: .rock |   | question | stand | wide | o | hr:magnifier | -5 | Still learning: peers closer |
| `stretch` | morning | 1000 | 0 | left: 6, right: 6, body: .breathe |   | sun | tiptoe | closed | yawn |   | 0 | Morning: stretches and yawns |
| `ponder` | morning after `ponderHour` | 1300 | 0 | body: .rock |   | sun | stand | aside | smile |   | 4 | Late morning: wonders what is first |
| `clipboard` | planned | 700 | 0 | right: 6 | calm |   | stand | open | smile | hl:clipboard | 3 | Planned: points at the list |
| `walk` | inRhythm | 650 | 0.55 | left: 18, right: -18, feet: true |   |   | stride | open | smile |   | 0 | In rhythm: walks on the beat |
| `brisk` | moreThanUsual | 420 | 0.7 | left: 24, right: -24, feet: true | choppy |   | stride | happy | smile |   | 0 | More than usual: a brisk walk |
| `mug` | fewerThanUsual | 1300 | 0.4 | left: 10, feet: true | calm |   | stride | calm | smile | hr:mug | 0 | Fewer than usual: strolls with a mug |
| `lantern` | fewerThanUsual after `lanternHour` | 1400 | 0.4 | left: 6, feet: true | calm |   | stride | calm | smile | hl:lantern | 0 | Quiet evening: a lantern |
| `tada` | planSettled | 560 | 1 | body: .hop |   |   | hop | happy | grin |   | 0 | Plan settled: ta-da |
| `bell` | wrapUpDue | 300 | 0.6 | right: 14 |   |   | stand | open | o | hr:bell | 0 | Wrap-up due: rings a bell |
| `sleep` | sealed | 1600 | 1 | body: .breathe | still | z | lie | closed | rest |   | 0 | Sealed: lies down and sleeps |
| `peek` | editedAfterWrapUp | 900 | 1 | right: 8 | still |   | lie | one | smile | hr:note | 0 | Late addition: one eye, one note |
| `lookback` | yesterdayOpen | 1100 | 0 | left: 6 |   |   | stand | aside | o | hl:page | -9 | Yesterday open: looks back at it |
| `headset` | onCall | 600 | 0.5 | left: 10, body: .rock |   |   | tiptoe | open | o | head:headset | 0 | On call: hand to the earpiece |
| `lounge` | leave | 1500 | 0 | body: .rock |   |   | sit | shades | grin | hr:drink | -6 | On leave: feet up |
| `sick` | sick | 1700 | 0 | body: .breathe |   |   | sit | droopy | rest | head:thermometer,front:scarf | 0 | Off sick: wrapped up warm |
| `party` | holiday | 480 | 0 | body: .hop |   | confetti | hop | happy | grin | head:hat | 0 | Holiday: party hat |
| `read` | weekend | 1500 | 0 | body: .breathe |   |   | sit | down | smile | front:book | 0 | Weekend: reads a book |
| `meditate` | paused | 1800 | 0.5 | body: .breathe | still | pause | cross | closed | rest |   | 0 | Paused: sits still and breathes |
| `lookout` | sourceBehind | 1000 | 0.5 | body: .rock |   |   | tiptoe | aside | o |   | 6 | Source behind: looks into the distance |
| `shrug` | nothingLogged | 1200 | 0 | left: 6, right: 6 |   |   | stand | down | rest |   | 0 | Nothing logged: a gentle shrug |
| `scratch` | closedUnsealed | 500 | 0 | right: 6 |   |   | stand | calm | o |   | 7 | Closed unsealed: scratches its head |
| `worried` | storeProblem |   | 0 |   | still | bang | tiptoe | worried | worry |   | 0 | A problem: honest about it |

**First run (6)**: `public static let onboarding: [Name] = [.welcome, .lock, .plug, .laptop, .carry, .raise]`, in that order, one per step.

| Pose | Period ms | Water | Gesture | Badge | Legs | Eyes | Mouth | Props | Tilt | Note |
|---|---|---|---|---|---|---|---|---|---|---|
| `welcome` | 800 | 0.2 | left: 8, right: 8 |   | stand | happy | grin |   | 0 | Welcome: arms open |
| `lock` |   | 0.2 |   |   | stand | open | smile | front:lock | 0 | Your data: keeps it locked here |
| `plug` | 900 | 0.2 | right: 6 |   | stride | open | smile | hr:plug | 0 | GitHub: plugs in |
| `laptop` |   | 0.2 |   |   | sit | down | smile | front:laptop | 0 | Claude Code: at the keyboard |
| `carry` | 900 | 0.2 | feet: true |   | stride | open | o | front:box | 0 | History: carries October in |
| `raise` |   | 0.2 |   |   | stand | open | smile |   | 0 | Permissions: asks politely |

**Recaps (12)**: one per recap chapter.

| Pose | Period ms | Water | Gesture | Badge | Legs | Eyes | Mouth | Props | Tilt | Note |
|---|---|---|---|---|---|---|---|---|---|---|
| `reviewer` |   | 0.5 |   |   | stand | open | smile | hl:paper,head:glasses | 0 | Reviews: reads closely |
| `tick` |   | 0.78 |   |   | stand | down | smile | hl:clipboard,hr:pencil | 0 | Plan: ticks the list |
| `parcel` |   | 0.6 |   |   | stride | happy | smile | front:parcel | 0 | Delivered: carries the parcel |
| `friend` | 600 | 0.6 | left: 14, right: -14 | heart | stand | happy | grin |   | 0 | People: waves to a friend |
| `chat` | 700 | 0.6 | right: 8 | bubble | stand | open | o |   | 0 | With AI: talks it through |
| `scroll` |   | 0.84 |   |   | stand | wide | o | hl:scroll | 0 | Month of plans: a long list |
| `stack` |   | 0.7 |   |   | tiptoe | open | o | front:stack | 0 | Merged: a stack of parcels |
| `calendar` |   | 0.9 |   |   | stand | happy | smile | front:calendar | 0 | Consistency: points at the calendar |
| `metronome` | 700 | 0.84 | body: .rock |   | stand | calm | smile | front:metronome | 0 | Steady: keeps time |
| `stamp` |   | 0.7 |   |   | stand | open | smile | hr:stamp,front:seal | 0 | Proof: stamps it |
| `twoMugs` |   | 0.5 |   |   | stand | happy | smile | hl:mug,hr:mug2 | 0 | Since your 1:1: two cups |
| `cards` |   | 0.5 |   |   | stand | open | smile | hr:cards | -4 | Reprioritised: reorders the cards |

**Other moments (6)**: sealing, empty states, settings, the icon.

| Pose | Period ms | Water | Gesture | Surface | Badge | Legs | Eyes | Mouth | Props | Tilt | Note |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `blanket` | 1600 | 1 | body: .breathe | still |   | sit | closed | smile | front:blanket | 0 | Sealing: tucks in |
| `broom` | 600 | 0.3 | left: 8, right: 8 |   |   | stride | happy | smile | front:broom | 0 | Inbox empty: sweeps up |
| `chart` |   | 0.25 |   |   |   | stand | wide | smile | hl:chart | 0 | Too little data: plots the first dots |
| `wrench` | 500 | 0.5 | right: 10 |   |   | stand | open | smile | hr:wrench | 0 | Settings: tinkers |
| `icon` |   | 0.55 |   |   |   | stand | open | smile |   | 0 | App icon: Tempo at rest |
| `conduct` | 650 | 0.55 | left: -6, right: 18 |   |   | tiptoe | happy | smile | hr:baton | 0 | Cadence: keeps the beat |

**The state-to-pose map, complete** (`TempoPose.name(for:)`): `.firstRun → hello`, `.firstSync → sync`, `.learning → learn`, `.morning → stretch`, `.planned → clipboard`, `.inRhythm → walk`, `.moreThanUsual → brisk`, `.fewerThanUsual → mug`, `.planSettled → tada`, `.wrapUpDue → bell`, `.sealed → sleep`, `.editedAfterWrapUp → peek`, `.yesterdayOpen → lookback`, `.onCall → headset`, `.leave → lounge`, `.sick → sick`, `.holiday → party`, `.weekend → read`, `.paused → meditate`, `.sourceBehind → lookout`, `.nothingLogged → shrug`, `.closedUnsealed → scratch`, `.storeProblem → worried`.

### 1.5 The parts of a pose, and the vocabulary you may use

A pose is data, and only these fields exist (`TempoPose`). Adding a field or a value is a change to this file, not a view decision.

- **Arms**: `Arm(shoulder, elbow, front:)`: "the shoulder angle in degrees from straight down, outward positive, then the elbow's bend from there. A front arm is drawn over the glass."
- **Props**: 35 of them in three layers: in a hand (`bell, clipboard, mug, mug2, magnifier, hourglass, page, note, drink, lantern, plug, paper, pencil, scroll, stamp, cards, wrench, chart, baton`), on the glass (`headset, thermometer, hat, glasses`), in front of the glass (`book, scarf, lock, laptop, box, parcel, stack, calendar, metronome, seal, blanket, broom`).
- **Legs**: `stand, stride, tiptoe, hop, sit, cross, lie`.
- **Eyes**: `open, wide, aside, down, happy, calm, closed, droopy, one, worried, shades`.
- **Mouth**: `smile, grin, yawn, rest, o, worry`.
- **Badges**: `sun, question, z, confetti, pause, heart, bubble, bang`. Nine poses carry one, and no other pose may gain one without a line in this file.
- **Tilt**: "Degrees, turned around the feet." Eight poses tilt: `learn -5`, `ponder 4`, `clipboard 3`, `lookback -9`, `lounge -6`, `lookout 6`, `scratch 7`, `cards -4`.
- **Surface**: "The water's surface: a wave on the beat, choppy when brisk, calm when quiet, still at rest, dotted while filling." `wave, choppy, calm, still, dotted`.
- **Body move**: `breathe, rock, hop`, the third part of a gesture.

**How a prop is drawn** (`TempoProps.swift`, first line): "Flat colours, no outlines." That is the whole style rule for the character: flat fills, rounded stroke caps where a stroke is used, no gradients on props, no outlines, no shading. The prop palette (`CadenceTempoTokens.Prop`: wood, sun, board, clip, rule, blue, green, handle, lens, sandGlass, red, yellow, ice, juice, pink, lamp, metal, parchment, cardboard, cardboardShade, cardboardLight, tape, quilt, screen, coral) is **TO CONFIRM** (section 6, item 6).

### 1.6 When Tempo appears, and at what size

Every appearance in the macOS source, with the condition that guards it:

| Surface | Condition | Pose | Source |
|---|---|---|---|
| Today hero | `if input.showsTempo, width != .compact` | the composed day pose | `TodayHero.swift` |
| Today hero chart slot | `if stacked \|\| !showsTempo { words } else { words; TempoView(...) }` with `pose: .chart` | `chart` | `InsightsView.swift` |
| Inbox empty state | `if showsTempo && !discreet` | `broom` | `InboxView.swift` |
| Settings, about header | `if showsTempo` | `wrench` | `SettingsView.swift` |
| The panel | optional `tempo` view passed into `PanelContent`, at `SizePanelTempo` 44 | composed pose | `PanelView` / `Spacing.xaml` |
| App icon, notifications, capture bar | always | `icon` on the tile | `TempoAppIcon` in `TempoView.swift` |

`showsTempo` is a setting, and `discreet` suppresses it. **TO CONFIRM:** whether `showsTempo` and `discreet` exist in the port's config yet (section 6, item 7).

### 1.7 How Tempo must never be drawn or animated

These are the rules the source states, each with the line that states it.

1. **It plays one gesture, then holds still.** `// The gesture plays for 8 beats when the view appears or the` `// spec changes, the water sloshes with it and bubbles rise on lively days; then Tempo holds still.`
2. **An idle Tempo costs no CPU.** `// The held pose reads` `// no clock, so an idle Tempo costs no CPU.` There is no idle loop, no breathing by default, no blinking timer. A held pose is a still drawing.
3. **One gesture, never a sequence.** `/// The one gesture: arm swings in degrees, feet that step, and a body move.` A pose has at most one `Gesture`.
4. **A pose with no gesture never moves.** `public var moves: Bool { pose.gesture != nil }` and `playDuration` returns `0` when `moves` is false. Fifteen of the 49 poses are still images and must stay still.
5. **Reduce Motion shows the held pose with level water from the start.** `// Reduce Motion shows the held pose with level water from the start.`
6. **It draws past its box and is never clipped.** Section 1.2.
7. **It is decorative unless it is labelled.** "Tempo drawn `size` points wide ... Decorative unless given a label for VoiceOver." Unlabelled, it is `accessibilityHidden(true)`; labelled, it is one image element with that label, not a tree of shapes.
8. **Flat colours, no outlines** on every prop, and the character is drawn only from the 49 poses in section 1.4. No new pose, no new prop, no new badge, no facial expression outside the `Eyes` and `Mouth` enums.
9. **No emoji, and no custom icon except three things.** The SPEC's icon rule: "No custom icons except the menu-bar mark, Tempo and the app icon. No emoji anywhere." Tempo is one of the three permitted drawings, which is exactly why it may not become a font glyph, an emoji, a Lucide icon or an SVG lifted from elsewhere.
10. **It never celebrates the user's worth.** SPEC section 2, the delight principle: "No badges, no confetti, no guilt copy such as 'You missed'." See the conflict recorded in section 6, item 8: the `party` pose carries `badge: .confetti`, so the two statements need one decision from the owner.

---

## 2. Motion

### 2.1 The rule that governs every animation

`CadenceMotion.swift` line 1, again, because everything in this section follows from it:

```
// Motion tokens (docs/SPEC.md sections 4.1 and 5.7). Motion confirms and then stops; Reduce Motion removes every
// animation and keeps the end states.
```

Motion confirms a change that already happened. It does not attract attention, it does not loop, and it does not delay the user's next action.

### 2.2 The one ease curve

Every eased animation in the app uses this curve, and there is no second one. From `Motion.xaml`:

```xml
<!-- Ease curve: CubicBezier(0.22, 0.61, 0.36, 1) -->
<sys:Double x:Key="MotionEaseX1">0.22</sys:Double>
<sys:Double x:Key="MotionEaseY1">0.61</sys:Double>
<sys:Double x:Key="MotionEaseX2">0.36</sys:Double>
<sys:Double x:Key="MotionEaseY2">1</sys:Double>
```

macOS: `public static let ease = Curve(x1: 0.22, y1: 0.61, x2: 0.36, y2: 1)`.

For motion that must be drawn frame by frame rather than handed to an easing function, the source solves the bezier rather than approximating it (`CadenceMotion.easeProgress`): it solves the curve's x for `t` by 24 rounds of bisection, then reads y. A WPF port that samples per frame uses the same function, not a hand-tuned spline.

### 2.3 The eleven durations

Values from `Motion.xaml`; the "used for" column is the Swift token's own `usedFor` string, which the XAML does not carry. Every value is in seconds.

| Token | Key | Seconds | Curve | Used for |
|---|---|---|---|---|
| press | `MotionPressDuration` | `0.12` | ease | Press and hover |
| open | `MotionOpenDuration` | `0.18` | ease | Panel and sheet open |
| world | `MotionWorldDuration` | `0.45` | ease | Colour world change, menu-bar crossfade |
| tick | `MotionTickDuration` | `0.22` | spring | Task tick |
| entry | `MotionEntryDuration` | `0.42` | spring | New entry appears |
| sweep | `MotionSweepDuration` | `1.4` | ease | Sealing sweep |
| recap tile | `MotionRecapTileDuration` | `0.36` | spring | Recap tiles, staggered |
| mark rise | `MotionMarkRiseDuration` | `0.3` | ease | Menu-bar water after a tick |
| mark seal | `MotionMarkSealDuration` | `0.6` | ease | Menu-bar water closing into a disc |
| breath | `MotionBreathDuration` | `1.6` | ease | Menu-bar attention, then held |
| bubbles | `MotionBubblesDuration` | `1.6` | ease | Tempo bubbles, on lively days only |

`public static let all = [press, open, world, tick, entry, recapTile, markRise, markSeal, breath, bubbles]`. That is eleven tokens, and the list is the complete set. A twelfth duration is a change to this file.

### 2.4 Springs

Two numbers, from `Motion.xaml`:

```xml
<sys:Double x:Key="MotionSpringResponse">0.35</sys:Double>
<sys:Double x:Key="MotionSpringDamping">0.8</sys:Double>
```

macOS: `springResponse = 0.35`, `springDamping = 0.8`, and `spring = Animation.spring(response: springResponse, dampingFraction: springDamping)`.

Three tokens use it: `tick`, `entry` and `recap tile`. All three use the *same* spring; the token's own duration is the response, so a recap tile settles in `0.36` and a task tick in `0.22`, at damping `0.8` in both cases.

For frame-by-frame drawing the source gives the closed form, which is what the port must sample rather than hand-rolling a bouncy curve:

```
natural = 2π / springResponse
damped  = natural * √(1 − springDamping²)
decay   = e^(−springDamping · natural · elapsed)
progress = 1 − decay · (cos(damped · elapsed) + (springDamping · natural / damped) · sin(damped · elapsed))
```

`/// The spring at `elapsed` seconds, for motion drawn frame by frame. It passes 1 once and settles on it.` That sentence is the acceptance test: overshoot once, settle on 1, never oscillate visibly.

### 2.5 Counts

| What | Value | Source |
|---|---|---|
| Attention breaths at onset, then held | `3` | `Motion.xaml`: `<sys:Int32 x:Key="MotionBreaths">3</sys:Int32>`; `/// Attention breathes this many times at onset, then holds. It never loops.` |
| Tempo's gesture, in beats | `8` | `Motion.xaml`: `<sys:Int32 x:Key="MotionTempoBeats">8</sys:Int32>`; `/// Tempo plays its one gesture for this many beats when a surface opens or the state changes, then holds.` |

### 2.6 Reduce Motion

macOS removes the animation and keeps the end state:

```
public static func resolved(_ animation: Animation, reduceMotion: Bool) -> Animation? {
    reduceMotion ? nil : animation
}
```

and every animated view goes through one modifier that consults it (`cadenceAnimation(_:value:)`).

**TO CONFIRM** (section 6, item 9): Windows has its own "Animation effects" switch (`SystemParameters.ClientAreaAnimation`) and WPF exposes it, but the macOS source has no Windows-side instruction, and the port has no setting today. The decision needed is whether Reduce Motion follows the Windows system setting, an app setting of its own, or both, and until it is decided, no animation ships without a code path that can be switched off.

### 2.7 What may animate, and what may not

**May animate**, and only these:

- hover and press feedback, `press`, 0.12
- a panel or sheet opening, and a detail panel or story overlay appearing, `open`, 0.18
- a colour-world change and the menu-bar crossfade, `world`, 0.45
- a task tick, `tick`, 0.22 spring
- a new entry appearing, `entry`, 0.42 spring
- the sealing sweep, `sweep`, 1.4
- recap tiles, `recap tile`, 0.36 spring, staggered
- the mark's water rising after a tick, `mark rise`, 0.3
- the mark's water closing into a disc, `mark seal`, 0.6
- the mark's attention breath, `breath`, 1.6, three times, then held
- Tempo's bubbles, `bubbles`, 1.6, lively days only
- Tempo's one gesture, 8 beats at the pose's own period
- the water sloshing with that gesture

**May not animate:**

- content cards, charts, tables or text. The only thing that moves inside a card is a value that changed, and it changes through `tick` or `entry`, not a custom animation.
- anything on a loop. `/// Attention breathes this many times at onset, then holds. It never loops.` applies to every token here.
- anything on scroll, hover-tilt, parallax, or a pointer-following effect. None of the eleven tokens describes one.
- a screen transition that delays reading. `open` is 0.18s; a screen does not slide, zoom or cross-dissolve over anything longer.
- Tempo outside its gesture.
- confetti, particles or a celebration overlay. SPEC section 2: "No badges, no confetti, no guilt copy".

**Stagger**, where it is specified: recap tiles are "staggered" (`recap tile`, used for "Recap tiles, staggered"). The stagger step is **TO CONFIRM** (section 6, item 10); the source records the token's own 0.36 and the word "staggered", not the gap between tiles.

---

## 3. Effects

### 3.1 Depth comes from colour, not from shadow

`CadenceSpace.swift`:

> "Matte content card: `card` on `canvas`. Depth comes from colour, so there is no shadow and no border."

and, on the card itself:

> "A matte card: `card` on `canvas`, 24-point corners, 16-point padding, no shadow (section 6.1)."

There is exactly one shadow in the system, and it belongs to floating chrome (`CadenceColor.swift`):

```
public enum CadenceShadow {
    public struct Layer: Sendable {
        public let opacity: Double
        public let radius: CGFloat
        public let y: CGFloat
    }

    /// Floating chrome only; content has no shadows. CSS blur halves to a SwiftUI radius.
    public static let floating = Layer(opacity: 0.3, radius: 28, y: 18)
}
```

**Rule:** one shadow, `opacity 0.3`, `radius 28`, `y 18`, on floating chrome only: the panel, the capture bar, a dialog. Never on a card, a row, a chip, a table or text. Note the source's own conversion rule when the value crosses to another engine: "CSS blur halves to a SwiftUI radius", i.e. the 28 is a SwiftUI radius, and a blur value elsewhere is half of it.

**Gap in the port:** `src/Cadence.App/Tokens/` has no shadow resource at all. `Colors.xaml` carries no shadow token and `Spacing.xaml` no elevation. When the panel and the capture bar are built, this layer must be added as a token, with the three values above and nothing else.

### 3.2 The glass panel

The one translucent surface in the app is the panel, and its token says what it is for (`CadenceColor.swift`):

```
public static let panel = ColorToken(name: "panel", role: "Glass under Reduce Transparency", light: "#F4F4F6DE", dark: "#232327E0")
```

The port has both ends of it: `Colors.xaml` `ColorPanel` `#232327E0`, `Colors.Light.xaml` `ColorPanel` `#F4F4F6DE`. The `E0`/`DE` alpha is the point: under Reduce Transparency the glass becomes this solid-ish ground.

`PanelView` carries the same idea in its API: "A panel that does nothing when used: for snapshots. `solid` draws the Reduce Transparency ground."

**TO CONFIRM** (section 6, item 11): what the glass is made of on Windows. macOS uses a system material with this colour as its Reduce Transparency fallback; WPF has no material of its own, so the choice is between a DWM-drawn backdrop (acrylic or Mica behind a transparent window) and the `ColorPanel` brush alone. Either way the rule holds: one glass surface, the panel and its family, and `ColorPanel` is what it looks like when transparency is off.

### 3.3 Elevation

There is no elevation scale in the macOS tokens and none in the port. Depth is colour (3.1) plus the one floating shadow. **TO CONFIRM** (section 6, item 12): whether the port introduces an elevation scale at all. Until it does, no view may invent one, and a surface that needs to sit above another uses the floating shadow, not a new z-scale.

### 3.4 Radii, hairlines and concentric corners

From `Spacing.xaml`, matching `CadenceRadius` in the macOS source:

| Token | Value | Use |
|---|---|---|
| `RadiusCard` | `24` | "Cards, heroes, sheets, and the corner of every glass surface (section 6.1)" |
| `RadiusTile` | `16` | tiles |
| `RadiusControl` | `12` | controls |
| `RadiusSmall` | `8` | "Tickets, keys and other small parts" |
| `StrokeHair` | `1` | hairlines; macOS `CadenceStroke.hair = 1` |

Two rules from the source:

- "Inner radius = outer radius minus padding. Pills and buttons are `Capsule`." So a rounded control inside a card is concentric by arithmetic (`concentric(outer:padding:) = max(0, outer - padding)`), never by eye.
- Pills and buttons are capsules. `Spacing.xaml` also defines `RadiusPill` `10`, which has no counterpart in the macOS radius set; **TO CONFIRM** (section 6, item 13) whether it stays, because a 10-point corner on a button contradicts "Pills and buttons are `Capsule`".

The hero and card corner is `CadenceRadius.card` (24) with `style: .continuous` throughout the source, which is a squircle, not a circular arc. WPF draws a circular corner; the difference is visible at 24 points on a large card and is recorded here so nobody calls it a bug later.

### 3.5 The hero's colour world

The hero's ground is one of twelve colour worlds, and the world changes with the day's state (`CadenceWorld`). `a` and `b` are "the two band tones inside it". Light values, with the state each world serves:

| World | Serves | bg | a | b | ink |
|---|---|---|---|---|---|
| lilac | First run, first sync, still learning | `#D9CCFF` | `#C3B0FB` | `#AE97F2` | `#1A1033` |
| butter | Morning, planned | `#FFD95A` | `#F7BD1F` | `#EBA80B` | `#1E1600` |
| coral | In rhythm, more than usual | `#FF9A6B` | `#FF8250` | `#F56C38` | `#25100A` |
| sage | Fewer than usual, weekend | `#BFE3CF` | `#A0D2B7` | `#86C2A1` | `#0B2418` |
| mint | Plan settled | `#7FDDB1` | `#5FCD99` | `#45BC84` | `#04241A` |
| rose | Wrap-up due | `#FFB3A8` | `#FF978A` | `#F5806F` | `#2A0D08` |
| forest | Sealed | `#0F3F3A` | `#1C6459` | `#26796C` | `#FFFFFF` |
| plum | Yesterday open, closed unsealed | `#4B2A66` | `#62397F` | `#75478F` | `#FFFFFF` |
| teal | On call | `#0F5F6B` | `#177585` | `#1F8797` | `#FFFFFF` |
| sky | Leave, sick, holiday | `#A9D3F5` | `#90C3EE` | `#7AB4E6` | `#06202F` |
| stone | Paused, a source behind, nothing logged | `#D6D7DE` | `#C3C5CE` | `#B1B3BE` | `#16171C` |
| ink | Store problem | `#26262E` | `#35353F` | `#43434E` | `#FFFFFF` |

The port already carries these as `ColorWorld*` and `ColorWorld*Ink` brushes in both `Colors.xaml` and `Colors.Light.xaml`, and the dark rule is the source's own: "A night world keeps its colours in dark mode; a light world is mixed this far toward black", `darkMix = 0.16`, each channel scaled toward black by that fraction.

The world change is animated, and only the world change: `.cadenceAnimation(CadenceMotion.world.animation, value: world.name)` on the hero, 0.45s ease. Nothing inside the hero re-animates when the world changes.

### 3.6 Stars

The hero can carry stars on a night world: `.background { ZStack { world.bg.color; if input.showsStars { Stars(ink: world.ink.color) } } }`. The `Stars` view's count, size, placement and opacity are **TO CONFIRM** (section 6, item 14); the only recorded facts are that it exists, that it draws in the world's ink, and that it is guarded by `showsStars`.

### 3.7 The menu-bar mark, as an effect surface

The mark is 18 points square and its geometry is fully tokenised (`Marks.xaml`, matching `CadenceMarkTokens`). "Points inside the 18 pt status item, y down, from the approved prototype's barMark. Arcs are degrees clockwise from twelve o'clock."

| Group | Tokens and values |
|---|---|
| Box | `MarkSide` 18, `MarkCentreX` 9, `MarkCentreY` 9 |
| Ring | `MarkRingRadius` 6.9, `MarkWaterRadius` 5.3 ("The water sits inside this radius, so a clear gap separates it from the ring") |
| Strokes | `MarkStroke` 1.2, `MarkStrokeThick` 1.7, `MarkStrokeHighContrast` 1.5, `MarkStrokeThickHighContrast` 2.0, `MarkAccentStroke` 2 |
| Dashes | `MarkDash1` 2.3 / `MarkDash2` 1.95; `MarkDots1` 0.01 / `MarkDots2` 2.4 ("A near-zero dash with round caps draws a dot as wide as the stroke") |
| Disc | `MarkDiscRadius` 7.5, `MarkHollowCutRadius` 2.2, `MarkHollowCutStroke` 1.3 |
| Bang | `MarkBangBarX` 8.25, `Y` 4.6, `Width` 1.5, `Height` 5.4, `Corner` 0.75; `MarkBangDotX` 9, `Y` 12.6, `Radius` 0.9 |
| Centre | `MarkCentreDotRadius` 2.2, `MarkHollowCentreRadius` 2, `MarkHollowCentreStroke` 1.3 |
| Arcs | `MarkNotchMin` -12 / `Max` 48; `MarkEarLeftMin` -78 / `Max` -38; `MarkEarRightMin` 38 / `Max` 78; `MarkHalfMin` 180 / `Max` 359.9; `MarkOpenTopMin` 28 / `Max` 332; `MarkBrokenMin` 72 / `Max` 390 |
| Rest opacities | `MarkNeutralRing` 0.55, `MarkNeutralRingHover` 0.9, `MarkFaint` 0.45, `MarkMeniscus` 1.6, `MarkSoftQuieter` 0.65, `MarkSoftPaused` 0.4 |
| Motion | `MarkBreathFloor` 0.28, `MarkSealScale` 0.7, `MarkSealOpacity` 0.4, `MarkLiftStart` 1.35, `MarkLiftHold` 1.15, `MarkLiftHoldAt` 0.7 |

Two of those arc sets carry their meaning only in the Swift comments, which the port's `Marks.xaml` drops:

- `/// The ring open at the top (paused), and broken at the upper right (a source behind).` So `openTop` is the paused state and `broken` is the source-behind state.
- `/// Increase Contrast thickens the ring, and the thick ring by as much, so the two stay apart.`

The four mark animations, exactly as the source describes them:

1. **Rise**: "A tick lifts the water's brightness to `liftStart`, eases to `liftHold` by `liftHoldAt` of the rise, then settles." So brightness goes to 1.35, eases to 1.15 at 70% of the rise, then settles to 1. Duration `mark rise`, 0.3s ease.
2. **Seal**: `/// The disc grows from this scale and opacity as it seals.` From scale 0.7 and opacity 0.4, over `mark seal`, 0.6s ease.
3. **Breath**: `/// Attention breathes down to this opacity at the middle of each breath.` Floor 0.28, three breaths, `breath` 1.6s ease, then held. Never loops.
4. **Crossfade**: the mark crossfades on a world change with `world`, 0.45s.

Water that is quiet is dimmed by token, not by a new colour: `softQuieter` 0.65 for a quieter day, `softPaused` 0.4 while capture is paused, and `meniscus` 1.6 is the thin band of water when nothing is resolved.

### 3.8 Sound

Six cues exist, and they are named after the moment they mark. The port already has the player and the call sites (`src/Cadence.App/App.xaml.cs`): `DayStart() → "day.start"`, `PlanSet() → "plan.committed"`, `DaySeal() → "ring.closed"`, `StreakMilestone() → "streak.milestone"`, `AgentLogged() → "agent.logged"`, `CaptureSaved() → "capture.saved"`, each through `System.Media.SoundPlayer` inside a `catch { /* best effort ... */ }`.

The macOS originals are the same six names as `.caf` (`App/Resources/Sounds/`), and SPEC section 2 states when sound is allowed at all: "Sound, haptics and motion mark real moments: the day starting, the plan set, the day sealing, a streak milestone."

The port's setting is real and already wired: `Config.cs` line 93, `public string Sounds { get; set; } = "subtle"; // off, subtle, full`.

**Known fault, verified:** all six `.wav` files in `src/Cadence.App/Resources/Sounds/` are the same 1.000-second, 44.1 kHz mono file with a peak sample of `0`: byte-identical silence (same SHA-256 over the sample data). The cue names and the call sites are real; the sounds are not. **TO CONFIRM** (section 6, item 15): what `subtle` and `full` mean, and whether the cues are regenerated from the macOS `tools/make_sounds.swift` (not present in the port) or authored fresh.

---

## 4. The animation set, by name

Every animation the app is allowed to have, with its trigger. "Trigger" is the thing that makes it play; if a change is not in this table, it does not animate.

A change of day state is not an animation. The mark's ring, water, disc and bang change instantly, and only the four motions above (world, mark rise, mark seal, breath) are animated around that change.

| # | Name | Duration | Curve | Trigger |
|---|---|---|---|---|
| 1 | press | 0.12 | ease | pointer enters or leaves a row, chip, button or segment; a control is pressed |
| 2 | open | 0.18 | ease | the panel opens, a sheet opens, the detail panel opens, the story overlay appears |
| 3 | world | 0.45 | ease | the day's colour world changes; the menu-bar mark crossfades |
| 4 | tick | 0.22 | spring | a planned task is ticked |
| 5 | entry | 0.42 | spring | a new entry appears (the proof outcome card uses it: `.cadenceAnimation(CadenceMotion.entry.animation, value: model.outcome)`) |
| 6 | sweep | 1.4 | ease | the day seals |
| 7 | recap tile | 0.36 | spring | recap tiles appear, staggered |
| 8 | mark rise | 0.3 | ease | the menu-bar water rises after a tick |
| 9 | mark seal | 0.6 | ease | the menu-bar water closes into a disc as the day seals |
| 10 | breath | 1.6 | ease | the menu-bar mark asks for attention: three breaths, then held |
| 11 | bubbles | 1.6 | ease | Tempo's bubbles rise, lively days only |
| 12 | Tempo gesture | `period/1000 × 2 × 8` | per-frame | the view appears, or the spec changes |
| 13 | water slosh | inside the gesture | per-frame | the gesture playing |

Two implementation notes, so nobody re-derives them wrongly in WPF:

- **The ease** is a cubic bezier `0.22, 0.61, 0.36, 1`. In WPF that is a `KeySpline` (`0.22,0.61 0.36,1`) on a spline key frame, not `CubicEase`, which is a fixed curve and a different shape. Durations convert as seconds × 1000 to milliseconds.
- **The spring** has no WPF equivalent. Sample `springProgress(elapsed)` from section 2.4 into key frames (the source's own closed form), or the motion will read as a bounce rather than a settle.

---

## 5. The review checklist

A build is not done until every line below is true. Each one is checkable without taste.

1. No hex colour, font size, radius, duration or easing appears in a view file; every value resolves from `Tokens/`.
2. Every animation in the codebase is one of the thirteen rows in section 4. Grep the view layer for `Storyboard`, `DoubleAnimation` and `EasingFunction` and name the token each one is.
3. No animation loops. Grep for `RepeatBehavior="Forever"` and for a timer that restarts a storyboard; there must be none.
4. Reduce Motion has a code path, and with it on, every end state still arrives.
5. One shadow exists, on floating chrome only: `0.3`, `28`, `18`.
6. Content cards have no shadow and no border.
7. Tempo appears only at the six places in section 1.6, at the sizes in section 1.2, drawn from the 49 poses, unclipped.
8. An idle Tempo schedules no work: no timer, no per-frame callback, no storyboard left running after the gesture.
9. The mark's geometry matches `Marks.xaml` to the value, and its four motions use `mark rise`, `mark seal`, `breath` and `world`.
10. All six sound cues fire at the six moments, and the `sounds` setting (`off`, `subtle`, `full`) changes what is heard.
11. No emoji anywhere; the only drawn icons are the menu-bar mark, Tempo and the app icon.
12. No badge, confetti or guilt copy in chrome.

These rules are the acceptance test for eleven rows in `UI-PARITY.csv` that are all `not_started` today: `TempoView` (screen), `TempoSpec`, `TempoPose`, `TempoProps`, `TempoRenderer`, `TempoPath` and `CadenceTempoTokens` (sub-components), `TempoSheet` (sheet), and `MarkForm`, `MarkRenderer` and `MarkSpecimen` for the mark. A row does not move to `done` until it meets this file and has its screenshot comparison, per the plan's own rule that "a row is only `done` when its screenshot comparison exists".

---

## 6. TO CONFIRM

Fifteen open points. Each is a value or a decision the sources do not settle; none of them has been guessed in this file, and each states the question that closes it.

1. **Tempo's overflow margin.** `CadenceTempoTokens.overflow` is referenced by `TempoCanvas` but its value is not in the record. Question: what is `overflow`, in the drawing box's 100-unit space?
2. **Per-view Tempo sizes.** `InsightsMetrics.tempo`, `SettingsMetrics.tempo` and the inbox `Metrics.tempo` are referenced but not recorded. Question: what are those three numbers? (`SizePanelTempo` 44 is known.)
3. **The app-icon tile.** `CadenceTempoTokens.Tile.top`, `.bottom`, `.angle` and `.cornerFraction`. Question: what are the two tile colours, the gradient angle and the corner fraction?
4. **The two hour thresholds.** `CadenceTempoTokens.ponderHour` and `.lanternHour` decide when `morning` becomes `ponder` and when `fewerThanUsual` becomes `lantern`. Question: what are both hours, on a 0–23 local clock?
5. **The pace constants.** `CadenceTempoTokens.Pace`: `briskFloor`, `briskBase`, `briskStep`, `slowCeiling`, `slowBase`, `slowStep`, `rhythmBase`, `rhythmNoon`, `rhythmStep`, `bubbleCap`, and `CadenceTempoTokens.Motion.defaultPeriod`. Question: what are all eleven numbers?
6. **Tempo's prop palette.** The `CadenceTempoTokens.Prop` colours and `CadenceTempoTokens.ink`, `sun`, `coral`. Question: what are those hex values? Until they are known, props cannot be drawn to the original.
7. **The Tempo visibility settings.** `showsTempo` and `discreet` gate four of the six appearances. Question: do both exist in the port's config, and where?
8. **Badges and confetti.** SPEC section 2 says "No badges, no confetti, no guilt copy such as 'You missed'", yet the `party` pose carries `badge: .confetti` and eight other poses carry badges (`question`, `sun`, `z`, `pause`, `bang`, `heart`, `bubble`). Question: does "no badges, no confetti" mean the app's chrome only, with Tempo's own badge props exempt, or should those badges go?
9. **Reduce Motion on Windows.** Question: does it follow the Windows "Animation effects" system setting, an app setting, or both?
10. **The recap-tile stagger.** The token is 0.36 and the use is "staggered"; the gap between tiles is not recorded. Question: what is the delay per tile?
11. **The glass on Windows.** The panel's macOS material with `ColorPanel` as its Reduce Transparency fallback. Question: acrylic or Mica behind a transparent window, or the solid `ColorPanel` brush, and what happens when the user turns Windows transparency off?
12. **Elevation.** No elevation scale exists in either source. Question: does the port introduce one, or does every raised surface use the single floating shadow?
13. **`RadiusPill` 10.** The port defines it; the macOS radius set has only 24, 16, 12 and 8, and says "Pills and buttons are `Capsule`". Question: does `RadiusPill` stay, or do pills become capsules?
14. **Stars.** The `Stars` view on a night-world hero: count, size, opacity, and whether they move. Question: what are those values, and are the stars static?
15. **The six sounds.** All six `.wav` files are currently byte-identical silence. Question: what do `subtle` and `full` mean, and are the cues regenerated from the macOS `tools/make_sounds.swift` or authored fresh?

One gap is noted in place rather than numbered, because there is nothing to decide yet: `TempoSheet` has no recorded contents at all. It sits in the parity inventory as a `sheet`, and nothing in the plan chat describes what it shows, so its poses and motion cannot be specified until someone looks at the macOS sheet.
