# Mini wind tunnel build plan

Build a desktop suction wind tunnel to measure drag and downforce on a 1:43 model car. The design targets force resolution of about 1 mN (0.1 gram-force) at 12–14 m/s and a materials budget of NT$5,000. These are design targets to verify during commissioning.

The 1,744 mm air path uses a 6:1 contraction and four downstream 12 V fans. An Arduino Uno controls air speed using two BMP280 barometers, reads the two-axis force balance, and logs data to a laptop. Three modules make up the tunnel for transport and classroom setup.

Start by measuring the car and testing one fan with the intended MOSFET board. Bench-test force resolution and pressure calibration before building the tunnel body. See [Build order](#build-order) for the sequence and criteria for moving to the next phase.

The [design spec](spec/mini.json) records dimensions, pin assignments, and budget estimates. Recompute the design estimates with `python3 tools/mini_calc.py` and run the consistency checks with `python3 tools/test_mini.py`. The [Onshape FeatureScript](cad/mini_tunnel.fs) defines the assembled model and fabrication layouts.

## Force and speed targets

Expected forces are on the order of tens of millinewtons. Use the equations below to estimate the force at each speed.

$$
F = C\,q\,A_m,\qquad q = \tfrac12\rho U^2
$$

Here $F$ is the force, $C$ is its aerodynamic coefficient ($C_D$ for drag and $C_L$ for lift or downforce), $q$ is dynamic pressure, and $A_m$ is the car's frontal area. Use air density $\rho \approx 1.2\ \mathrm{kg/m^3}$ and air speed $U$. The model estimates use $A_m = 0.00114\ \mathrm{m^2}$, $C_D = 0.35$, and $|C_L| = 0.30$.

| Speed (m/s) | $q$ (Pa) | Drag (mN) | Vertical force (mN) | 1 mN as share of drag | Use |
| --- | --- | --- | --- | --- | --- |
| 5 | 15 | 6 | 5 | 17% | Trends only |
| 10 | 60 | 24 | 21 | 4.2% | Class demonstration |
| 12 | 86 | 34 | 30 | 2.9% | Lowest speed for coefficient-grade data |
| 14 | 118 | 47 | 40 | 2.1% | Top target |

**Use 12 m/s or above to report force coefficients.** At those speeds, 1 mN is less than 3% of the estimated drag. For classroom demonstrations at 10 m/s, use paired runs to show changes such as adding a wing or adjusting ride height. Calculate coefficients using the measured tunnel speed. The model operates at a lower Reynolds number than a full-size car, so compare configurations under the same tunnel conditions.

## Layout

The air path runs in a straight line from the inlet bell to the fan box, as shown to scale in figure M1.

![Mini tunnel overview: side and top views, to scale.](figures/M1-airpath.svg)

Allow about 3.0 m of straight space for the 1,744 mm duct, including 0.4 m of clearance at the inlet and 0.8 m at the exhaust. Keep the exhaust pointed away from people. The module joints are at the ends of the test section (H).

The plan, spec, and CAD use the same coordinates. Positive x points downstream, positive y points left when looking downstream, and positive z points up. Set x = 0 at the contraction exit, y = 0 on the duct centreline, and z = 0 at the inner surface of the test-section floor.

Each CAD part name begins with a fabrication code and the applicable section of this plan. For example, `LC3-PLY | A2 Spine top layer 1 of 2` identifies a plywood part described in A2. Use the Onshape parts list to identify parts to make and buy.

| Code | Meaning |
| --- | --- |
| LC3-PLY | Laser-cut 3 mm plywood |
| LC3-ACR | Laser-cut 3 mm clear acrylic |
| PET | Cut from 1 mm PET sheet using its flat pattern |
| 3DP | 3D-printed (PETG) |
| BUY | Purchased part shown for reference |
| REF | Reference geometry, such as desks |

### Fabrication

The laser cutter takes sheet stock up to 3 mm thick.
- **Laminated parts.** Glue two or three individually cut 3 mm layers where the CAD calls for extra thickness. These include the contraction ribs and spines, inlet lip, screen rails, balance frame, base plate and tray, cradles, and prop pad. The laser-cut structural parts use 3 mm plywood or clear acrylic. Cut the PET panels from 1 mm sheet.
- **Dowel alignment.** Each laminated part has two matching 3 mm holes. Insert toothpicks or 3 mm dowels to align the layers while the glue sets.
- **Slot clearance.** The FeatureScript adds the `Slot clearance` setting (default 0.15 mm) to slots, notches, grooves, and finger joints. Cut a test joint first. Reduce the clearance if the joint is loose and increase it if the parts will not seat by hand. Enter lengths with `mm`, since the Part Studio defaults to inches.
- **Joints.** Use finger joints at frame corners and tabs and slots to locate webs and cheeks. Use the specified bolts for removable parts and for parts that carry fan thrust.
- **Laser parts:** in Onshape, set the MiniWindTunnel feature's **View** to "Laser sheets".
  - Every laser part and every PET flat pattern is laid flat and packed onto bed-sized outlines, one row of beds per material (acrylic, plywood, PET).
  - Select the top faces of one bed and export them as DXF. Leave kerf compensation to the laser software.
  - Enter the real bed size in the feature. Parts bigger than the bed turn red and are set to the right of their row.
  - The layout nests smaller parts in the openings of ribs, screen frames, and the hatch. With a 600 × 400 mm bed, expect 1 acrylic bed, about 22 plywood beds, and 3 PET beds (recount in the laser view). Cut the two oversize contraction sheets for the top and bottom separately. The split diffuser panels fit the default bed.
- **Printed parts:** export each 3DP part as STL from the Assembled view.

## Components

### A. Air path

The settling chamber straightens the flow. The contraction raises its speed roughly sixfold before it reaches the car. The diffuser slows the flow before it reaches the fans.

#### A1. Inlet and flow conditioning

A honeycomb and two screens remove swirl and even out the air before the contraction.
- **Honeycomb:** 6 mm drinking straws cut to 40 mm and glued side by side into one panel (about 4,000 straws), or hexagonal cells printed in tiles on the school 3D printer. Glue it into the chamber.
- **Screens.** Use polyester voile or stainless mesh with 60–70% open area. Glue each screen between two laser-cut 3 mm plywood frames. The assembly is 7 mm thick and 399.4 mm wide. Lift it out for cleaning by the grip that projects above the roof. The 400 mm roof slot stops 6 mm short of each side wall so the roof stays in one piece. Seal the slot with tape.
- **Screen rails.** Laminate three 3 mm plywood layers for each rail. At each screen station, glue rails to the floor and both side walls, using the removable screen frame as a spacer. The rails close the 6 mm bypass gap and their 7.3 mm grooves hold the frame square to the flow. Seat the frame on the floor rail’s middle layer. The notched lower corners of the frame clear the 3 mm bridges that close the bottom of the side grooves.
- **Settling chamber:** four 3 mm plywood panels with finger-jointed corners. The one high-side static tap (x = −420, right wall, mid-height) is a 1 mm hole cut by the laser.
- **Inlet bell:** four 1 mm PET sheets on eight laser-cut plywood gussets, with a two-layer plywood lip across the front. The gussets' inner edges follow the lip curve. Each sheet bends one way only, so it is cut flat from its pattern in the laser view.
  - **Lip.** Build the 514 × 411 mm ring from four strips per layer so it fits the bed. Run the top and bottom strips full width in layer 1 and the side strips full height in layer 2. This staggers the corner seams.
  - **Gussets.** Insert each front tab into a closed slot in lip layer 1. Layer 2 covers the slots, and the tabs locate the lip during assembly.
  - **Inlet collar:** four strips with finger-jointed corners glued round the chamber's inlet end (x −633 to −593). Each gusset tail sits in a notch in the collar that is closed at its downstream end, so each tail is glued on three sides instead of along one 3 × 30 mm edge.

#### A2. Contraction

The contraction uses a fifth-order wall curve. The widths and heights in figure M2 are the **inside** (air passage) dimensions at each station.

![Contraction wall curves, to scale, with the passage size at each station.](figures/M2-contraction.svg)

Build it from four 1 mm PET sheets bent over 7 plywood ribs, held in place by four plywood spines. Ribs and spines are 6 mm thick, made as two laser-cut 3 mm layers glued together.

- **Ribs.** Use 6 mm frames made from two 3 mm plywood layers. Place them at s = 0, 76, 151, 189, 227, 302, and 378 mm, with s measured from the contraction inlet. Size the locating opening to the air-passage dimension in figure M2 plus twice the sheet thickness and 0.4 mm clearance. Leave a 25 mm frame border. Cut a centred half-lap slot 6 mm wide and 12.5 mm deep from the outer edge of each side.
  - The passage narrows by up to 1.4 mm across a rib. On the first six ribs, size the upstream layer’s opening at its upstream face to locate the sheet. Enlarge the downstream layer’s opening by 2 mm all around to form a glue groove 3 mm deep and 2 mm wide.
  - At s = 378 mm, put the groove in layer 1, opening upstream. Keep layer 2 tight to form the stop for the test section (H1).
- **Spines (4, each 2 × 3 mm plywood):** one on top and one underneath standing on the centreline, and one on each side lying flat at axis height. The inner edge follows the outside of the sheet; the outer edge is straight. At every rib, cut a 12.5 mm half-lap slot from the inner edge so spine and rib interlock like an egg crate.
- **Spine ends:** run the spines 30 mm past the first rib and 8 mm past the last, so the end ribs also sit in closed slots. The upstream extension lies on the settling-chamber wall inside a notch in the joint collar; the downstream one steps out over sleeve 1.
- **Settling-chamber joint.** Build a collar from four 36 mm-wide strips of 3 mm plywood (x = −414 to −378 mm), with three fingers at each corner. The collar reinforces the joint where the first rib overlaps the chamber panels by only 1.8 mm. Glue it around the outlet end so it butts against the first rib’s upstream face. Each strip has a closed 6 mm notch that bonds to its spine tab on three sides. The collar ends 6 mm from the static tap at x = −420 mm.
- **Contraction prop:** both module 1 cradles are under the settling chamber, so without support the contraction and sleeve 1 (about 400 mm) would hang off that joint. The prop is held on mechanically, not by glue alone:
  - **Pad:** two 3 mm plywood layers, 48 × 30 mm, under the bottom spine at x −60 to −30.
  - **Cheeks:** two 30 × 20 mm plywood pieces, each with a tab that goes through a slot in pad layer 2, glued to the pad and to both sides of the bottom spine, and clamped through the spine by one M3 × 20 bolt and nut. The 3.2 mm holes in the cheeks and the spine are laser-cut.
  - **Foot:** a bought M6 levelling foot, the same as the other twenty, screwed into an M6 nut glued in a hex pocket in the pad (H2). It sits 12 mm to the side of the spine so the stud clears it. A printed foot is not worth it: the bought one is adjustable and has a rubber pad.
- **Alignment.** The spine slots set the rib spacing and hold the ribs square.
- **Assembly:** lay the bottom spine's straight edge on a flat board as the datum and push the ribs into its slots. Fit the side spines, then the top spine. Then fit the sheets in the order bottom, sides, top:
  - **Bonding surfaces.** Bond each sheet to its spine along the full inner edge and to each rib across the 3 mm band in the glue groove. Near the inlet, the bent sheet tends to spring inward. Suction adds to that load, so the groove provides a wider bond than the edge alone.
  - **Glue.** Lightly sand the outside of the sheet at the rib and spine contact points. Fill each groove from its open side with 5-minute epoxy or low-temperature hot glue. The final rib opens upstream. PET softens at about 75 °C, so avoid a high-temperature glue gun. Allow about 45 ml for all seven grooves.
  - **While it sets:** hold the sheet out against the layer-1 edges, for example with foam blocks wedged between opposite sheets, especially in the inlet half.
  - **Corners:** the side sheets cover the edges of the top and bottom sheets. Seal the four corners from outside between the ribs with aluminium foil tape.
  - **Score lines.** The PET patterns mark where to sand and glue. Two lines across the sheet mark each rib’s glue band, and a line along the centre marks the spine contact. In LightBurn, use *Edit → Select Open Shapes* to select the open score lines apart from the closed cut outlines. Assign them to a low-power, fast scoring layer and test the setting on scrap PET.
- **Saving wood:** the spines are about 116 mm deep near the exit. You can cut large lightening holes in the middle, as long as both edges and all slots stay intact.

Each wall bends in one direction. Export its flat pattern from the CAD laser view, or print it at 1:1 scale and cut it with a knife. Check the patterns against the table below. The curved sheets are longer than the 378 mm contraction.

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

#### A3. Test section

The test section is four laser-cut 3 mm panels, finger-jointed and glued into one closed box. **Only the left wall is clear acrylic**, to watch the car and the balance. The floor, roof, right wall, hatch and balance-box end walls are sealed plywood, because acrylic is expensive. This cuts the acrylic from about 0.33 to 0.06 m² of parts.
- **Panels:** each side panel is one piece with the balance-box wall below the floor (C). The laser cuts the one 1 mm static tap, at x = 30 in the plywood right wall.
- **Plywood:** cut the floor, roof and hatch with the face grain running across the 168 mm width, the stiffer direction. Use flat sheets.
- **Sealing:** bare plywood leaks air, is rough, and swells in humid weather. Before assembly, give both faces two or three thin coats of clear varnish and sand the airflow side with 400 grit between coats. Keep varnish off the glue joints, and seal cut edges after gluing.
- **Tap in plywood:** after varnishing, clear the tap with a 1 mm drill bit held square to the panel. The rim must be flush and free of burrs, because a raised edge changes the pressure reading.
- **Glue:** use wood glue between plywood parts. Along the acrylic wall use a flexible clear adhesive (B-7000 type or neutral-cure silicone), because plywood moves with humidity and acrylic does not. Solvent cement does not bond plywood.
- **Light:** the plywood roof blocks light from above, so point a lamp through the clear wall or stick an LED strip along the top corner outside the measuring area.
- **Floor and end walls.** Join each long floor edge to its side wall with 17 fingers of about 20 mm. The side walls have the end fingers. Where the side walls extend below the floor to form the balance box, the floor fingers pass through wall slots. Hold the panels square on a flat board while the glue sets. Fit each balance-box end wall across the outside width, with five fingers of about 17 mm per vertical edge and the end fingers on the side walls. Each end wall has two 20 mm tabs that seat flush with the top of the floor. Glue along every joint and check that it is airtight.
- **Roof.** The roof spans the full 174 mm outside width, and the walls reach its top surface at z = 129 mm. Each upper joint has 17 fingers of about 20 mm, with the end fingers on the side wall. Glue it like the floor. Use the roof hatch to fit and remove the car (H4).
  - **Roof alignment.** Keep the roof flat so it clears sleeve 2 by 0.3 mm and meets the 126 mm diffuser inlet without a step.
- **Sleeves:** the inlet end slides 20 mm into sleeve 1 on the contraction; the outlet end slides 20 mm into sleeve 2, which is keyed into a two-layer plywood frame around the diffuser inlet (see H1). The entrance pressure tap (D2) therefore sits at x = 30 mm, just clear of sleeve 1.

![Test section: side and top views with ground plate, car, Pitot tube, pressure taps, survey points, balance box and car hatch.](figures/M3-test-section.svg)

#### A4. Diffuser

Four flat trapezoidal panels expand the passage from 168 × 126 mm to 240 × 240 mm at the 2 × 2 fan array. The equivalent cone half-angle is 4.7°, below the 5° design limit for flow separation. Clamp safety mesh with 5–10 mm openings (7 mm in the CAD) between the fan plate and the fans (A5).
- **Corners:** the top and bottom panels run the full outside width and the sides the full outside height, and along each 650 mm corner they share 33 alternating fingers of about 20 mm (the sides own the end ones), like the test section. The panels are trapezoids, so the fingers follow the sloping edge; the corner is less than 4° off square, so the fingers still slide together. Butt joints along 650 mm corners would rely on glue alone.
- **Split panels:** each panel is about 650 mm long, longer than a 600 mm bed, so each is cut in two parts joined by three dovetails. The sides split at x = 626 and the top and bottom at x = 701, so no two joints line up. Glue the dovetails flat on the bench first, then assemble the four panels.
- **Inlet frame:** a frame of two glued 3 mm plywood layers (x = 336–342, 210.6 × 168.6 mm outside, with dowel holes) is glued around the diffuser inlet. The panels pass through it; each layer's opening is 0.2 mm clear of the flaring panels, a glue gap. Its upstream face is flush with the panel ends. Sleeve 2's tabs go into the 8 slots in layer 1 (H1). Four printed L-shaped corner blocks behind the frame are glued to its face and to both panels at each corner (their inner faces follow the panels' slope). The frame is therefore held on two faces at every corner, not only by its edge in the glue gap.

#### A5. Fans

The tunnel uses **four Delta QFR1212GHE fans** (120 × 120 × 38 mm, 12 V, 2-wire) in one 2 × 2 layer. The fan box is 240 × 240 inside and 59 mm long (x = 989–1048), made of four finger-jointed 3 mm plywood panels.

- **Fan plate.** Use a 246 × 246 mm plywood plate at x = 986–989 mm. Cut four 116 mm openings and the four M4 mounting holes for each fan at 105 mm spacing. Fasten each fan with four M4 × 45 bolts, clamping the safety mesh against the plate. The plate carries the upstream reaction from the fans, which sit at x = 989.8–1027.8 mm.
- **Joint to the diffuser:** a collar of four strips with finger-jointed corners (x = 966–1009, 246 × 246 inside) wraps the diffuser outlet, the plate and the fan box, and the plate's eight edge tabs sit in slots in the collar. The collar fits the fan box exactly; the diffuser's outside is about 2 mm smaller at the collar's upstream end, so fill that tapering gap (2 mm to 0) with glue or a strip of veneer.
- **Guards:** fit a 120 mm wire fan guard on the exhaust side of each fan.

- **Datasheet ([Delta QFR1212GHE](https://www.delta-fan.com/Download/Spec/QFR1212GHE.pdf)), per fan:** 357 m³/h at zero pressure, 286 Pa at zero flow, 1.80 A rated (2.70 A max), 6,000 rpm, 64 dBA, 330 g. It starts slowly and reaches full speed after 10 s.
- **Top speed:** from the datasheet P–Q curve, about **14.8 m/s** at full power. 12 m/s, the lowest speed for coefficient-grade data, needs about 81% duty, so it has a comfortable margin. 14 m/s needs about 94%.
- **Speed margin.** The estimated 14.8 m/s top speed is 6% above the 14 m/s target. If flow losses are 15% higher than estimated, top speed falls to about 13.8 m/s. Measure the fan curve in build phase 5. If the tunnel falls short of 14 m/s, record the measured maximum and decide whether to use it or fit four PFC1212DE fans in the same box. The fallback uses 4-wire PWM and has an estimated top speed of about 17 m/s. The minimum speed for reporting force coefficients is 12 m/s.
- **Why one layer:** a second stacked layer would add only about 1.2–1.6 m/s for twice the fans, current and weight, and even that gain was an assumption.
- **Speed control:** the QFR has no PWM wire, so the Uno switches the fans' 12 V on and off with one 4-channel MOSFET board (YYNMOS-4 type), one channel per fan (see D). The duty needed is about 34% for 5 m/s, 67% for 10 m/s and 94% for 14 m/s.
- **PWM frequency.** Board listings give a maximum of either 1 kHz or 200 Hz. Test at 1 kHz, 122 Hz, or 30 Hz, within the limit of the board you buy. At 31% duty, the fan loses power for about 0.7 ms each cycle at 1 kHz or 23 ms at 30 Hz. A long interruption may reset the controller and restart the 10 s soft start. Use the frequency that passes the one-fan test.
- **Weight:** the four fans weigh about 1.3 kg.
- **One-fan test.** Buy one QFR1212GHE and one MOSFET board. Connect the fan through the board and run the [fan PWM test](arduino/fan_pwm_test/fan_pwm_test.ino). At one of the candidate frequencies (1 kHz, 122 Hz, or 30 Hz), the speed must rise smoothly from 30% to 100% duty without restarting. About 34% duty is needed at 5 m/s. Audible PWM whine alone is acceptable. If the test fails, see [Troubleshooting](#troubleshooting).

![Estimated fan curves at different PWM duty and where they meet the tunnel system curve (4 × QFR1212GHE, one layer).](figures/M6-fan-curve.svg)

### B. Ground plate and wheel supports

The car’s front wheels sit in two V-saddles and its rear wheels rest on two flat pads. The posts under them pass through the ground plate and connect to the force balance. The same parts fit every car in the range below: nothing slides, and no part is made for one car.

- **Ground plate.** Print the 166 mm-wide plate, 4:1 elliptic leading edge, and trailing-edge flap as one PETG part. Place the top face down on the print bed. Check the surface on glass and reprint if it is out of flat by more than 0.15 mm under the car. The default `PRINT_BED` value of 220 mm gives a 210 mm plate (x = 84 to 294 mm), with the leading edge 42 mm ahead of the car’s nose. Mount it on four M3 × 21 female-female standoffs at x = 100 and 264.5 mm, y = ±70 mm. Use flush countersunk screws from above and screws through the floor from below.
- **Trailing-edge flap.** The last 15.5 mm of the print (`FLAP_L`) slopes down by 3 mm, or about 11°, and ends in a 1.5 mm-thick tip. Support this strip during printing. If tufts show separation at the leading edge, revise the fixed flap angle in CAD and reprint.
- **Wheel windows and inserts:** over each support the plate has a 39 × 25 mm window with a 2 mm ledge 1.5 mm down. A printed **wheel insert** drops into each window, its flange flush with the plate. Hanging under the flange are a closed well around the opening (front 12 × 16 mm, rear 28 × 16 mm) and a shroud tube around the post that reaches to 1 mm above the floor, so the air under the plate cannot blow through the opening or on the post. One set of four inserts serves every car. The supports nearly fill the openings, leaving gaps of 1–2 mm.
- **Front V-saddles** (x = 147 mm): these locate the car and carry the drag. Each is 14 mm wide, so the wheel can sit anywhere along the groove.
- **Rear flat pads** (x = 198–222 mm, 14 mm wide): the rear wheels rest wherever the car’s wheelbase puts them. The pad top is level with the bottom of the front tyres, so the car sits level.
- **Making and mounting:** print the saddles and pads in PETG, each with a blind M3 hole underneath (tap it, or melt in an M3 heat-set insert). Set their heights once with the post nuts (C).

![The same holder with the shortest and longest car: front wheels in the V-saddles, rear wheels on the flat pads.](figures/M10-car-supports.svg)

#### Fit a different car

The holder fits 1:43 cars with a wheelbase of 54–72 mm and a wheel-centre track of 32–42 mm, front and rear. This covers most supercars, sedans, and SUVs. F1 cars are too long.

1. Measure the wheelbase and both tracks.
2. Lift the old car off through the hatch. Place the new car’s front wheels in the V-saddles, let the rear wheels rest on the pads, and line the car up with a centre mark.
3. Do the tilt test below for the first use of each car.
4. Recheck the 2 × 2 force calibration (F), and use the new car’s frontal area for its coefficients.

#### Check that the car stays put

Only the front V-saddles resist the drag. Pushing the front wheels out takes a horizontal force of 0.38 × the front-axle load. With 40% of the weight on the front axle, that is about 2.4 times the estimated drag at 14 m/s for an 80 g car and 6.3 times for a 200 g car.

**Tilt test.** On the bench, tilt the supports nose-up with the car in place. An 80 g car should stay put to at least 7°, which is equivalent to about twice the drag at 14 m/s. Expect it to slip at about 9–11°, with 40–50% of the weight on the front axle. Then raise the fan speed slowly to full and check that the car has not moved.

If the car slips below 7° or moves with the fans on, strengthen the hold in this order. None of these is part of the current design.

1. Press a small piece of reusable putty between each front tyre and its saddle, out of the airflow.
2. Reprint the V-saddles with 30° faces instead of 20.9°, which raises the holding force by about half.
3. Fix ballast low inside the car near the front axle, keeping the moving mass under 0.6 kg. Zero the balance with the ballast in place.
4. Stop the rear wheels turning with putty in the wheel wells and put thin rubber on the pads.

![Front V-saddle cross-section (to scale) and the balance stack below (schematic).](figures/M4-saddle-and-balance.svg)

### C. Balance

The balance measures drag and vertical force with two load cells bolted in series. Its layout follows a University of Pennsylvania design that uses an Arduino Uno, HX711 boards, and laser-cut and printed parts. The published design recorded mean errors of 1.1–2.5% under known loads. The 1 mN target is about 2.5% of a 40 mN drag force. [UPenn build guide](https://sung.engineering.upenn.edu/?p=1379) · [Weakly et al., ASEE 2024](https://dx.doi.org/10.18260/1-2--46453)

#### Load path

1. **Car and frame.** Screw an M3 threaded post (36 mm long) into each saddle and pad. The frame plate is two glued 3 mm plywood layers with four 3.2 mm post holes at x = 147 and 210 mm, y = ±18.5 mm. Clamp each post with one nut above and one below the plate. Adjust the nuts once to set the heights, then lock them so the car, supports, posts, and frame move together.
2. **1 kg vertical load cell.** The frame sits on a printed spacer on the free end of this cell; two M4 bolts go down through frame and spacer into the cell. It lies flat and reads weight plus downforce.
3. **Corner bracket.** The vertical cell's other end is bolted with two M4 bolts from below to a bought 2 mm steel angle bracket.
4. **100 g drag load cell.** This cell stands upright just downstream of the bracket's vertical leg; two M3 bolts go through the leg into its top end. The car's weight runs along its length, while drag bends it fore and aft, its sensing direction.
5. **Base and tray.** The drag cell's lower end is bolted (two M3) to a second steel angle bracket, the foot. Its other leg is screwed down to the base plate with two M3 screws from below and nuts on top. The down-stop pillar and the stop fork each have two M3 heat-set inserts underneath and are screwed down through the base plate from below (the heads sit in counterbores in its lower layer). The base plate bolts to the removable tray (four M3 bolts, nuts under the tray).

**Steel brackets.** Use two 2 mm steel angle brackets with legs about 30 × 20 mm and a width of 16 mm. On the corner bracket, drill two 4.3 mm holes for the 1 kg cell and two 3.4 mm holes for the drag cell. On the foot bracket, drill two 3.4 mm holes for the drag cell and two for the base plate. Transfer the hole centres from the actual load cells before drilling.

**Load-cell holes.** Small bar cells have two threaded holes at each end. The CAD assumes TAL220/TAL221-style holes: two M4 holes 5 and 20 mm from each end of the 1 kg cell, two M3 holes 6 and 14 mm from each end of the 100 g cell. These are the named constants `VCELL_HOLES` and `DCELL_HOLES` at the top of the FeatureScript; measure the cells bought and change them there, and every matching hole in the frame, spacer and both brackets moves with them.

**Balance box.**
- **Walls:** the test-section side panels continue 86 mm below the floor (x = 87–273) and form the box's side walls. Two sealed plywood end walls close it.
- **Floor:** a removable tray carries the whole balance, so the balance comes out in one piece for setting the stops and for servicing.
  - **Layers:** layer 1 is the box floor, under the wall edges (the walls run down to z = −89). Layer 2 is a lip that fits inside the four walls, so the tray goes back in the same place every time.
  - **Tray seating (figure M9, left).** Module 2 stands on a cradle glued beneath the tray (H2). The box walls rest on the tray, and suction adds about 4 N of clamping force at 14 m/s. Each side wall has two 20 mm tabs (x = 125–145 and 215–235 mm) that drop into slots in tray layer 1. Layer 1 extends 6 mm beyond the box on each side to close the slots. The tabs and the lip locate the walls. To service the balance, lift the test section and box walls off the tray. Carry the assembled module by the cradle base (H7).
  - **Seal:** stick 1 mm foam tape on layer 1 where the wall edges land, and put a strip of tape over each tab slot under the tray. Seal every screw head and nut with a dab of hot glue: the box must stay airtight. The cradle is outside the box: its web tabs stop in layer 1, under the closed layer 2 (H2).
- **Pressure:** the box is sealed except through the post openings in the floor, under the ground plate, so the air inside matches the air around the car. No vent line is needed.
- **Vibration:** fan vibration can reach the balance through the tunnel. Wrap the joint at sleeve 2 in foam tape so it never touches rigidly, stand module 2 on its rubber-padded feet, and use the 30 s averaged recording. The fan-interference acceptance test checks whether this is enough.

**Crosstalk calibration.** Each cell responds slightly to force on the other axis. Calibrate the two channels together so the Arduino can recover drag and vertical force (F).
- Place known weights at the car position and record both channels.
- Pull fore and aft with known weights on a thread over a pulley, in both directions, and record both channels.
- The four slopes form a 2 × 2 matrix. The Arduino sketch inverts it to give drag and vertical force. The UPenn guide's `Read_2x_load_cell.ino` is a starting point.

**Overload stops.** Pressing the car into its saddles through the hatch can easily overload a load cell; the 100 g drag cell takes only about 1 N. Three adjustable stops protect them. Set each gap to 0.3 mm on the bench, with the tray out:
- **Down-stop:** an M4 pan-head screw, head up, threaded into a heat-set insert on top of a printed pillar under the frame. Screw it up until the head just touches the frame, back it off half a turn (0.35 mm), and lock the nut. A sheet of paper (0.1 mm) must slide through the gap.
- **Fore-aft stops:** a printed fork around a lug under the frame, with an M3 screw from each side. Set each tip 0.3 mm from the lug the same way and lock the nuts.
- **Why adjustable:** a printed post cannot hit 0.3 mm reliably, because print tolerance is ±0.1–0.2 mm.
- **During measurement the stops touch nothing.** At maximum drag the frame moves only about 10 µm, because the drag cell's stiffness is about 4,900 N/m.

Keep the moving mass (car, saddles, pads, posts and frame) under 0.6 kg.

**Force isolation.** Treat the car, saddles, pads, posts, and common frame as one moving assembly. Forces between these parts cancel as long as the car stays seated. During a run, the load path goes through the vertical cell, steel corner bracket, drag cell, steel foot, and base. The overload stops stay 0.3 mm clear until needed. The bolted joints avoid sliding friction, and the 2 × 2 calibration compensates for crosstalk.

**Clearances.** Leave about 0.8 mm on each side of the posts inside their shroud tubes. A rubbing post, a cable touching the frame, or debris in a stop gap can carry force around the load cells. Check loading and unloading, return to zero, and drift during acceptance testing.

The CAD draws the 100 g drag cell as a 12.7 × 12.7 × 47 mm placeholder. Resize the cell, both brackets and the spacer once the real cells arrive.

### D. Arduino control and measurement

The planned Uno controller holds the set speed, runs force measurements, responds to the hatch interlock, and logs data to a laptop.

![Arduino Uno wiring: fans, two HX711s, two BMP280s, safety switches and optional outputs.](figures/M5-uno-wiring.svg)

- **Constant speed:** the Uno reads the pressure difference from the barometer pair (D2), computes $q$ and $U$, and adjusts the PWM duty with a PID loop to hold the set speed. D9 (Timer1) drives the four inputs of the MOSFET board. D10 shares Timer1, so leave it free. Each board input lights an optocoupler LED (about 4–8 mA), so four inputs on one pin draw 16–32 mA, which can exceed the Uno's 20 mA per pin. Measure the total current of the four joined inputs; if it is over 20 mA, drive them through a small NPN transistor (for example a 2N2222 with a 1 kΩ base resistor). The PWM frequency is the one that passed fan_pwm_test.
- **Automatic force run:** one button runs "zero 30 s → ramp up → settle 60 s → record 30 s → stop → re-zero within two minutes". If the zero shifts by more than 1 mN, the run is flagged as invalid.
- **Interlocks.** The opto-isolated board inputs keep the fans off while the Uno resets and its pins float. If you use a board without optocouplers, add a pull-down resistor on each input. When the hatch opens, the sketch commands the fan boards off. The hardware emergency stop independently cuts the 12 V fan supply.
- **Logging:** every sample goes over USB to a laptop as CSV: time, raw readings, $q$, $U$, drag, vertical force, PWM duty and zero values. Plot it in Excel or Python.

**Sensors:**

- **Speed:** one home-made sensor on the wall pressure taps (D2): two BMP280 barometers (I²C 0x76/0x77), zeroed before every fan start.
- **Force:** two HX711s at 10 samples/s. The 100 g cell measures drag and the 1 kg cell vertical force.
- **Optional:** an LCD 1602 showing speed and force. The BMP280s also give room temperature and pressure for the air density, so no separate BME280 is needed.

### D2. BMP280 speed sensor

Two BMP280 modules measure the pressure difference between the settling chamber and the test-section entrance. The pair costs about NT$120–300. A ready-made differential-pressure sensor such as the ABP2 or SDP810 was estimated at NT$1,100–1,600 with shipping.

![Speed sensor: the two barometer canisters on the electronics board and their tubes to the two wall taps.](figures/M7-speed-sensors.svg)

At 5–14 m/s, dynamic pressure ranges from 15 to 118 Pa. The Uno subtracts the low-side absolute reading from the high-side reading. The modules may differ by about ±12 Pa out of the box. Before each run, average 5 s with the fans off and subtract that offset. Allow about ±0.7 Pa of residual error with 1 s averaging and a 0.3 K temperature difference between the modules. That is about ±0.4% in speed at 12 m/s and ±2.5% at 5 m/s.

#### Sensor assembly

1. Use 5 V-capable BMP280 modules (on-board regulator and level shifter). Set SDO to VCC on the high-side module (0x77) and to GND on the low-side one (0x76).
2. Seal each module in a 35 mm film canister with one tube barb in the lid. Bring the four wires out through a small hole and seal it with hot glue.
3. Stand the two canisters side by side on the electronics board, touching, and wrap them together in foam so they stay at the same temperature. Keep them away from the Uno's regulator and the 12 V wiring.
4. Wire both to A4 (SDA), A5 (SCL), 5 V and GND.

**Tubing (figure M7).** Each side has **one** wall tap and one silicone tube from it to its canister. There are no loops or tees. Both taps are in the right (−y) wall at mid-height (z = 63 mm).

- **High side (red tube):** one static tap in the settling chamber at x = −420 mm → quick-connect at the board edge → high canister (0x77).
- **Low side (blue tube):** one static tap at the test-section entrance at x = 30 mm → quick-connect → low canister (0x76).
- **Length:** cut each tube to fit: about 1.05 m on the high side and 0.75 m on the low side, with an inner diameter of 2 mm or more. They do not need to match. Length does not change a steady reading, because no air flows along a sealed tube; it only adds a delay of about 0.01 s, against the 1 s averaging. Leaks, kinks and water in the tube do cause errors.
- The quick-connects are unplugged for carrying.

#### Calibrate the wall taps against the Pitot tube

At each of three fixed duties (for example, 40%, 70%, and 94%), let the fans settle and read the pressure difference between the two wall taps. Swap both tubes at the quick-connects to the Pitot total and static ports, then take the second reading at the same duty. Calculate $k = q_\mathrm{Pitot} / \Delta p_\mathrm{taps}$ for each duty and average the three results.

#### Pressure tap and tubing design

| Choice | Reason |
| --- | --- |
| Wall taps for speed control | Wall taps let the Uno control speed with the Pitot probe removed from the car’s approach flow. The air speeds up by a factor of six through the contraction, giving a pressure difference of about $0.97q$ between the two taps. Use the Pitot tube as the calibration and survey reference. |
| Taps square to the wall | Use approximately 1 mm holes in straight duct sections and deburr the inner edges flush. A hole facing into the flow reads total pressure. Recalibrate $k$ after cleaning or damage to account for any fixed shift. |
| One tap per side | Simple, with few places to leak. A single hole can read slightly off because of a burr or local flow, but a steady offset that scales with speed is included in $k$. If $k$ differs by more than 2% between the three duties, clean and deburr both holes and check for leaks. Later upgrade if more precision is needed: four holes per side, each with its own sensor, averaged in the Uno. The BMP280 has only two I²C addresses, so that needs an I²C multiplexer (TCA9548A). |
| One straight tube per side, no tees | Every extra joint is a possible leak, and a leak on one side shifts the reading. |
| Canisters together in foam | The two sensors drift with temperature (about 1.5 Pa/K); keeping them at the same temperature keeps the difference stable. |
| Sensors on the electronics board | This keeps the canisters away from fan heat and vibration and puts both quick-connects in one place. Tube length affects only the response time, by about 0.01 s here. |

**Bench calibration (fans off, figure M8).** A syringe and a home-made inclined water manometer give known pressures to check the pair before it goes on the tunnel.

![Bench calibration of the speed sensor: syringe, tee and 1:10 inclined water manometer.](figures/M8-sensor-calibration.svg)

1. Fix clear tube to a board at least 300 mm long. Raise one end to a 1:10 slope and add water with food colouring. Each millimetre along the tube corresponds to about 0.98 Pa.
2. Connect the syringe, the manometer and the low canister with one tee. Leave the high canister open to the room.
3. **Leak test:** pull the syringe slightly and pinch the tube for 60 s; the reading must change by less than 0.5 Pa.
4. Step the vertical water height 0 → 2 → 5 → 10 → 15 → 20 mm (0–200 mm along the tube), 10 s per point, recording the manometer and the pair. Step back to 0. Repeat 3 times.
5. Fit a line to the paired readings. Use its slope as the gain correction, which should be close to 1. Record it in the [design spec](spec/mini.json).
6. **Drift check:** zero the pair, leave both canisters open to the room for 2 minutes; the difference must stay within 2 Pa.

#### Sensor selection after calibration

| Situation | Use |
| --- | --- |
| The pair passes bench calibration (linearity ≤ 0.5 Pa or 1%, hysteresis ≤ 0.5 Pa, no leak) and drifts less than 2 Pa within 2 minutes of zeroing | **The pair controls the speed** |
| Drift exceeds 2 Pa within 2 minutes, or the signal is too noisy at 5 m/s | Improve the foam wrap, average longer when zeroing, and re-zero more often. If these measures fail, use a Honeywell ABP2MRRN001ND2A3XX or calibrate a PWM-to-speed table with the water manometer. |

### E. Flow visualization

Start with tufts to show where the flow separates. Use smoke if the budget and school rules allow it.

**Tufts.** Tape short pieces of fine wool or sewing thread to the car or the diffuser walls. They show separation as soon as the air runs, which makes them good for class demos.

**Optional smoke visualization.** Suction draws smoke from a jar through a thin wand positioned just ahead of the car.

- **Wand:** a Ø4 mm brass tube pushed down through a rubber grommet in the roof at x = 100 mm to the height you want to see (for example the windscreen, z ≈ 47 mm). Bend it to point downstream, with the tip just in front of the car's nose (x ≈ 114 mm). Keep it clear of the Pitot tube (y = 55 mm).
- **Source:** a glass jar holding an incense stick or an ultrasonic mister. The lid has one smoke outlet barb and one small air-inlet hole. A hose runs to the wand, with a pinch clamp to set the amount. The test section is below room pressure, so **no blower is needed**.
- **Not at the inlet bell:** the honeycomb and screens would spread the smoke into a haze with no visible streaks.
- **Run at 3–5 m/s:** at 10 m/s the smoke lines blur quickly.
- **For force runs, pull the wand out and plug the hole.** Force data from smoke runs are never used, because droplets can wet the car. Point the exhaust out of a window, and check the school's rules on incense first.

### F. Calibration

Use known weights for force, the inclined manometer for the BMP280 pair, and a Pitot tube to calibrate tunnel speed.

- **Force.** Weigh coins or small nuts on a 0.01 g pocket scale. Place them at the car position to calibrate vertical force. For drag, pull fore and aft with a thread over a low-friction pulley and average the results. Record both channels at every load. The four slopes form the 2 × 2 crosstalk matrix (C).
- **Speed sensor:** bench-calibrate the barometer pair with the syringe and the 1:10 manometer (D2, figure M8).
- **Speed:** find $k$ in two steps at fixed duties, wall taps then Pitot tube (D2), once with the car and once without.
- **Known drag offset (not corrected in the first build).** Static pressure falls by about $0.08q$ along the test section, which makes the measured $C_D$ read an estimated 0.02 too high (5–6% of a typical car's drag). The offset is nearly the same for every setup, so comparisons between setups are little affected. State it when quoting an absolute $C_D$.

### G. Safety

The main hazards are high current, spinning fans, noise and loose parts blown into the fans.

- **Electrical.** The four fans draw 7.2 A at their rated current and up to 10.8 A. Use a 12 V supply rated for at least 12 A, a 15 A fuse at its output, and 14 AWG wire for the main run. The emergency stop must be rated for at least 15 A DC or switch a 30 A automotive relay.
- **Supply capacitor.** Fit a 1000 µF / 25 V capacitor across 12 V+ and GND after the emergency stop, near the MOSFET boards. Delta specifies more than 4.7 µF for fans in parallel. The capacitor supplies short current pulses locally. Observe polarity (stripe to negative) and keep the capacitor on the supply side so the MOSFET does not recharge it through a fan output on every pulse.
- **Per-fan fuses and diodes.** Fit a 5 A blade fuse in each fan’s red lead. Use a 6-way fuse box with a negative bus or separate inline holders. The 5 A fuse protects the 22 AWG fan lead and is above the fan’s 2.7 A maximum. The main fuse protects the supply wiring. Each fan’s internal controller limits current if the rotor jams. Clamp an SS34 Schottky diode across each fan at the board’s output, with the stripe towards the red lead.
- **Fans:** fit a 120 mm wire guard on the exhaust side of each fan (the safety mesh covers the inlet side). Press the emergency stop before reaching into the duct.
- **Noise:** four fans at full power give about 70 dBA (64 dBA each). Class demos run at 10 m/s (about 67% duty) for short periods.
- **Loose parts:** before every start, check the test section for tools or bits of the car.

### H. Carrying and setup (three modules)

One person can carry each of the three modules. Levelling feet support the modules independently. Two slip-on sleeves align the ends of the test section with the contraction and diffuser. For transport, remove the car, lock the balance, and disconnect the external wiring and pressure tubing.

| Module | From → to (x, mm) | Contents | Size L × W × H (mm, incl. feet) |
| --- | --- | --- | --- |
| 1 Inlet | −696 → 20 | Inlet bell, settling chamber, honeycomb, screens, contraction, ribs, spines, sleeve 1 | 716 × 502 × 413 (the widest; fits through a door) |
| 2 Test section | 0 → 336 | Test section, car hatch, ground plate, wheel inserts, saddles and pads, balance box with the balance on its tray (transport lock on) | 336 × 190 × 300 |
| 3 Fan end | 316 → 1068 | Sleeve 2, diffuser, safety mesh, fan box, fans (the fan-box cradle's base reaches x 1068) | 752 × 252 × 336 |

#### H1. Sleeves (the joints)

Make each sleeve from four 3 mm plywood strips with three fingers at each corner. Cut two 15 × 3 mm tabs at the mounting end of each strip. Glue these eight tabs into closed slots in the corresponding two-layer frame. Sleeve 1 fits the last contraction rib, with slots in layer 2 backed by layer 1. Sleeve 2 fits the diffuser inlet frame, with slots in layer 1 backed by layer 2.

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

**Stops.** In sleeve 1, the test section seats against the downstream face of the last contraction rib. In sleeve 2, it seats against the diffuser panel ends. The stops are 336 mm apart, matching the test-section length. Put the last rib’s glue groove on the upstream face so the downstream face provides a full seating surface.

In use, push the test section into each sleeve until it stops (20 mm), then wrap the seam with masking or aluminium tape. The tunnel runs below room pressure, so any gap sucks air in. If the fit is loose, put one layer of masking tape around each end of the test section.

#### H2. Cradles and levelling feet

The five cradles each carry four rubber-padded M6 levelling feet. The contraction prop carries one more foot, for a total of 21.

**Cradles.** Laminate two 3 mm plywood layers for each base and each upright web. Centre the one or two webs on the base and place the four feet symmetrically, two on each side. Each web layer has two lower tabs that fit slots in base layer 2 and two 20 mm upper tabs that fit slots in the panel above. The upper panel is the floor of the settling chamber, upstream diffuser, or fan box, or layer 1 of the balance tray. Glue the upper tabs flush with the receiving layer and seal the exposed slots. Cut the diffuser cradle’s web top and tabs to follow the diffuser floor’s slope.

**Mounting height.** The five cradle bases and the prop pad share the same mounting height, `FOOT_H` in FeatureScript (currently 26.5 mm above the desk). After buying the feet, set `FOOT_H` to the foot body height plus 7 mm for the exposed nut and lock nut (2 mm and 5 mm), plus a few millimetres for adjustment. The CAD changes the cradle web heights and keeps the prop pad against the bottom spine.

**Mounting: a nut in a hex pocket.** Every foot screws into a nut seat in the two plywood layers of its mount (cradle base or prop pad), and it needs no T-nut:
- **Lower layer:** a hex pocket (10 mm across flats plus the slot clearance) holds a standard M6 nut (10 mm across flats, 5 mm thick). The nut is 5 mm thick and the layer 3 mm, so it stands 2 mm proud below. Glue it in with epoxy; the glue only has to stop it dropping out when the module is lifted.
- **Upper layer:** a 6.6 mm hole lets the stud through. The foot's load pushes the nut up against this layer, so the nut is held by plywood, not by glue.
- **Lock nut:** a second M6 nut on the stud, tightened up against the proud glued nut, stops the foot turning. It presses the glued nut further into its pocket, never out. Don't tighten a nut against the plywood instead: that would pull the glued nut out of its pocket.
- **Position:** the feet sit beside the cradle webs so the stud can come up through the base past the web (about 15 mm with a 20 mm stud).
- **Module 2 cradle.** The balance tray sits 31.5 mm above the foot mounts. Use a 186 × 180 mm base and two 25.5 mm-high webs at x = 112–118 and 242–248 mm. The upper tabs stop in tray layer 1, below the unbroken layer 2, to preserve the box seal.

![Sections through the tray, its wall tab and the module 2 cradle, and through the hex-nut seat of a levelling foot.](figures/M9-screw-joints.svg)

| Module | Feet (x, y in mm) |
| --- | --- |
| 1 | Two cradles under the settling chamber, centred at x −570 (base x −600 to −540, clear of the bell gussets) and −465; feet at x ±16 from each centre, y ±165; plus the contraction prop's single foot (x −45, y 12) |
| 2 | The cradle under the balance tray, centred at x 180 (base x 87–273); feet at x 99 and 261, y ±75 |
| 3 | A cradle under the middle of the diffuser, centred at x 615 (feet at x 599 and 631, y ±85; its web top is cut to the floor's slope) and the fan-box cradle, centred at x 1026 (webs at x 1010 and 1036; feet outside them at x 996 and 1056, y ±111) |

A module with two cradles has eight feet, more than it needs to stand without rocking. Level it on the four outer feet (the outer pair of each cradle) with the inner four backed off, then screw each inner foot down until it just touches the desk and lock it.

1. Level module 1; it is the reference. Then screw the contraction prop's foot down until it just touches the desk, without lifting the contraction.
2. Adjust module 2's feet until the test section slides into sleeve 1 without pushing up or down.
3. Adjust module 3 until sleeve 2 slides on freely.

If a sleeve needs force, the heights are wrong; forcing it bends the joint.

#### H3. Balance transport lock

Two M4 thumb screws clamp the frame plate so the load cells cannot be overloaded while module 2 is carried.

The overload stops limit downward and fore-aft travel while fitting the car (C). During transport, a sideways jolt of about 0.2 g on the roughly 0.6 kg moving assembly can exceed the 100 g drag cell’s rating, and repeated knocks can shift its zero. The thumb screws clamp the frame to the box walls to protect the load cells. The lock costs about NT$30.

The screws pass through the side walls at x = 200 mm, z = −11 mm, one from each side, into nuts or threaded inserts glued to the outside of the wall.

- **Locking:** tighten both evenly and only finger-tight. Tightening one side harder pushes the frame sideways and loads the cells.
- **Unlocking:** back both screws fully out and look to confirm they touch nothing. Tap the car lightly; the reading must return to zero.

The CAD shows the screws tightened (transport position).

#### H4. Car hatch

The car goes in and out through a hatch in the test-section roof: a 180 × 150 mm opening at x = 120–300.

- **Plug and cover.** Recess the underside of the sealed plywood plug 0.5 mm above the inner roof surface. Glue a plywood cover to the plug and seat it on a foam-tape gasket. The plug locates the hatch, and suction holds it shut while the tunnel runs. A 30 × 12 mm lift tab extends 11 mm past the left wall.
- **Interlock.** Glue the MC-38 switch flat on the roof just upstream of the cover (x = 92–106 mm, y = −70 to −43 mm). Glue the magnet to the cover 4 mm from the switch. Choose the type whose contacts are closed with the magnet nearby (sold as NC) and verify it with a multimeter. D8 reads LOW when the hatch is shut. Opening the hatch opens the contacts and tells the controller to switch the fans off (D).
- **Placing the car:** lift the hatch, set the front wheels in the V-saddles and the rear wheels on the pads, press the car down gently and close the hatch. The overload stops (C) protect the load cells from the press.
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

Use different plug sizes or colours and label them so they cannot be swapped. Keep a photo of the board fully plugged in. The red tube stays on module 1 and the blue tube on module 2; for carrying, pull them off the quick-connects, coil them and tape them to their modules.

#### H6. Smoke parts

The smoke parts are packed separately because they are fragile: remove the wand, plug the roof hole and carry the jar separately.

#### H7. Carrying

Hold each module by its sturdy parts and cover its open ends.

| Module | Hold by | Never hold by | Protect |
| --- | --- | --- | --- |
| 1 | Settling chamber and cradles | The thin PET contraction sheet | Cardboard over both open ends (screens, sleeve) |
| 2 | The cradle base under the tray, both hands underneath, kept upright and level, with the transport lock on | The test-section walls, the hatch or the Pitot tube: the tray is not fastened to the walls, so lifting by them leaves the tray and balance behind | Remove the car (padded box); wrap the acrylic wall against scratches and knocks |
| 3 | Fan box and cradles | Diffuser panels near the mesh | Cardboard over the mesh |

Weigh each module after building and note it here.

#### H8. Setup in the classroom (about 20–30 minutes plus warm-up)

Level the modules in order, then unlock and check the balance before measuring.

1. Place module 1 and level it.
2. Place module 2 on one desk. Push the test section into sleeve 1, adjust the feet and tape the seam.
3. Slide module 3's sleeve 2 onto the test section, adjust its feet and tape the seam.
4. Unlock the balance (H3) and check that it moves freely.
5. Plug in the electronics board, the 12 V and the two pressure tubes.
6. Put the car on its supports through the hatch and close it (H4).
7. Let the load cells warm up for 15 minutes.
8. **Check before measuring:**
    - Hang one known weight and check the force reading.
    - Zero the speed sensor and the balance.
    - Run at 10 m/s holding a tuft next to each taped seam; it must not be pulled in.
    - Do a 1-minute Pitot check at 10 m/s. The joints and taps have been taken apart, so $k$ may have shifted; if it is off by more than 1%, recalibrate $k$.

**Packing up.** Stop the fans and unplug the wiring and tubing. Remove the car, lock the balance (H3), peel off the seam tape, and separate the modules.

## Budget

The low estimate fits the NT$5,000 cap. Recheck prices before ordering, especially the fan estimate carried over from the fallback model.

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
| 3 mm clear acrylic, laser-cut (left viewing wall only, 336 × 221 mm) | 100–200 | Estimate |
| Clear varnish or sanding sealer for the plywood | 50–150 | Estimate |
| 3 mm laser plywood (about 4 m²), 1 mm PET sheet | 650–1,300 | Estimate |
| Straws or printed honeycomb, screens | 100–200 | Estimate |
| 1:43 diecast car | 80–450 | Checked: SHEIN Taiwan NT$77–445 |
| 14 AWG wire, main fuse holder, emergency stop, 1000 µF capacitor, connectors, screws, hot glue | 200–400 | Estimate |
| Hatch foam tape, MC-38 door sensor; stop screws, prop bolt, lock nuts, heat-set inserts; fan bolts, balance and tray screws, M3 rod, dowels | 200–350 | Estimate |
| Portability: 21 × M6 levelling feet + 42 M6 nuts, 2 transport-lock thumb screws, 2 pressure quick-connects | 290–580 | Estimate |
| **Total** | **3,390–7,430** | |

The low estimate leaves about NT$1,600 under the cap. Keep the speed sensor and calibration manometer in the budget. Reuse an ATX supply rated for at least 12 A on its 12 V rail, look for refurbished fans at NT$375 or less each, choose a low-cost closed-body car, use inline fuse holders, and borrow school tools or use scrap where possible.

## Operating procedure

Complete the classroom setup and checks in H8 before either type of run.

- **Force run.** Remove the smoke wand and plug its hole. Clear loose parts from the test section and check that the car is seated. Select the speed and start the automatic zero, ramp, settle, record, and re-zero sequence in D. Save the CSV on the laptop.
- **Visualization run.** Fit tufts or the smoke wand, set the speed, and record photos or video. Exclude force readings from visualization runs.

## Acceptance tests

The tunnel is ready for class data only when it passes every test below.

| Measure | Method | Pass |
| --- | --- | --- |
| Force drift | No wind, car fitted, record 30 minutes | Successive 30 s means within 1 mN |
| Force repeatability | Load and unload weights ten times, then re-seat the car five times | Within 1 mN. Report re-seating separately. |
| Fan interference | Slide module 3 back so sleeve 2 is off, cap the test-section outlet, run the fans at full power | Force noise the same as with fans off |
| Speed sensor calibration | Bench syringe + 1:10 manometer (figure M8) | Linearity ≤ 0.5 Pa or 1%; hysteresis ≤ 0.5 Pa; leak < 0.5 Pa in 60 s |
| Speed sensor drift | Fans off, both canisters open to the room, 2 minutes after zeroing | Within 2 Pa |
| Top speed | Measure with the Pitot tube at full duty | ≥ 14 m/s. If the tunnel falls short, record the measured maximum and see [Troubleshooting](#troubleshooting). |
| Speed stability | 30 s means over 10 minutes | Within ±1% |
| Speed uniformity | Pitot survey at 10 m/s over the 50 points in figure M3 | Within ±2% of the mean; if not, record the actual values |
| Support tare | Saddles and pads only, wind at each speed | Recorded as a function of $q$ |
| Joint seal (after each setup) | Hold a tuft at each taped seam at 10 m/s | The airflow leaves the tuft outside the seam. |

## Troubleshooting

Use these checks to diagnose problems during commissioning and after transport.

| Failure mode | What happens | Caught by | Response |
| --- | --- | --- | --- |
| Accidental contact (post rubs a shroud, cable touches the frame, dust closes a stop gap) | Part of the force bypasses the load cells | Force repeatability; return to zero after tapping the car | Find and clear the contact |
| Zero drift (temperature, creep) | Readings shift by more than 1 mN during a run | Automatic re-zero flag; force drift test | Longer warm-up; discard flagged runs |
| Fan vibration reaching the balance | Noisy force readings | Fan interference test | Softer foam at sleeve 2 and softer pads under module 2's feet |
| Leaks at the taped seams | Room air enters and changes the speed and uniformity | Tuft check at each seam during setup | Retape the seam. If the joint is loose, wrap the end of the test section with tape. |
| Barometer pair drifts or fails calibration | Speed control is inaccurate | Bench calibration and drift check | Improve the foam wrap or re-zero more often. See the sensor fallback in D2 if the problem persists. |
| QFR fans will not run smoothly at low duty | Low speeds cannot be held | fan_pwm_test on one fan before buying four | Fall back to 4 × PFC1212DE (4-wire PWM), or run only 10–16 m/s |
| Fans fall short of the estimate (system loss higher than estimated; only 6% margin at 14 m/s) | 14 m/s not reached | Top-speed acceptance test; measured fan curve during the trial | Accept the measured top speed (12 m/s, the minimum for coefficient-grade data, needs only about 81% duty), or switch to 4 × PFC1212DE (about 17 m/s on paper) |
| Desk joint under module 2 | Desk movement shifts the balance | Force drift test | Put module 2 on one desk |
| Carrying damage (overloaded load cell, loosened bracket) | Calibration or crosstalk changes after a move | Weight check in H8 step 8 | Always use the transport lock; recalibrate force (2 × 2) |

## Build order

Measure the car and qualify the fan, balance, and speed sensor on the bench before committing to the full build. Durations are estimates and can be adjusted to the class schedule.

| Phase | Work | Depends on | Gate before the next phase | Duration |
| --- | --- | --- | --- | --- |
| 1. Measure and order | Measure the car’s length, wheelbase, track, wheel diameter, ride height, and mass. Update the [design spec](spec/mini.json). Buy one QFR1212GHE and one 4-channel MOSFET board for the bench test. Order the remaining fans after it passes. | Car and one fan delivered | Fan test passes (A5) | 1–2 weeks |
| 2. Bench-test electronics | Wire the Uno, HX711s, and load cells and measure overnight drift. Assemble and calibrate the barometer pair (D2). Test fan control through the MOSFET board. | Phase 1 parts | Balance reaches 1 mN on the bench and the speed sensor passes calibration | 2 weeks |
| 3. Build the tunnel body | Cut the LC3 parts and glue the laminations. Build the inlet bell, settling chamber, contraction, test section, diffuser, and fan box. Fit the sleeves with the test section in place (H1), then add the cradles and feet. | Car dimensions from phase 1 | Sleeves slide freely and joints have smooth transitions or backward-facing steps | 2 weeks, can overlap phase 2 |
| 4. Balance and balance box | Print the saddles, rear pads, wheel inserts, spacer, stop pillar, and fork. Fit the two steel angle brackets, assemble the balance on the tray, and set the stops to 0.3 mm. Fit the transport lock, car hatch, interlock, electronics board, and quick-connects. | Phase 2 gate | Balance unlocks, returns to zero, and passes the 2 × 2 calibration | 1–2 weeks |
| 5. Trial and calibration | Raise speed slowly, check seams with a tuft, and check vibration. Measure the fan curve and calibrate force and $k$. | Phases 3 and 4 | Speed stays within ±1% | 1 week |
| 6. Acceptance and demo | Run the acceptance tests. Rehearse packing, carrying, and setting up the tunnel. Prepare the class demo. | Phase 5 | All acceptance tests pass | 1 week |

## Open items

| Item | Status |
| --- | --- |
| Fan price | The budget line still uses the old 4 × PFC1212DE price; re-price 4 × QFR1212GHE. |
| MOSFET board specs | YYNMOS-4 specs come from listings, not a datasheet. On the board bought, check the PWM limit (1 kHz or 200 Hz), the size of the common DC−/GND terminal (it carries 7.2 A rated, 10.8 A max; if small, use 2 boards with 2 fans each, inputs of both on D9), whether flyback diodes are fitted, and the total input current of the four joined inputs (add a transistor if over 20 mA). |
| Top-speed margin | One layer gives about 14.8 m/s on paper, 6% over the 14 m/s target; measure the fan curve and top speed in the trial (A5). |
| Load-cell sizes | The CAD draws the 100 g drag cell as a 12.7 × 12.7 × 47 mm placeholder; resize the cells, both steel brackets and the spacer when they arrive. |
| Laser bed size | Unknown; the CAD laser view uses 600 × 400 mm until it is set. At that size the two contraction top/bottom PET sheets (393 × 412 mm) do not fit and show red; the diffuser panels are cut in two so every plywood part fits. |
| 3D printer bed | Unknown; check that the honeycomb tiles (if printed) fit. |
| Survey holes | Add the holes at x = 126 and 231 mm to the hatch plug and cover in CAD. |
| Desk size and joint | The model assumes two 900 × 600 mm desks with the joint at x = 185 mm, right under module 2. Taiwanese classroom desks are often only about 60 × 45 cm, so three may be needed. Measure the desks and place module 2 on one desk. |
| Car holding force | Run the tilt test (B) with the lightest car; the estimate for an 80 g car is only about 2.4 times the maximum drag. |
| Car dimensions | Replace the estimated hatchback dimensions after measuring the purchased car. |
| Module weights | Weigh each module after building (H7). |

### Design decisions

| Item | Decision |
| --- | --- |
| Fan model | 4 × QFR1212GHE in one 2 × 2 layer, one 4-channel MOSFET board and one channel per fan (2.7 A max on a 10 A channel); about 14.8 m/s from the datasheet curve. The second layer was dropped: it added only 1.2–1.6 m/s for twice the fans. The 4 × PFC1212DE option (about 17.1 m/s, 4-wire PWM) is the fallback if the fan test fails or 14 m/s is not reached; it needs a supply of about 20 A. |
| Fan box | One layer at x = 989.8–1027.8, bolted through the fan plate (x = 986–989); the box is x = 989–1048. |
| Speed sensor | Use the barometer pair for speed control and the inclined water manometer for bench calibration (D2). |
| Car supports | Front V-saddles and rear flat pads, all fixed, fit every car with a 54–72 mm wheelbase and 32–42 mm track (B). This replaces the per-car carrier and wheel inserts. Stronger holding is added only if the tilt test shows it is needed. |
| Transport lock | Kept (H3): the overload stops do not protect against sideways or upward knocks while carrying. |
| Streamwise pressure gradient | Flat roof; no correction in the first build, so $C_D$ reads about 0.02 high (F). |
| Foot heights | All 21 foot mounts sit `FOOT_H` above the desk; every module, module 2 included, stands on symmetric four-foot cradles (H2). |
| Test-section joints | Floor, walls and roof finger-jointed and glued into one closed box; balance-box end walls finger-jointed too (A3). |
| Stopping the fans | Safety never relies on the Uno: the boards' opto-isolated inputs keep the fans off during a reset, and the emergency stop cuts 12 V in hardware. |
| Power | Supply ≥ 12 A, 15 A fuse, 14 AWG main wire, sized for the 10.8 A datasheet maximum; a 5 A fuse and an SS34 diode on each fan; 1000 µF on the supply side only (G). |
| Portability | Three modules joined by two sleeves (H), so the balance travels in its own module, away from the fan vibration. |
| Balance | Two load cells bolted in series with no slide, laid out like the UPenn build guide (C). Feeler-gauge blades were dropped (fragile, and they carried part of the drag); drawer slides, MGN rails, crossed-roller guides and a 3-ball slide were rejected because their friction (about 1–50 mN) is as large as the drag. |
| Balance location | Mount the balance in the sealed box on the removable tray beneath the test section (C). |
| Car access | Roof hatch: a glued plug and cover on a gasket, held shut by suction, with a magnetic door-sensor interlock (H4). |
| Fabrication | Laser cutter takes 3 mm at most: test section in sealed plywood with one clear acrylic wall; thicker parts are glued 3 mm pairs; the CAD has a laser view for DXF export. |
| Ride height | Each V-saddle holds its tyre at two side points, so the bottom of the tyre sits about 0.53 mm below those contacts. That costs about 18% of a typical 3 mm ride height; record the actual ride height in every report. |
