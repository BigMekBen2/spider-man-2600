# Spider-Man 2600 – Implementation Plan

## Stack
- **Language**: C# (.NET)
- **Library**: raylib-cs
- **Render**: 160×192 virtual canvas (RenderTexture2D), scaled to window on draw

## Aesthetic
Atari 2600 palette + chunky pixels. Scanline feel optional later.

---

## Phases

### 1. Project Setup
- [ ] Init .NET console project, add raylib-cs NuGet
- [ ] Window creation with resizable flag
- [ ] RenderTexture2D at 160×192; blit scaled to window each frame maintaining aspect ratio
- [ ] Game loop: Update → Draw

### 2. Building Renderer
- [ ] Define building layout as a grid of cell types: wall, window, ledge, tower
- [ ] Design 3–5 distinct building layouts (stored as data, not code)
- [ ] Render building to virtual canvas each frame
- [ ] Camera scrolls vertically as Spider-Man climbs (building taller than viewport)

### 3. Spider-Man Entity
- [ ] Position, velocity, state machine: `Idle | ShootingWeb | Hanging | Climbing | Falling | Dead`
- [ ] Gravity when no web attached
- [ ] Sprite (simple pixel art, ~4×8px)

### 4. Web Mechanics
- [ ] Hold fire: extend web line in aimed direction (joystick direction at press time)
- [ ] Release fire: lock web length
- [ ] Web must anchor on wall/ledge cell; if it hits window or sky → Spider-Man falls
- [ ] Climb: joystick up moves Spider-Man along web toward anchor
- [ ] Stop: tap fire mid-climb to halt
- [ ] Swing: horizontal momentum before climbing diagonal web

### 5. Enemies & Hazards
- [ ] **Criminal**: spawns in random window cell; if Spider-Man crosses → web cut (lose it); capture = 30pts + fluid
- [ ] **Black Bomb**: placed on ledge; crosses Spider-Man body to defuse = 50pts + fluid
- [ ] **Red Bomb**: countdown from black; defuse = 80pts + fluid; explodes if ignored (lose life? lose fluid?)
- [ ] **Super Bomb**: at building top; fuse activates after enough criminals captured / small bombs defused; countdown timer — fail to defuse in time = lose a life; success = level ends, doubles points earned that level
- [ ] **Green Goblin**: patrols tower using same movement algorithm as Spider-Man (mirror logic); touching = fall; multiple instances / faster on later levels

### 6. Web Fluid Meter
- [ ] Red bar, lower-right corner of HUD
- [ ] Drains at constant rate; replenished by captures/defusals
- [ ] Reaching zero = Spider-Man falls; lose a life

### 7. HUD
- [ ] Score (top left)
- [ ] Lives remaining (spider icons, top right)
- [ ] Web fluid bar (bottom right)

### 8. Scoring & Lives
- [ ] Start: 3 lives
- [ ] Bonus life at 10,000 points
- [ ] Score increments per capture/defusal

### 9. Difficulty Scaling
- [ ] After each Super Bomb defused: cycle to next building layout (loop after last)
- [ ] Each cycle: fluid drain rate increases, Goblin speed increases, more Goblin instances, taller buildings/scaffold sections
- [ ] Building color palette shifts between levels
- [ ] Track "level" as a scalar multiplier for these parameters

### 10. Game States
- [ ] `Title` → `Playing` → `Dead` (brief) → `Playing` or `GameOver`
- [ ] GameOver screen: show final score, press fire to restart
- [ ] No save/persist (strict to original)

---

## Missed Requirements

- **Red bomb explosion consequence**: manual unclear; Wikipedia implies losing a life only on Super Bomb timeout; small bomb timeout behavior TBD during implementation.
- **Super Bomb fuse trigger**: activates after "enough" criminals/bombs — exact threshold unknown; will need to pick a reasonable value or tune by feel.
