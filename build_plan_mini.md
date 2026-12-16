# Mini Wind Tunnel — Class Project Version (1:43, Arduino Uno, budget NT$5,000)

**A desk-top suction wind tunnel that measures drag and downforce on a 1:43 model car to about 1 mN (0.1 gram-force) at 12–14 m/s, built for NT$5,000 or less.**

The duct is about 1.8 m long and splits into three modules that one person can carry to a classroom and set up on desks. An Arduino Uno runs everything: four 12 V computer fans, the force balance, a home-made barometer-pair speed sensor and the data log. It is the full 1:18 design scaled down by 0.42, with the same principles: suction (fan downstream), a 6:1 contraction, a sealed balance, and zeroing before and after every measurement. The balance now uses two load cells bolted in series with no slide (C), and every part is cut on a 3 mm laser cutter or 3D-printed.

Related files:

- Full 1:18 design (reference only): [archive/full_1to18/build_plan.md](archive/full_1to18/build_plan.md)
- Research method (paper format): [model.md](model.md)
- Parts list and prices: [shopping_list.md](shopping_list.md)
- Exact numbers: [spec/mini.json](spec/mini.json); recompute with `python3 tools/mini_calc.py`, check with `python3 tools/test_mini.py` (22 checks)
- 3D model: [cad/mini_tunnel.fs](cad/mini_tunnel.fs) (Onshape FeatureScript)

## How big are the forces?

The forces on a 1:43 car are tens of millinewtons, so a 1 mN error is only small at the higher speeds.

$$
F = C\,q\,A_m,\qquad q = \tfrac12\rho U^2
$$

Here $F$ is the force, $C$ its coefficient ($C_D$ for drag, $C_L$ for lift or downforce), $q$ the dynamic pressure, $A_m$ the car's frontal area, $\rho$ the air density (about 1.2 kg/m³) and $U$ the air speed. Estimates for a 1:43 car: $A_m = 0.00114\ \mathrm{m^2}$, $C_D = 0.35$, $|C_L| = 0.30$.

| Speed (m/s) | $q$ (Pa) | Drag (mN) | Vertical force (mN) | 1 mN as share of drag | Use |
| --- | --- | --- | --- | --- | --- |
| 5 | 15 | 6 | 5 | 17% | Trends only |
| 10 | 60 | 24 | 21 | 4.2% | Class demonstration |
| 12 | 86 | 34 | 30 | 2.9% | Lowest speed for coefficient-grade data |
| 14 | 118 | 47 | 40 | 2.1% | Top target |

**Only data at 12 m/s and above count as coefficient-grade**, because that is where 1 mN falls below 3% of the drag. Class demos run at 10 m/s and show differences, such as adding a wing or changing ride height. The air speed does not need to be scaled with the model; the full version's [design notes](archive/full_1to18/airflow_design.zh-TW.md) explain why.

## Layout

The air path runs in a straight line from the inlet bell to the fan box, as figures M1–M8 show to scale.

![Mini tunnel overview: side and top views, to scale.](figures/en/M1-airpath.svg)

The duct is 1,744 mm long from the front of the inlet bell to the fan-box outlet. With 0.4 m clear in front of the inlet and 0.8 m behind the exhaust, it needs about 3.0 m of straight space. Never point the exhaust at people. The tunnel splits into three modules (see H).

Coordinates are the same in this plan, the spec and the CAD: x runs downstream, y to the left looking downstream, z up. x = 0 is the contraction exit and z = 0 is the inside of the test-section floor.

Every CAD part name starts with how the part is made, then this plan's section code, so the Onshape parts list doubles as a cutting and buying list. For example, "LC3-PLY | A2 Spine top layer 1 of 2" is a laser-cut plywood part described in A2.

| Code | Made by |
| --- | --- |
| LC3-PLY | Laser-cut 3 mm plywood |
| LC3-ACR | Laser-cut 3 mm clear acrylic |
| PET | Cut from 1 mm PET sheet using its flat pattern |
| 3DP | 3D-printed (PETG) |
| BUY | Bought; shown for reference only |
| REF | Not part of the tunnel (the desks) |

**Making the parts.** The laser cutter cuts 3 mm at most.
- **Every laser part is 3 mm plywood or 3 mm clear acrylic.** Anything thicker is two or three 3 mm layers glued together: the contraction ribs and spines, the bell lip, the screen rails, the balance frame, base plate and tray, the cradles and the prop pad. Each layer is its own part.
- **Dowel holes:** every glued stack has two 3 mm holes at the same place in each layer. Push toothpicks or 3 mm dowels through while the glue sets, so the layers line up without measuring.
- **Slot clearance:** the feature's "Slot clearance" (default 0.15 mm) is added to every slot, notch, groove and finger joint, so parts go together after cutting. Cut a test joint first: if it is loose, lower it; if it is too tight to push home by hand, raise it. Type lengths with "mm" (the Part Studio's default unit is inches).
- **Joints are interlocking, not just glued edges:** frames of strips have finger-jointed corners, webs and cheeks have tabs through slots, and loads go through bolts wherever a part must come apart or carry the fans' thrust.
- **Laser parts:** in Onshape, set the MiniWindTunnel feature's **View** to "Laser sheets".
  - Every laser part and every PET flat pattern is laid flat and packed onto bed-sized outlines, one row of beds per material (acrylic, plywood, PET).
  - Select the top faces of one bed and export them as DXF. Leave kerf compensation to the laser software.
  - Enter the real bed size in the feature. Parts bigger than the bed turn red and are set to the right of their row.
  - Smaller parts are nested inside the openings of the ribs, screen frames and hatch. At the default 600 × 400 mm bed this gives 3 acrylic beds, 20 plywood beds and 3 PET beds (plus the 2 contraction top/bottom sheets, which are too big). Every plywood part fits: the diffuser panels are cut in two.
- **Printed parts:** export each 3DP part as STL from the Assembled view.

## Components

### A. Air path

The air path straightens the incoming air, speeds it up 6×, passes it over the car, slows it down again and exhausts it through the fans.

**A1. Inlet and flow conditioning.** A honeycomb and two screens remove swirl and even out the air before the contraction.
- **Honeycomb:** 6 mm drinking straws cut to 40 mm and glued side by side into one panel (about 4,000 straws), or hexagonal cells printed in tiles on the school 3D printer. Glue it into the chamber.
- **Screens:** polyester voile or stainless mesh with 60–70% open area. Each is glued between two laser-cut 3 mm plywood frames (the pair is 7 mm thick and 399.4 mm wide). The whole frame pair pulls up through a 400 mm slot in the chamber roof (the slot stops 6 mm short of the side walls, so the roof stays one piece) for cleaning; a narrower grip sticks up above the roof. Seal the slot with tape.
- **Screen rails:** at each screen station, rails of three glued 3 mm plywood layers are glued to the floor and both side walls. They fill the 6 mm gap between the frame edges and the walls, so no air bypasses the screen, and the 7.3 mm groove in their inner layer holds the frame pair square to the flow (without them the frames could lean and nothing located them along the duct). The frame stands on the floor rail's middle layer; the side grooves are closed at the bottom by a 3 mm bridge, which the notched bottom corners of the frames clear. Glue the rails in with a frame pair in the groove as a spacer, then pull it out.
- **Settling chamber:** four 3 mm plywood panels with finger-jointed corners. The four high-side static taps at x = −420 are 1 mm holes cut by the laser.
- **Inlet bell:** four 1 mm PET sheets on eight laser-cut plywood gussets, with a two-layer plywood lip across the front. The gussets' inner edges follow the lip curve. Each sheet bends one way only, so it is cut flat from its pattern in the laser view.
  - **Lip:** a one-piece lip ring (514 × 411 mm) does not fit the bed, so each layer is four strips. In layer 1 the top and bottom run full width; in layer 2 the sides run full height. The corner seams of the two layers are staggered, so every corner is lapped instead of butted.
  - **Gussets:** each gusset's front edge has a tab that goes through a closed slot in lip layer 1 (layer 2 covers it), so the lip is located by the gussets, not by glue on a 3 mm edge.
  - **Inlet collar:** four strips with finger-jointed corners glued round the chamber's inlet end (x −633 to −593). Each gusset tail sits in a notch in the collar that is closed at its downstream end, so each tail is glued on three sides instead of along one 3 × 30 mm edge.

**A2. Contraction.** The contraction uses the full version's curve, scaled down. The widths and heights in figure M2 are the **inside** (air passage) dimensions at each station.

![Contraction wall curves, to scale, with the passage size at each station.](figures/en/M2-contraction.svg)

Build it from four 1 mm PET sheets bent over 7 plywood ribs, held in place by four plywood spines. Ribs and spines are 6 mm thick, made as two laser-cut 3 mm layers glued together.

- **Ribs:** 6 mm frames (2 × 3 mm plywood) at s = 0, 76, 151, 189, 227, 302 and 378 mm, where s is measured from the contraction inlet. Make each **rib hole the figure-M2 size plus 2 × the sheet thickness plus 0.4 mm clearance**, with a 25 mm border. The contraction narrows by up to 1.4 mm across a 6 mm rib. Layer 1 (upstream) locates the sheet: its hole is sized at its upstream face, so the sheet rests on its edge. Layer 2's hole is 2 mm bigger all round, which leaves a **glue groove** 3 mm deep and 2 mm wide around the sheet, open on the downstream side (see Assembly). The last rib (s = 378) is the other way round: its layer 2 stays tight because its downstream face is the test section's stop (H1), so its groove is in layer 1 and opens upstream. In the middle of each side, cut a half-lap slot 6 mm wide and 12.5 mm deep from the outer edge.
- **Spines (4, each 2 × 3 mm plywood):** one on top and one underneath standing on the centreline, and one on each side lying flat at axis height. The inner edge follows the outside of the sheet; the outer edge is straight. At every rib, cut a 12.5 mm half-lap slot from the inner edge so spine and rib interlock like an egg crate.
- **Spine ends:** run the spines 30 mm past the first rib and 8 mm past the last, so the end ribs also sit in closed slots. The upstream extension lies on the settling-chamber wall inside a notch in the joint collar; the downstream one steps out over sleeve 1.
- **Joint to the settling chamber (joint collar):** rib 0's opening is only slightly smaller than the chamber, so it covers just 1.8 mm of the panels' end grain, which is not a joint. Build a collar of four 3 mm plywood strips (36 mm wide, x −414 to −378) with finger-jointed corners (three fingers each, like the chamber), so the collar is one rigid frame rather than four loose strips. Glue it around the outside of the chamber's outlet end, butting rib 0's upstream face. Each strip has a closed 6 mm notch the spine tab sits in, so each spine is glued on three sides. The strips stop 6 mm short of the static-tap ring at x = −420.
- **Contraction prop:** both module 1 cradles are under the settling chamber, so without support the contraction and sleeve 1 (about 400 mm) would hang off that joint. The prop is held on mechanically, not by glue alone:
  - **Pad:** two 3 mm plywood layers, 48 × 30 mm, under the bottom spine at x −60 to −30.
  - **Cheeks:** two 30 × 20 mm plywood pieces, each with a tab that goes through a slot in pad layer 2, glued to the pad and to both sides of the bottom spine, and clamped through the spine by one M3 × 20 bolt and nut. The 3.2 mm holes in the cheeks and the spine are laser-cut.
  - **Foot:** a bought M6 levelling foot, the same as the other twenty, screwed into an M6 nut glued in a hex pocket in the pad (H2). It sits 12 mm to the side of the spine so the stud clears it. A printed foot is not worth it: the bought one is adjustable and has a rubber pad.
- **Why spines:** the ribs drop into slots that are already evenly spaced and square, so nothing has to be aligned by hand.
- **Assembly:** lay the bottom spine's straight edge on a flat board as the datum and push the ribs into its slots. Fit the side spines, then the top spine. Then fit the sheets in the order bottom, sides, top:
  - **How a sheet is held:** it is bonded to every rib in that rib's glue groove, over a 3 mm band all round, and to its spine along the spine's whole inner edge. A sheet bent to the contraction curve springs back toward flat, so in the inlet half it pulls inward, away from the ribs, and suction adds to that. A bead along a bare rib edge is only a line of glue in peel, which is why the ribs have grooves.
  - **Glue:** sand the sheet's outside lightly where it meets the ribs and spines (PET bonds poorly when glossy). Fill each groove from the downstream side with 5-minute epoxy (`AB膠`) or a low-temperature hot-glue gun. A high-temperature gun can soften 1 mm PET (it softens at about 75 °C). All seven grooves take about 45 ml.
  - **While it sets:** hold the sheet out against the layer-1 edges, for example with foam blocks wedged between opposite sheets, especially in the inlet half.
  - **Corners:** the side sheets cover the edges of the top and bottom sheets. Seal the four corners from outside between the ribs with aluminium foil tape.
  - **Glue lines on the sheets:** the PET flat patterns carry score lines: two across the sheet at each rib, marking the band that sits in that rib's groove, and one along the middle where the spine touches. Glue and sand only inside those bands. Score them, don't cut them. The score lines come out of the DXF as open lines, while every cut line is a closed outline, so in LightBurn *Edit → Select Open Shapes* picks them all at once; put them on a score layer (low power, fast). Check the setting on a scrap of PET first.
- **Saving wood:** the spines are about 116 mm deep near the exit. You can cut large lightening holes in the middle, as long as both edges and all slots stay intact.

Cut each wall from a flat sheet, because each wall bends in only one direction. The laser view of the CAD draws the exact flat patterns: laser-cut them, or print them 1:1 as templates and cut with a knife. The table below gives the same shapes for checking. Along the bend the sheet is longer than 378 mm.

| x from contraction inlet (mm) | Top/bottom sheet: distance along sheet | Top/bottom sheet: width | Side sheet: distance along sheet | Side sheet: height |
| --- | --- | --- | --- | --- |
| 0 | 0 | 412 | 0 | 309 |
| 75.6 | 75.9 | 397.9 | 76.1 | 298.4 |
| 151.2 | 155.3 | 334.5 | 158.4 | 250.9 |
| 226.8 | 238.0 | 245.5 | 246.1 | 184.1 |
| 302.4 | 317.4 | 182.1 | 328.3 | 136.6 |
| 378 | 393.3 | 168 | 404.5 | 126 |

The top and bottom sheets fit between the side sheets. Add 2 × the sheet thickness to the side-sheet height so the side sheets cover their edges. Mark the points and join them with a thin flexible ruler or wood strip bent into a curve.

The step from the contraction exit into the test section must be **≤ 0.3 mm and backward-facing only**. The downstream wall may sit slightly outward, never into the flow.

**A3. Test section.** The test section is four laser-cut 3 mm clear acrylic panels: the floor, the two side walls and the roof are finger-jointed and solvent-welded into one closed box.
- **Panels:** each side panel is one piece with the balance-box wall below the floor (C). The 1 mm static taps (entrance ring at x = 30 and the side-wall taps) are cut by the laser, square to the wall.
- **Why acrylic:** polycarbonate cannot be laser-cut cleanly. Acrylic is stiffer, so the roof sags less (under 0.23 mm at 14 m/s), but it is more brittle. Glue it with solvent cement, not superglue, and keep screws away from the edges.
- **Floor to walls: finger joints.** Both long edges of the floor are finger-jointed into the side walls, 17 fingers of about 20 mm per side, with the walls owning the two end fingers. Under the balance box, where a wall continues down, the floor's fingers pass through slots in the wall. The fingers square the panels while you glue, and the inside surface stays flush. Hold the three panels square on a flat board, then run capillary solvent cement (Weld-On 4 type, `壓克力膠水`) along every joint with a needle bottle; it wicks into the fingers. The two balance-box end walls are finger-jointed the same way: each is as wide as the box outside, shares 5 fingers of about 17 mm with each side wall along the vertical corners (the side walls own the end ones), and has two 20 mm tabs up into slots in the floor, flush with its top. Run the cement along every joint.
- **Roof: finger-jointed and welded, like the floor.** The roof is as wide as the walls' outside (174 mm), and the walls run up to its top (z = 129 mm). Along both top corners they share 17 fingers of about 20 mm, the walls owning the end ones, and the joint is run with capillary solvent cement like the floor. The test section is then one closed, rigid, sealed acrylic box: no brackets, screws, shims or tape. The car goes in and out through the hatch (H4).
  - **Why not adjustable any more:** the roof's outlet end sits inside sleeve 2 (0.3 mm clearance) and meets the 126 mm diffuser inlet, so shimming it up would jam it in the sleeve and leave a forward-facing step into the diffuser. The roof is flat, so the static pressure falls slightly along the test section; the drag is corrected for this from the side-wall taps (F, pressure gradient).
  - **Hatch:** the roof carries the car hatch (H4).
- **Sleeves:** the inlet end slides 20 mm into sleeve 1 on the contraction; the outlet end slides 20 mm into sleeve 2, which is keyed into a two-layer plywood frame around the diffuser inlet (see H1). The entrance pressure taps (D2) therefore sit at x = 30 mm, just clear of sleeve 1.

![Test section: side and top views with ground plate, car, Pitot tube, pressure taps, survey points, balance box and car hatch.](figures/en/M3-test-section.svg)

**A4. Diffuser.** The diffuser slows the air from 168 × 126 to 240 × 240, exactly the size of the 2 × 2 fan array. It is four flat trapezoid panels, so nothing needs bending. Its equivalent cone half-angle is 4.7°, below the 5° limit where flow starts to separate. A safety mesh with 5–10 mm openings (7 mm in the CAD) is clamped between the fan plate and the fans (A5).
- **Corners:** the top and bottom panels run the full outside width and the sides the full outside height, and along each 650 mm corner they share 33 alternating fingers of about 20 mm (the sides own the end ones), like the test section. The panels are trapezoids, so the fingers follow the sloping edge; the corner is less than 4° off square, so the fingers still slide together. Butt joints along 650 mm corners would rely on glue alone.
- **Split panels:** each panel is about 650 mm long, longer than a 600 mm bed, so each is cut in two parts joined by three dovetails. The sides split at x = 626 and the top and bottom at x = 701, so no two joints line up. Glue the dovetails flat on the bench first, then assemble the four panels.
- **Inlet frame:** a frame of two glued 3 mm plywood layers (x = 336–342, 210.6 × 168.6 mm outside, with dowel holes) is glued around the diffuser inlet. The panels pass through it; each layer's opening is 0.2 mm clear of the flaring panels, a glue gap. Its upstream face is flush with the panel ends. Sleeve 2's tabs go into the 8 slots in layer 1 (H1). Four printed L-shaped corner blocks behind the frame are glued to its face and to both panels at each corner (their inner faces follow the panels' slope). The frame is therefore held on two faces at every corner, not only by its edge in the glue gap.

**A5. Fans.** The tunnel uses **four Delta QFR1212GHE fans** (120 × 120 × 38 mm, 12 V, 2-wire) in one 2 × 2 layer. The fan box is 240 × 240 inside and 59 mm long (x = 989–1048), made of four finger-jointed 3 mm plywood panels.

- **Fan plate:** a 246 × 246 mm plywood plate (x = 986–989) closes the box's upstream end. It has four 116 mm holes and four M4 holes per fan at 105 mm spacing. Each fan is bolted through it with four M4 × 45 bolts, clamping the safety mesh between plate and fan. The fans push air downstream, so their thrust pushes them upstream: the plate takes it, not glue. The fans sit at x = 989.8–1027.8.
- **Joint to the diffuser:** a collar of four strips with finger-jointed corners (x = 966–1009, 246 × 246 inside) wraps the diffuser outlet, the plate and the fan box, and the plate's eight edge tabs sit in slots in the collar. The collar fits the fan box exactly; the diffuser's outside is about 2 mm smaller at the collar's upstream end, so fill that tapering gap (2 mm to 0) with glue or a strip of veneer.
- **Guards:** fit a 120 mm wire fan guard on the exhaust side of each fan.

- **Datasheet ([Delta QFR1212GHE](https://www.delta-fan.com/Download/Spec/QFR1212GHE.pdf)), per fan:** 357 m³/h at zero pressure, 286 Pa at zero flow, 1.80 A rated (2.70 A max), 6,000 rpm, 64 dBA, 330 g. It starts slowly and reaches full speed after 10 s.
- **Top speed:** from the datasheet P–Q curve, about **14.8 m/s** at full power. 12 m/s, the lowest speed for coefficient-grade data, needs about 81% duty, so it has a comfortable margin. 14 m/s needs about 94%.
- **Design concern: thin margin at 14 m/s.** 14.8 m/s is only 6% above the 14 m/s top target. The system loss (honeycomb, screens, contraction, diffuser) is an estimate; if it is about 15% higher, the top speed drops to about 13.8 m/s. Measure the fan curve in the trial (build phase 5). If 14 m/s is not reached, either accept the measured top speed (12 m/s data are still coefficient-grade) or switch to 4 × PFC1212DE (about 17 m/s on paper, 4-wire PWM) in the same fan box.
- **Why one layer:** a second stacked layer would add only about 1.2–1.6 m/s for twice the fans, current and weight, and even that gain was an assumption.
- **Speed control:** the QFR has no PWM wire, so the Uno switches the fans' 12 V on and off with one 4-channel MOSFET board (YYNMOS-4 type), one channel per fan (see D). The duty needed is about 34% for 5 m/s, 67% for 10 m/s and 94% for 14 m/s.
- **PWM frequency:** the board switches at 1 kHz at most (some listings say 200 Hz), so the choice is 1 kHz, 122 Hz or 30 Hz. The fan's control chip loses power in every off gap (0.7 ms at 1 kHz and 31% duty, 23 ms at 30 Hz). If a gap is too long, the chip resets and the fan falls back to its 10 s slow start. The datasheet says nothing about switched power, so the frequency is chosen by test.
- **Weight:** the four fans weigh about 1.3 kg.
- **Before buying all four:** buy one fan and one board, and run [arduino/fan_pwm_test](arduino/fan_pwm_test/fan_pwm_test.ino) through that board. It passes if, at 1 kHz, 122 Hz or 30 Hz, the speed rises smoothly from 30% to 100% duty and never drops back to the slow start; 5 m/s needs about 34% of full fan speed. A whine or buzz at the PWM frequency is not a failure. If it fails, see "Why it could fail".

![Estimated fan curves at different PWM duty and where they meet the tunnel system curve (4 × QFR1212GHE, one layer).](figures/en/M6-fan-curve.svg)

### B. Ground plate and wheel supports

The car stands on a flat ground plate, with each wheel resting in a saddle on a post that passes through the plate to the balance.

- **Ground plate: one 3D print.** Plate, 4:1 elliptic leading edge and trailing-edge flap are printed as one part in PETG, top face down on the bed, so the top comes out flat and smooth. It must be flat to within 0.15 mm under the car; check it on glass and reprint if it warps. It is 166 mm wide (full width) and as long as the printer allows: `PRINT_BED` at the top of the FeatureScript (220 mm until the printer is known) gives a 210 mm plate from x = 84 to the flap tip at 294, with the leading edge 42 mm ahead of the car's nose. It stands on four M3 × 21 female-female standoffs (x = 100 and 264.5, y = ±70), screwed down through the plate (countersunk, flush) and up through the floor.
- **Trailing-edge flap:** the last 15.5 mm of the print (`FLAP_L`) bends down: the top drops 3 mm, about 11°, and the tip is 1.5 mm thick. Printing it with the plate removes the two brackets, two M2 screws and the separate acrylic flap. The strip rises off the bed, so it is the only part of the print that needs support. The angle is fixed: if tufts on the plate show the flow separating at the leading edge, change the flap in the CAD and reprint.
- **Wheel windows and inserts:** over each wheel the plate has a window big enough for every car in the fit range, with a 2 mm ledge 1.5 mm down. A printed **wheel insert** drops into each window, its flange flush with the plate. Hanging under the flange are a closed well around the tyre opening (20 × 10 mm) and a shroud tube around the post that reaches to 1 mm above the floor, so the air under the plate cannot blow through the opening or on the post. Each car gets its own set of four inserts, with the opening and well placed at its wheels.
- **V-saddles:** the wheels sit directly in V grooves; rollers are too small at this scale. Pushing a wheel out takes a horizontal force of 0.38 × the car's weight, far more than the drag. The saddles are 3D-printed, each with a blind M3 hole underneath (tap it, or melt in an M3 heat-set insert).

**Fitting a different car.** The windows allow axles within ±6 mm of x = 147 and 210 and a track of 30–46 mm (wheel centres), which covers most 1:43 saloons and hatchbacks. Each car needs a **car-fit kit**: one laser-cut car carrier (C) and four printed wheel inserts. To make one, measure the wheel centres and put them in `CAR_AXLES` and `CAR_TRACK` at the top of the FeatureScript; the carrier's post holes and the inserts move with them. Then export the carrier from the laser view and the inserts for printing. To change cars, swap the inserts from above and the carrier from below (tray out), set the saddle heights with the post nuts, and re-check the 2 × 2 calibration (F).

![V-saddle cross-section (to scale) and the balance stack below (schematic).](figures/en/M4-saddle-and-balance.svg)

### C. Balance

The balance splits the force on the car into a drag reading and a vertical reading with two load cells bolted in series. Nothing slides. The layout copies the University of Pennsylvania two-axis balance build guide ([build guide](https://sung.engineering.upenn.edu/?p=1379), [Weakly et al., ASEE 2024](https://dx.doi.org/10.18260/1-2--46453)). It uses the same Arduino Uno, HX711 boards and laser-cut and printed parts, and it measured 1.1–2.5% mean error under known loads. Our target, 1 mN on about 40 mN of drag, needs about 2.5%.

**Load path, from the car down:**

1. **Car and frame.** The four saddles stand on four posts: M3 threaded rods screwed into the saddles. The frame plate has two 3 mm plywood layers that are **not** glued together. The lower layer carries the cell and lug screws and has a window under each post. The upper layer is the **car carrier**, one per car, with 3.2 mm holes at that car's wheels; it sits on two dowels in the lower layer and is held by four M3 screws. Each post is clamped to the carrier by a nut above it and a nut below it (the lower nut sits in the window). The nuts set each saddle's height and lock it, so the car, saddles, posts and frame move as one rigid body.
2. **1 kg vertical load cell.** The frame sits on a printed spacer on the free end of this cell; two M4 bolts go down through frame and spacer into the cell. It lies flat and reads weight plus downforce.
3. **Corner bracket.** The vertical cell's other end is bolted with two M4 bolts from below to a bought 2 mm steel angle bracket (角碼).
4. **100 g drag load cell.** This cell stands upright just downstream of the bracket's vertical leg; two M3 bolts go through the leg into its top end. The car's weight runs along its length, while drag bends it fore and aft, its sensing direction.
5. **Base and tray.** The drag cell's lower end is bolted (two M3) to a second steel angle bracket, the foot. Its other leg is screwed down to the base plate with two M3 screws from below and nuts on top. The down-stop pillar and the stop fork each have two M3 heat-set inserts underneath and are screwed down through the base plate from below (the heads sit in counterbores in its lower layer). The base plate bolts to the removable tray (four M3 bolts, nuts under the tray).

**Steel brackets.** Both cell joints are ordinary 2 mm steel angle brackets (`角碼`), about 30 × 20 mm legs and 16 mm wide, instead of printed parts: stiffer, and two fewer parts to print. Drill them to the CAD (corner bracket: 2 × 4.3 mm for the 1 kg cell and 2 × 3.4 mm for the drag cell; foot: 2 × 3.4 mm into the cell and 2 × 3.4 mm for the base plate). Mark the holes from the cells themselves, so they match the cells bought.

**Load-cell holes.** Small bar cells have two threaded holes at each end. The CAD assumes TAL220/TAL221-style holes: two M4 holes 5 and 20 mm from each end of the 1 kg cell, two M3 holes 6 and 14 mm from each end of the 100 g cell. These are the named constants `VCELL_HOLES` and `DCELL_HOLES` at the top of the FeatureScript; measure the cells bought and change them there, and every matching hole in the frame, spacer and both brackets moves with them.

**Balance box.**
- **Walls:** the test-section side panels continue 86 mm below the floor (x = 87–273) and form the box's side walls. Two acrylic end walls close it.
- **Floor:** a removable tray carries the whole balance, so the balance comes out in one piece for setting the stops and for servicing.
  - **Layers:** layer 1 is the box floor, under the wall edges (the walls run down to z = −89). Layer 2 is a lip that fits inside the four walls, so the tray goes back in the same place every time.
  - **Fastening: none needed (figure M9, left).** Module 2 stands on a cradle glued under the tray (H2), so the box walls rest on the tray under their own weight. In use the box is below room pressure (it is open to the air at the car), and that pushes the tray up against the walls, about 4 N at 14 m/s. Each side wall has two 20 mm tabs (x = 125–145 and 215–235) that drop into slots in tray layer 1, which is 6 mm wider than the box on each side so the slots are closed. The tabs and the lip put the walls back in the same place every time. To take the tray out, lift the test section and box walls off it. The earlier wedges only held the tray on when module 2 was lifted by its walls; now it is lifted by its cradle (H7).
  - **Seal:** stick 1 mm foam tape on layer 1 where the wall edges land, and put a strip of tape over each tab slot under the tray. Seal every screw head and nut with a dab of hot glue: the box must stay airtight. The cradle is outside the box: its web tabs stop in layer 1, under the closed layer 2 (H2).
- **Pressure:** the box is sealed except through the post openings in the floor, under the ground plate, so the air inside matches the air around the car. No vent line is needed.
- **Vibration:** fan vibration can reach the balance through the tunnel. Wrap the joint at sleeve 2 in foam tape so it never touches rigidly, stand module 2 on its rubber-padded feet, and use the 30 s averaged recording. The fan-interference acceptance test checks whether this is enough.

**Crosstalk (2 × 2 calibration).** In series, each cell reacts slightly to the other force: load cells are not perfectly blind off-axis, and the bracket is not perfectly rigid. So the two channels are calibrated together (F):
- Place known weights at the car position and record both channels.
- Pull fore and aft with known weights on a thread over a pulley, in both directions, and record both channels.
- The four slopes form a 2 × 2 matrix. The Arduino sketch inverts it to give drag and vertical force. The UPenn guide's `Read_2x_load_cell.ino` is a starting point.

**Overload stops.** Pressing the car into its saddles through the hatch can easily overload a load cell; the 100 g drag cell takes only about 1 N. Three adjustable stops protect them. Set each gap to 0.3 mm on the bench, with the tray out:
- **Down-stop:** an M4 pan-head screw, head up, threaded into a heat-set insert on top of a printed pillar under the frame. Screw it up until the head just touches the frame, back it off half a turn (0.35 mm), and lock the nut. A sheet of paper (0.1 mm) must slide through the gap.
- **Fore-aft stops:** a printed fork around a lug under the frame, with an M3 screw from each side. Set each tip 0.3 mm from the lug the same way and lock the nuts.
- **Why adjustable:** a printed post cannot hit 0.3 mm reliably, because print tolerance is ±0.1–0.2 mm.
- **During measurement the stops touch nothing.** At maximum drag the frame moves only about 10 µm, because the drag cell's stiffness is about 4,900 N/m.

Keep the moving mass (car, saddles, posts and frame) under 0.6 kg.

**Why the many contacts do not spoil the reading.** The car, the four saddles, the four posts and the common frame form **one rigid body**, the "measured body". Its parts are glued or bolted together, so forces between them cancel, like a bag held in your hand while you stand on a bathroom scale. The tyre-to-saddle contacts are inside this body, so they do not matter as long as the car does not slide. Only one path connects the measured body to the outside:

| Connection | Why it is acceptable |
| --- | --- |
| Vertical cell → steel corner bracket → drag cell → steel foot → base | Every joint is bolted, and nothing slides or rubs, so there is no friction or stick-slip. Each cell is stiff in the directions it does not measure; the 2 × 2 calibration removes the small crosstalk that remains. |
| Overload stops | 0.3 mm clear; they touch only when overloaded. |

**The real risk is an accidental contact.** The posts pass through the floor and the wheel inserts inside the inserts' shroud tubes, with about 0.8 mm clearance on each side. If a post rubs a tube, a cable touches the frame, or dust closes a stop gap, part of the force bypasses the load cells. The acceptance tests (load and unload weights, return to zero, drift) catch this.

The CAD draws the 100 g drag cell as a 12.7 × 12.7 × 47 mm placeholder. Resize the cell, both brackets and the spacer once the real cells arrive.

### D. Arduino control and measurement

The Arduino Uno holds the speed, runs each force measurement, cuts the fans when needed and logs everything to a laptop.

![Arduino Uno wiring: fans, two HX711s, two BMP280s, safety switches and optional outputs.](figures/en/M5-uno-wiring.svg)

- **Constant speed:** the Uno reads the pressure difference from the barometer pair (D2), computes $q$ and $U$, and adjusts the PWM duty with a PID loop to hold the set speed. D9 (Timer1) drives the four inputs of the MOSFET board. D10 shares Timer1, so leave it free. Each board input lights an optocoupler LED (about 4–8 mA), so four inputs on one pin draw 16–32 mA, which can exceed the Uno's 20 mA per pin. Measure the total current of the four joined inputs; if it is over 20 mA, drive them through a small NPN transistor (for example a 2N2222 with a 1 kΩ base resistor). The PWM frequency is the one that passed fan_pwm_test.
- **Automatic force run:** one button runs "zero 30 s → ramp up → settle 60 s → record 30 s → stop → re-zero within two minutes". If the zero shifts by more than 1 mN, the run is flagged as invalid.
- **Safety:** the board inputs are opto-isolated, so a resetting Uno (pins floating) cannot light them and the fans stay off. If a board without optocouplers is used instead, it needs a pull-down on each input. Opening the hatch switch makes the sketch turn the boards off at once. A hardware emergency stop cuts the 12 V directly, without the Uno.
- **Logging:** every sample goes over USB to a laptop as CSV: time, raw readings, $q$, $U$, drag, vertical force, PWM duty and zero values. Plot it in Excel or Python.

**Sensors:**

- **Speed:** one home-made sensor on the wall pressure taps (D2): two BMP280 barometers (I²C 0x76/0x77), zeroed before every fan start.
- **Force:** two HX711s at 10 samples/s. The 100 g cell measures drag and the 1 kg cell vertical force.
- **Optional:** an LCD 1602 showing speed and force. The BMP280s also give room temperature and pressure for the air density, so no separate BME280 is needed.

### D2. Speed sensor: two barometers (C as a last resort)

A pair of BMP280 barometers on the two wall-tap rings measures the pressure difference that sets the speed. A bought digital differential-pressure sensor (ABP2, SDP810) costs NT$1,100–1,600 with shipping; the pair costs about NT$120–300.

![Speed sensor: the two barometer canisters on the electronics board and their tubes to the wall rings.](figures/en/M7-speed-sensors.svg)

At 5–14 m/s the dynamic pressure is only 15–118 Pa. Each BMP280 reads absolute pressure; one sits on the high side, one on the low side, and the Uno subtracts them. From the factory the two differ by about ±12 Pa, so the pair is **zeroed with the fans off before every run** (5 s average, offset subtracted). After zeroing the error is about ±0.7 Pa: noise averaged over 1 s plus a 0.3 K temperature difference between the two. That is ±0.4% in speed at 12 m/s and ±2.5% at 5 m/s.

How to build it:

1. Use 5 V-capable BMP280 modules (on-board regulator and level shifter). Set SDO to VCC on the high-side module (0x77) and to GND on the low-side one (0x76).
2. Seal each module in a 35 mm film canister with one tube barb in the lid. Bring the four wires out through a small hole and seal it with hot glue.
3. Stand the two canisters side by side on the electronics board, touching, and wrap them together in foam so they stay at the same temperature. Keep them away from the Uno's regulator and the 12 V wiring.
4. Wire both to A4 (SDA), A5 (SCL), 5 V and GND.

**Tubing (figure M7).** Each side has a ring of four wall taps joined by a loop of silicone tube, and one straight tube runs from each ring to its canister. There are no tees.

- **High side (red tube):** four static taps around the settling chamber at x = −420 mm → loop → quick-connect at the board edge → high canister (0x77).
- **Low side (blue tube):** four static taps around the test-section entrance at x = 30 mm → loop → quick-connect → low canister (0x76).
- Keep the two tubes about the same length, about 0.5 m from the quick-connects. Equal lengths give equal response times, so the difference does not jump while the speed changes.
- The quick-connects are unplugged for carrying.

**Calibrating $k$ (wall rings to true $q$).** With one sensor pair, $k$ is found in two steps at a fixed fan duty: read the pair on the wall rings, then move both tubes at the quick-connects to the Pitot tube's total and static ports and read again. $k = q_\mathrm{Pitot} / \Delta p_\mathrm{rings}$. Repeat at three duties (for example 40%, 70% and 94%) and average. The fans must have settled at each duty, because the two readings are not taken at the same time.

Why it is connected this way:

| Choice | Reason |
| --- | --- |
| Wall taps, not the Pitot tube, for speed control | The Pitot tube sits in the flow just in front of the car and disturbs it; wall taps do not. The pressure drop from the settling chamber to the test-section entrance is about 0.97 $q$, because the air speeds up 6×. The Pitot tube is used only to calibrate $k$. |
| Taps square to the wall | Static pressure must be measured at right angles to the flow; a hole facing the flow reads total pressure. Drill about 1 mm, square to the wall, and deburr the inner edge flush. Put taps only in straight sections, never on curved walls. Any remaining fixed error goes into $k$; recalibrate $k$ after a tap is damaged or cleaned. |
| Four taps joined in a ring | A single hole can read off because of a burr or local flow; averaging four reduces that error. |
| One straight tube per side, no tees | Every extra joint is a possible leak, and a leak on one side shifts the reading. |
| Canisters together in foam | The two sensors drift with temperature (about 1.5 Pa/K); keeping them at the same temperature keeps the difference stable. |
| Sensors on the electronics board, not on the tunnel | Away from the fan heat and vibration, and the tubes are unplugged in one place for carrying. Tube length does not change the steady reading, only the response time. |

**Bench calibration (fans off, figure M8).** A syringe and a home-made inclined water manometer give known pressures to check the pair before it goes on the tunnel.

![Bench calibration of the speed sensor: syringe, tee and 1:10 inclined water manometer.](figures/en/M8-sensor-calibration.svg)

1. Make a 1:10 inclined water manometer: clear tube fixed to a board ≥ 300 mm long, one end raised to a 1:10 slope, water with food colouring. 1 mm along the tube ≈ 0.98 Pa.
2. Connect the syringe, the manometer and the low canister with one tee. Leave the high canister open to the room.
3. **Leak test:** pull the syringe slightly and pinch the tube for 60 s; the reading must change by less than 0.5 Pa.
4. Step the vertical water height 0 → 2 → 5 → 10 → 15 → 20 mm (0–200 mm along the tube), 10 s per point, recording the manometer and the pair. Step back to 0. Repeat 3 times.
5. The slope is the pair's gain correction (it should be close to 1). Write it back to [spec/mini.json](spec/mini.json).
6. **Drift check:** zero the pair, leave both canisters open to the room for 2 minutes; the difference must stay within 2 Pa.

**If the pair is not good enough:**

| Situation | Use |
| --- | --- |
| The pair passes bench calibration (linearity ≤ 0.5 Pa or 1%, hysteresis ≤ 0.5 Pa, no leak) and drifts less than 2 Pa within 2 minutes of zeroing | **The pair controls the speed** |
| It drifts more than 2 Pa in 2 minutes, or is too noisy at 5 m/s | First improve the foam wrap, average longer when zeroing and re-zero more often. If that is not enough, **C:** buy a Honeywell ABP2MRRN001ND2A3XX (option C in the [shopping list](shopping_list.md)), or calibrate a "PWM → speed" table with the water manometer |

### E. Flow visualization

Tufts show where the flow separates for almost no cost; smoke is an optional extra.

**Tufts.** Tape short pieces of fine wool or sewing thread to the car or the diffuser walls. They show separation as soon as the air runs, which makes them good for class demos.

**Smoke (optional; skip if the budget is short).** The tunnel sucks smoke from a jar on the desk through a thin wand that ends just in front of the car.

- **Wand:** a Ø4 mm brass tube pushed down through a rubber grommet in the roof at x = 100 mm to the height you want to see (for example the windscreen, z ≈ 47 mm). Bend it to point downstream, with the tip just in front of the car's nose (x ≈ 114 mm). Keep it clear of the Pitot tube (y = 55 mm).
- **Source:** a glass jar holding an incense stick or an ultrasonic mister. The lid has one smoke outlet barb and one small air-inlet hole. A hose runs to the wand, with a pinch clamp to set the amount. The test section is below room pressure, so **no blower is needed**.
- **Not at the inlet bell:** the honeycomb and screens would spread the smoke into a haze with no visible streaks.
- **Run at 3–5 m/s:** at 10 m/s the smoke lines blur quickly.
- **For force runs, pull the wand out and plug the hole.** Force data from smoke runs are never used, because droplets can wet the car. Point the exhaust out of a window, and check the school's rules on incense first.

### F. Calibration

Every measured quantity is calibrated against something known: weights for force, the water manometer for the speed sensor, and the Pitot tube for speed.

- **Force:** weigh coins or small nuts on a 0.01 g pocket scale and use them as weights. For vertical force, place them directly at the car position. For drag, pull with a thread over a low-friction pulley, once in each direction, and average. Record both channels every time: the four slopes give the 2 × 2 crosstalk matrix (C).
- **Speed sensor:** bench-calibrate the barometer pair with the syringe and the 1:10 manometer (D2, figure M8).
- **Speed:** find $k$ in two steps at fixed duties, wall rings then Pitot tube (D2), once with the car and once without.
- **Pressure gradient (buoyancy correction):** wall friction and the ground plate make the static pressure fall by about 0.08 $q$ along the flat-roofed test section. That pulls the car downstream like a small extra drag, about 0.02 in $C_D$ (5–6% of a typical car's drag). Measure it once without the car, at each test speed: move the low-side tube from the entrance-ring quick-connect to each of the four side-wall taps (x = 42, 126, 210, 294) in turn and record the pressure. Fit a straight line through the four readings to get $dp/dx$ (negative), and divide by $q$ to get $dC_p/dx$, which is nearly the same at every speed. Measure the car's volume $V$ by dunking it, sealed in a thin bag, in a measuring jug. Then $C_{D,\text{true}} = C_{D,\text{measured}} + (dC_p/dx)\,V/A_m$; the correction is negative because $dC_p/dx$ is.

### G. Safety

The main hazards are high current, spinning fans, noise and loose parts blown into the fans.

- **Electrical:** 12 V is low voltage, but the four fans draw 7.2 A rated and up to 10.8 A (datasheet maximum). Use a supply of at least 12 A, a 15 A fuse at its output, 14 AWG for the main run, and an emergency stop rated ≥ 15 A DC (or have it switch a 30 A automotive relay). Put a 1000 µF / 25 V capacitor across 12 V+ and GND on the supply side, after the emergency stop and near the boards; Delta asks for more than 4.7 µF when fans run in parallel. It supplies the quick current pulses so the long supply wires do not have to. Never put it across a fan's own leads: there it would refill through the MOSFET on every pulse, with large current spikes. Mind its polarity (stripe = −).
- **Per-fan fuses and diodes:** each fan's red lead goes through its own 5 A blade fuse (one 6-way fuse box with negative bus, or inline holders). The 15 A main fuse protects only the main wire; a short in one fan's thin 22 AWG lead might not blow it quickly. 5 A sits above the fan's 2.7 A maximum and below what 22 AWG carries. A jammed fan does not blow it (the fan cuts its own current when the rotor locks); it is there for wiring faults. Clamp an SS34 Schottky diode across each fan in the board's output terminal, stripe to the red lead.
- **Fans:** fit a 120 mm wire guard on the exhaust side of each fan (the safety mesh covers the inlet side). Press the emergency stop before reaching into the duct.
- **Noise:** four fans at full power give about 70 dBA (64 dBA each). Class demos run at 10 m/s (about 67% duty) for short periods.
- **Loose parts:** before every start, check the test section for tools or bits of the car.

### H. Carrying and setup (three modules)

The tunnel splits into three modules that each stand on their own feet, carry by one person, and join with slip-on sleeves that align them by shape. The joints are at the two ends of the test section. The test section and balance travel as their own small, careful-to-carry module, between two large, sturdy ones. Everything delicate is locked, emptied or unplugged before carrying, so nothing is measured or aligned in the classroom.

| Module | From → to (x, mm) | Contents | Size L × W × H (mm, incl. feet) |
| --- | --- | --- | --- |
| 1 Inlet | −696 → 20 | Inlet bell, settling chamber, honeycomb, screens, contraction, ribs, spines, sleeve 1 | 716 × 502 × 413 (the widest; fits through a door) |
| 2 Test section | 0 → 336 | Test section, car hatch, ground plate, wheel inserts, saddles, balance box with the balance on its tray (transport lock on) | 336 × 190 × 300 |
| 3 Fan end | 316 → 1068 | Sleeve 2, diffuser, safety mesh, fan box, fans (the fan-box cradle's base reaches x 1068) | 752 × 252 × 336 |

#### H1. Sleeves (the joints)

Each sleeve is a rectangular collar of four 3 mm plywood strips with finger-jointed corners (three fingers per corner), glued into one rigid frame, which the test section slides into. Each strip has two 15 × 3 mm tabs on the end that meets its module, so the sleeve is keyed into a 6 mm two-layer plywood frame on that module and glued there, not glued on its 3 mm end grain. Sleeve 1's tabs go into slots in layer 2 of the last contraction rib (closed behind by layer 1). Sleeve 2's go into slots in layer 1 of the diffuser inlet frame (closed behind by layer 2).

| | Sleeve 1 | Sleeve 2 |
| --- | --- | --- |
| Joined to | Last contraction rib: 8 tabs into slots in its layer 2, glued | Diffuser inlet frame (x = 336–342): 8 tabs into slots in its layer 1, glued; the diffuser panels pass through the frame |
| Length | 20 mm | 20 mm |
| Inside size | 174.6 × 132.6 mm | 174.6 × 132.6 mm |
| Takes | Test-section inlet | Test-section outlet |

The test section is 174 × 132 mm outside, leaving 0.3 mm clearance on each side. Build the sleeves so the joint lines up:

1. Make the test section first.
2. Slide it into sleeve 1 and hold the contraction against it.
3. Feel inside the duct for a step where the contraction meets the test section. Any unavoidable step must be backward-facing (A2).
4. Glue the sleeve to the rib **while the test section is in it**, so the alignment is fixed permanently.
5. Do sleeve 2 the same way against the diffuser inlet frame.

**Stops.** The joint has a built-in stop at each end, so nobody has to measure how far to push: the test section's walls, floor and roof butt against the downstream face of the last contraction rib in sleeve 1, and against the end edges of the diffuser panels in sleeve 2. The two stops are exactly 336 mm apart, the test section's length. That is also why the last rib's glue groove is on its upstream side: a groove on the downstream face would leave the test section only the sheet's 1 mm edge to stop against.

In use, push the test section into each sleeve until it stops (20 mm), then wrap the seam with masking or aluminium tape. The tunnel runs below room pressure, so any gap sucks air in. If the fit is loose, put one layer of masking tape around each end of the test section.

#### H2. Cradles and levelling feet (5 cradles × 4 feet plus the contraction prop, 21 in total)

Every module stands on cradles with M6 levelling feet with rubber pads, so it can match desks of slightly different height.

**Cradles.** Each cradle is a base and one or two upright webs, each two glued 3 mm plywood layers. Every cradle is symmetric: the webs are centred on the base, and it has four feet, two on each side of its webs, mirrored front to back and left to right. So each cradle stands on its own, before and after it is glued to its module. Every web layer has two tabs that go through slots in base layer 2, so the web is located and keyed into the base, not just glued on its edge. The web is joined to the part above the same way: each web layer has two 20 mm tabs on top that go through slots in the floor above (settling-chamber bottom, diffuser bottom part 1, fan-box bottom, balance tray layer 1). The tabs end flush with the inside of the floor and are glued in, then the slots are sealed from inside, because the duct runs below room pressure. The diffuser cradle's web top and tabs follow the floor's slope, so the web touches along its full length.

**One height for every foot.** All 21 mounting faces (the five cradle bases and the prop pad) sit at the same height above the desk, `FOOT_H` at the top of the FeatureScript (26.5 mm for now). So all 21 feet are the same part. When the feet are bought, set `FOOT_H` to the foot body's height + 7 mm (glued nut 2 mm proud + lock nut 5 mm) + a few mm left for adjusting. The cradle webs follow; the prop pad stays right under the bottom spine, so the desk moves instead.

**Mounting: a nut in a hex pocket.** Every foot screws into a nut seat in the two plywood layers of its mount (cradle base or prop pad), and it needs no T-nut:
- **Lower layer:** a hex pocket (10 mm across flats plus the slot clearance) holds a standard M6 nut (10 mm across flats, 5 mm thick). The nut is 5 mm thick and the layer 3 mm, so it stands 2 mm proud below. Glue it in with epoxy; the glue only has to stop it dropping out when the module is lifted.
- **Upper layer:** a 6.6 mm hole lets the stud through. The foot's load pushes the nut up against this layer, so the nut is held by plywood, not by glue.
- **Lock nut:** a second M6 nut on the stud, tightened up against the proud glued nut, stops the foot turning. It presses the glued nut further into its pocket, never out. Don't tighten a nut against the plywood instead: that would pull the glued nut out of its pocket.
- **Position:** the feet sit beside the cradle webs so the stud can come up through the base past the web (about 15 mm with a 20 mm stud).
- **Module 2: a cradle under the balance tray.** The tray is 31.5 mm above the other foot mounts. Earlier it stood on four risers, each a stack of ten 24 × 24 mm plywood squares, because a laser part can only be 3 mm thick: 44 small parts and ten glue lines per riser for what is just a spacer. It now stands on a cradle like the others: a 186 × 180 mm base and two webs (x = 112–118 and 242–248), 25.5 mm tall, whose top tabs go into tray layer 1 and stop under the closed layer 2, so the box stays airtight. The base, two webs and the tray form one rigid unit that carries the balance.

![Sections through the tray, its wall tab and the module 2 cradle, and through the hex-nut seat of a levelling foot.](figures/en/M9-screw-joints.svg)

| Module | Feet (x, y in mm) |
| --- | --- |
| 1 | Two cradles under the settling chamber, centred at x −570 (base x −600 to −540, clear of the bell gussets) and −465; feet at x ±16 from each centre, y ±165; plus the contraction prop's single foot (x −45, y 12) |
| 2 | The cradle under the balance tray, centred at x 180 (base x 87–273); feet at x 99 and 261, y ±75 |
| 3 | A cradle under the middle of the diffuser, centred at x 615 (feet at x 599 and 631, y ±85; its web top is cut to the floor's slope) and the fan-box cradle, centred at x 1026 (webs at x 1010 and 1036; feet outside them at x 996 and 1056, y ±111) |

Level in this order:

A module with two cradles has eight feet, more than it needs to stand without rocking. Level it on the four outer feet (the outer pair of each cradle) with the inner four backed off, then screw each inner foot down until it just touches the desk and lock it.

1. Level module 1; it is the reference. Then screw the contraction prop's foot down until it just touches the desk, without lifting the contraction.
2. Adjust module 2's feet until the test section slides into sleeve 1 without pushing up or down.
3. Adjust module 3 until sleeve 2 slides on freely.

If a sleeve needs force, the heights are wrong; forcing it bends the joint.

#### H3. Balance transport lock

Two M4 thumb screws clamp the frame plate so the load cells cannot be overloaded while module 2 is carried.

**Why it is needed.** The overload stops (C) limit only downward and fore-aft movement, and they are set for pressing the car in, not for carrying. Nothing stops the frame moving up or sideways, and the 100 g drag cell is weakest sideways. While module 2 is carried, up to 0.6 kg of frame, posts and saddles can swing against the cells: a sideways jolt of about 0.2 g already puts more than 100 g on the drag cell, and repeated knocks on the stops can still shift the zero. The thumb screws clamp the frame to the box walls so none of this reaches the cells. The alternative is to take the balance tray out and carry it in a padded box every time; the lock (about NT$30) saves that step.

The screws pass through the side walls at x = 200 mm, z = −11 mm, one from each side, into nuts or threaded inserts glued to the outside of the wall.

- **Locking:** tighten both evenly and only finger-tight. Tightening one side harder pushes the frame sideways and loads the cells.
- **Unlocking:** back both screws fully out and look to confirm they touch nothing. Tap the car lightly; the reading must return to zero.

The CAD shows the screws tightened (transport position).

#### H4. Car hatch

The car goes in and out through a hatch in the test-section roof: a 180 × 150 mm opening at x = 120–300.

- **Plug and cover:** an acrylic plug fills the opening and sits 0.5 mm up inside it, a slight recess and never a step into the flow. An acrylic cover glued on top rests on a foam-tape gasket. That is the whole hatch: two glued rectangles. The plug locates it in the opening, and because the tunnel runs below room pressure, suction holds it shut, so it needs no magnets or latch. A 30 × 12 mm lift tab on the cover overhangs the left wall by 11 mm, to lift it with a finger.
- **Interlock:** a wired magnetic door sensor (MC-38 type, D8). The switch half is glued flat on the roof top just upstream of the cover (x = 92–106, y = −70 to −43), and the magnet half is glued on the cover beside it, 4 mm away. The contacts are closed while the magnet is beside the switch, so D8 reads LOW with the hatch shut, as the sketch expects. Lifting the hatch opens them and stops the fans at once (D). Buy the type whose contacts are **closed when the magnet is near** (sold as 常閉 / NC, for alarm panels) and check it with a multimeter.
- **Placing the car:** lift the hatch, set the car on the saddles, press it down gently and close the hatch. The overload stops (C) protect the load cells from the press.
- **Flow survey:** the survey stations (x = 126 and 231, figure M3) now fall inside the hatch, so the survey holes go through the plug and cover. Tape them over for force runs.

#### H5. Electronics board

All the electronics travel on one 200 × 140 mm plywood board, and every wire that leaves it ends in a plug. The board carries the Uno on standoffs, 2 × HX711, the two barometer canisters wrapped in foam, a connector strip and two pressure quick-connects at the edge.

| Connection | Plug |
| --- | --- |
| Drag and vertical load cells (inside the balance box) | Short leads out through a hot-glued hole, ending in 4-pin plugs |
| Fan MOSFET signal (to the MOSFET module at the fan box) | 2-pin plug |
| Fan 12 V | XT60, power supply to fan box (not through the board) |
| Hatch switch | 2-pin plug |
| Laptop | USB |

Use different plug sizes or colours and label them so they cannot be swapped. Keep a photo of the board fully plugged in. The red tube loop stays on module 1 and the blue loop on module 2; for carrying, pull them off the quick-connects, coil them and tape them to their modules.

#### H6. Smoke parts

The smoke parts are packed separately because they are fragile: remove the wand, plug the roof hole and carry the jar separately.

#### H7. Carrying

Hold each module by its sturdy parts and cover its open ends.

| Module | Hold by | Never hold by | Protect |
| --- | --- | --- | --- |
| 1 | Settling chamber and cradles | The thin PET contraction sheet | Cardboard over both open ends (screens, sleeve) |
| 2 | The cradle base under the tray, both hands underneath, kept upright and level, with the transport lock on | The clear walls, the hatch or the Pitot tube: the tray is not fastened to the walls, so lifting by them leaves the tray and balance behind | Remove the car (padded box); wrap the acrylic walls against scratches and knocks |
| 3 | Fan box and cradles | Diffuser panels near the mesh | Cardboard over the mesh |

Weigh each module after building and note it here.

#### H8. Setup in the classroom (about 20–30 minutes plus warm-up)

Setup puts the modules down from the reference end outward, then frees the balance, then checks it before any measurement.

1. Place module 1 and level it.
2. Place module 2 on one desk. Push the test section into sleeve 1, adjust the feet and tape the seam.
3. Slide module 3's sleeve 2 onto the test section, adjust its feet and tape the seam.
4. Unlock the balance (H3) and check that it moves freely.
5. Plug in the electronics board, the 12 V and the two pressure tubes.
6. Put the car on the saddles through the hatch and close it (H4).
7. Let the load cells warm up for 15 minutes.
8. **Check before measuring:**
    - Hang one known weight and check the force reading.
    - Zero the speed sensor and the balance.
    - Run at 10 m/s holding a tuft next to each taped seam; it must not be pulled in.
    - Do a 1-minute Pitot check at 10 m/s. The joints and taps have been taken apart, so $k$ may have shifted; if it is off by more than 1%, recalibrate $k$.

**Packing up** is the reverse: stop the fans and unplug everything; take out the car through the hatch; lock the balance (H3); remove the tape and pull the modules apart.

## Budget

The low estimate fits NT$5,000 and the high one does not, so the low-cost route is required. Items, specifications, Shopee search terms and the reasons behind the high estimate are in [shopping_list.md](shopping_list.md).

| Item | Estimate NT$ | Basis |
| --- | --- | --- |
| 4 × QFR1212GHE fans | 1,000–1,500 | Placeholder carried over from the 4 × PFC1212DE price; re-price |
| 1 × 4-channel MOSFET board (YYNMOS-4 type) + 1 spare | 75–300 | Estimate |
| Fan fusing: 4 × 5 A blade fuses in inline holders (low) or one 6-way fuse box (high), 4 × SS34 | 75–300 | Estimate |
| Speed sensor: 2 × BMP280 (5 V modules), film canisters, foam | 120–300 | Estimate |
| Calibration: inclined-manometer tube and board, 60 mL syringe, 1 tee | 80–150 | Estimate |
| 12 V ≥ 12 A power supply | 0–600 | Old ATX supply free; retail estimate |
| 100 g and 1 kg load cells + 2 × HX711 | 250–400 | Estimate |
| Pitot tube, silicone tubing | 120–250 | Estimate |
| 3 mm clear acrylic, laser-cut (about 0.4 m²) | 300–600 | Estimate |
| 3 mm laser plywood (about 4 m²), 1 mm PET sheet | 600–1,200 | Estimate |
| Straws or printed honeycomb, screens | 100–200 | Estimate |
| 1:43 diecast car | 80–450 | Checked: SHEIN Taiwan NT$77–445 |
| 14 AWG wire, main fuse holder, emergency stop, 1000 µF capacitor, connectors, screws, hot glue | 200–400 | Estimate |
| Hatch foam tape, MC-38 door sensor; stop screws, prop bolt, lock nuts, heat-set inserts; fan bolts, balance and tray screws, M3 rod, dowels | 200–350 | Estimate |
| Portability: 21 × M6 levelling feet + 42 M6 nuts, 2 transport-lock thumb screws, 2 pressure quick-connects | 290–580 | Estimate |
| **Total** | **3,490–7,580** | |

To stay at NT$5,000, use an old PC power supply, a cheap car, and school tools and scrap wherever possible. With one fan layer and one speed sensor the low estimate leaves about NT$1,500 for price surprises, but the high estimate is still over the cap. The speed sensor and the calibration manometer cannot be cut.

## Operating procedure

Every session starts with the setup in H8 and every measurement is one of two kinds of run.

**Force run.** Check that the smoke wand is out and its hole plugged, the test section is free of loose parts, and the car sits firmly. Select the speed on the Arduino and press start; the sketch zeros, settles, records and re-zeros by itself. Save the file on the laptop.

**Visualization run.** Fit the tufts or the smoke wand, set the speed, and take photos or video. Force data from visualization runs are never used.

## Acceptance tests

The tunnel is ready for class data only when it passes every test below.

| Measure | Method | Pass |
| --- | --- | --- |
| Force drift | No wind, car fitted, record 30 minutes | Successive 30 s means within 1 mN |
| Force repeatability | Load and unload weights ten times; re-seat the car five times | Within 1 mN; report re-seating separately |
| Fan interference | Slide module 3 back so sleeve 2 is off, cap the test-section outlet, run the fans at full power | Force noise the same as with fans off |
| Speed sensor calibration | Bench syringe + 1:10 manometer (figure M8) | Linearity ≤ 0.5 Pa or 1%; hysteresis ≤ 0.5 Pa; leak < 0.5 Pa in 60 s |
| Speed sensor drift | Fans off, both canisters open to the room, 2 minutes after zeroing | Within 2 Pa |
| Top speed | Full duty, Pitot tube | ≥ 14 m/s; if not, record it and see "Why it could fail" |
| Speed stability | 30 s means over 10 minutes | Within ±1% |
| Speed uniformity | Pitot survey at 10 m/s over the 50 points in figure M3 | Within ±2% of the mean; if not, record the actual values |
| Support tare | Saddles only, wind at each speed | Recorded as a function of $q$ |
| Pressure gradient | Side-wall taps, no car, each test speed (F) | $dC_p/dx$ recorded; the four taps lie close to a straight line |
| Joint seal (after each setup) | Tuft at each taped seam at 10 m/s | Not drawn in |

## Why it works, and why it could fail

The 1 mN target holds as long as the measured body touches the outside world only through the two load cells in series, and the zero is checked around every run. C shows that contacts inside the measured body cancel and that the 2 × 2 calibration removes the crosstalk between the two cells. The automatic zero-record-re-zero run catches slow drift. What remains are practical failure modes, each with a test that catches it:

| Failure mode | What happens | Caught by | Response |
| --- | --- | --- | --- |
| Accidental contact (post rubs a shroud, cable touches the frame, dust closes a stop gap) | Part of the force bypasses the load cells | Force repeatability; return to zero after tapping the car | Find and clear the contact |
| Zero drift (temperature, creep) | Readings shift by more than 1 mN during a run | Automatic re-zero flag; force drift test | Longer warm-up; discard flagged runs |
| Fan vibration reaching the balance | Noisy force readings | Fan interference test | Softer foam at sleeve 2 and softer pads under module 2's feet |
| Leaks at the taped seams | Room air enters, speed and uniformity change | Tuft check at every seam during setup | Re-tape; tape-wrap a loose test-section end |
| Barometer pair drifts or fails calibration | Speed control is inaccurate | Bench calibration; drift check | Better foam, re-zero more often; then C (D2) |
| QFR fans will not run smoothly at low duty | Low speeds cannot be held | fan_pwm_test on one fan before buying four | Fall back to 4 × PFC1212DE (4-wire PWM), or run only 10–16 m/s |
| Fans fall short of the estimate (system loss higher than estimated; only 6% margin at 14 m/s) | 14 m/s not reached | Top-speed acceptance test; measured fan curve during the trial | Accept the measured top speed (12 m/s, the minimum for coefficient-grade data, needs only about 81% duty), or switch to 4 × PFC1212DE (about 17 m/s on paper) |
| Desk joint under module 2 | Desk movement shifts the balance | Force drift test | Put module 2 on one desk |
| Carrying damage (overloaded load cell, loosened bracket) | Calibration or crosstalk changes after a move | Weight check in H8 step 8 | Always use the transport lock; recalibrate force (2 × 2) |

## Build order

The build goes electronics first, because the balance and the speed sensor decide whether the tunnel is worth building. Durations are estimates; dates depend on the class deadlines.

| Phase | Work | Depends on | Gate before the next phase | Duration |
| --- | --- | --- | --- | --- |
| 1. Measure and order | Measure the car (length, wheelbase, track, wheel diameter, ride height, mass) and update [spec/mini.json](spec/mini.json); buy one QFR1212GHE and one 4-channel MOSFET board and run fan_pwm_test through it; order the rest | Car and one fan delivered | Fan test passes (A5) | 1–2 weeks |
| 2. Electronics on the bench | Wire the Uno, HX711s and load cells; overnight drift test; build the barometer speed sensor; bench calibration (figure M8); fan MOSFET control | Phase 1 parts | **Balance reaches 1 mN on the bench**; the speed sensor passes calibration | 2 weeks |
| 3. Tunnel body | Laser-cut every LC3 part from the CAD laser view and glue the laminated pairs; settling chamber; bell; contraction (ribs and spines first, then sheets, A2); test section; diffuser; fan box; sleeves glued with the test section in place (H1); cradles and levelling feet | Car dimensions (phase 1) | Sleeves slide on freely; no forward-facing steps | 2 weeks (can overlap phase 2) |
| 4. Balance and balance box | Print the saddles, wells, bracket, spacer, foot, stop pillar and fork; assemble the series balance on the tray; set the stops to 0.3 mm; transport lock; car hatch and interlock; electronics board and quick-connects | Phase 2 gate | Balance unlocks, returns to zero, and passes the 2 × 2 calibration | 1–2 weeks |
| 5. Trial and calibration | Raise speed slowly; tuft leak check; vibration check; measure the fan curve; calibrate $k$ and force | Phases 3 and 4 | Speed held within ±1% | 1 week |
| 6. Acceptance and demo | Acceptance tests; one full pack-up, carry and setup rehearsal; prepare the class demo | Phase 5 | All acceptance tests pass | 1 week |

## Open items

### Still open

| Item | Status |
| --- | --- |
| Fan price | The budget line still uses the old 4 × PFC1212DE price; re-price 4 × QFR1212GHE. |
| MOSFET board specs | YYNMOS-4 specs come from listings, not a datasheet. On the board bought, check the PWM limit (1 kHz or 200 Hz), the size of the common DC−/GND terminal (it carries 7.2 A rated, 10.8 A max; if small, use 2 boards with 2 fans each, inputs of both on D9), whether flyback diodes are fitted, and the total input current of the four joined inputs (add a transistor if over 20 mA). |
| Top-speed margin | One layer gives about 14.8 m/s on paper, 6% over the 14 m/s target; measure the fan curve and top speed in the trial (A5). |
| Load-cell sizes | The CAD draws the 100 g drag cell as a 12.7 × 12.7 × 47 mm placeholder; resize the cells, both steel brackets and the spacer when they arrive. |
| Laser bed size | Unknown; the CAD laser view uses 600 × 400 mm until it is set. At that size the two contraction top/bottom PET sheets (393 × 412 mm) do not fit and show red; the diffuser panels are cut in two so every plywood part fits. |
| 3D printer bed | Unknown; check that the honeycomb tiles (if printed) fit. |
| Survey holes | The flow-survey holes (x = 126 and 231) now fall inside the car hatch; they still have to be added to the hatch plug and cover in the CAD. |
| Desk size and joint | The model assumes two 900 × 600 mm desks with the joint at x = 185 mm, right under module 2. Taiwanese classroom desks are often only about 60 × 45 cm, so three may be needed. Measure the desks and place module 2 on one desk. |
| Car dimensions | Currently estimates for a typical 1:43 hatchback; measure the purchased car and update. |
| Module weights | Weigh each module after building (H7). |

### Decided (kept for reference)

| Item | Decision |
| --- | --- |
| Fan model | 4 × QFR1212GHE in one 2 × 2 layer, one 4-channel MOSFET board and one channel per fan (2.7 A max on a 10 A channel); about 14.8 m/s from the datasheet curve. The second layer was dropped: it added only 1.2–1.6 m/s for twice the fans. The 4 × PFC1212DE option (about 17.1 m/s, 4-wire PWM) is the fallback if the fan test fails or 14 m/s is not reached; it needs a supply of about 20 A. |
| Fan box | One layer at x = 989.8–1027.8, bolted through the fan plate (x = 986–989); the box is x = 989–1048. |
| Speed sensor | The barometer pair only; the home-made bell manometer was dropped. |
| Transport lock | Kept (H3): the overload stops do not protect against sideways or upward knocks while carrying. |
| Streamwise pressure gradient | Flat roof; the drag is corrected for buoyancy using the four side-wall taps (F). |
| Foot heights | All 21 foot mounts sit `FOOT_H` above the desk; every module, module 2 included, stands on symmetric four-foot cradles (H2). |
| Test-section joints | Floor, walls and roof finger-jointed and solvent-welded into one closed box; balance-box end walls finger-jointed too (A3). |
| Stopping the fans | Safety never relies on the Uno: the boards' opto-isolated inputs keep the fans off during a reset, and the emergency stop cuts 12 V in hardware. |
| Power | Supply ≥ 12 A, 15 A fuse, 14 AWG main wire, sized for the 10.8 A datasheet maximum; a 5 A fuse and an SS34 diode on each fan; 1000 µF on the supply side only (G). |
| Portability | Three modules joined by two sleeves (H), so the balance travels in its own module, away from the fan vibration. |
| Balance | Two load cells bolted in series with no slide, laid out like the UPenn build guide (C). Feeler-gauge blades were dropped (fragile, and they carried part of the drag); drawer slides, MGN rails, crossed-roller guides and a 3-ball slide were rejected because their friction (about 1–50 mN) is as large as the drag. |
| Balance location | Inside module 2, in a sealed box under the test-section floor. The pedestal, ballast, rubber skirt, height adjuster and vent tube are gone. |
| Car access | Roof hatch: a glued plug and cover on a gasket, held shut by suction, with a magnetic door-sensor interlock (H4). |
| Fabrication | Laser cutter takes 3 mm at most: test section in laser-cut acrylic (not seller-cut polycarbonate); thicker parts are glued 3 mm pairs; the CAD has a laser view for DXF export. |
| Ride height | Each V-saddle holds its tyre at two side points, so the bottom of the tyre sits about 0.53 mm below those contacts. That costs about 18% of a typical 3 mm ride height; record the actual ride height in every report. |
