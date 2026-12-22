#!/usr/bin/env python3
"""Generate the mini tunnel figures from spec/mini.json."""
import math
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import mini_calc as mc  # noqa: E402  (must come first: selects spec/mini.json)
from svg_kit import Svg, View  # noqa: E402

ac = mc.ac
G = mc.G
UMAX = G["speeds_m_s"]["max_target"]


def con_half(s, which):
    con = G["contraction"]
    i = 0 if which == "w" else 1
    return ac.contraction_dim(s, con["inlet"][i], con["exit"][i], con["length"]) / 2


def rect_mm(svg, vw, x0, x1, v_top, v_bot, cls="shell", extra=""):
    svg.rect(vw.X(x0), vw.V(v_top), (x1 - x0) * vw.s, (v_top - v_bot) * vw.s, cls, extra)


def duct(svg, vw, which):
    """Walls of the whole duct; which='z' side view, 'y' top view."""
    axis = G["frame"]["duct_axis_z"] if which == "z" else 0.0
    sc, con, ts, di, bell, fan = G["settling"], G["contraction"], G["test_section"], G["diffuser"], G["inlet_bell"], G["fan"]
    i = 1 if which == "z" else 0
    h_sc = (sc["height"], sc["width"])[1 - i] / 2 if False else (sc["height"] if which == "z" else sc["width"]) / 2
    h_ts = (ts["height"] if which == "z" else ts["width"]) / 2
    h_out = di["outlet"][1 if which == "z" else 0] / 2
    R = bell["lip_radius_min"]
    for sgn in (1, -1):
        p0, p1, p2 = vw.P(sc["x0"], axis + sgn * h_sc), vw.P(bell["x0"] + R, axis + sgn * h_sc), vw.P(bell["x0"], axis + sgn * (h_sc + R))
        sweep = 0 if sgn > 0 else 1
        svg.path(f"M{p0[0]:.1f},{p0[1]:.1f} L{p1[0]:.1f},{p1[1]:.1f} A{R*vw.s:.1f},{R*vw.s:.1f} 0 0 {sweep} {p2[0]:.1f},{p2[1]:.1f}", "shell0")
        svg.line(*vw.P(sc["x0"], axis + sgn * h_sc), *vw.P(con["x0"], axis + sgn * h_sc), "shell0")
        svg.poly([vw.P(con["x0"] + s, axis + sgn * con_half(s, "h" if which == "z" else "w")) for s in range(0, con["length"] + 1, 4)], "shell0")
        svg.line(*vw.P(0, axis + sgn * h_ts), *vw.P(ts["length"], axis + sgn * h_ts), "shell0", 'style="stroke-width:2.5"')
        svg.line(*vw.P(di["x0"], axis + sgn * h_ts), *vw.P(di["x0"] + di["length"], axis + sgn * h_out), "shell0")
    for x, h in ((sc["x0"], h_sc), (con["x0"], h_sc), (0, h_ts), (ts["length"], h_ts), (di["x0"] + di["length"], h_out)):
        svg.line(*vw.P(x, axis + h + 12), *vw.P(x, axis + h), "thin")
        svg.line(*vw.P(x, axis - h - 12), *vw.P(x, axis - h), "thin")
    # honeycomb, screens, mesh, fan array
    hc = G["conditioning"]["honeycomb"]
    rect_mm(svg, vw, hc["x_upstream_face"], hc["x_upstream_face"] + hc["depth"], axis + h_sc, axis - h_sc, "hc")
    for xs in G["conditioning"]["screens_x"]:
        svg.line(*vw.P(xs, axis + h_sc), *vw.P(xs, axis - h_sc), "scr")
    svg.line(*vw.P(di["safety_mesh_x"], axis + h_out), *vw.P(di["safety_mesh_x"], axis - h_out), "scr")
    rect_mm(svg, vw, fan["x0"], fan["x0"] + fan["length"], axis + h_out, axis - h_out, "solid")
    for c in (-1, 1):
        cz = axis + c * fan["size"] / 2
        svg.circle(vw.X(fan["x0"] + fan["depth"] / 2), vw.V(cz), fan["size"] / 2 * vw.s * 0.9, "thin")
    svg.line(*vw.P(bell["x0"], axis), *vw.P(fan["x0"] + fan["length"], axis), "cl")


# ---------------------------------------------------------------- M1
def fig_airpath():
    svg = Svg(1400, 900, "Mini tunnel overview", "Mini (1:43) air path, side and top views, to scale.")
    svg.header("Figure M1  Mini tunnel overview (1:43, to scale)", "Top: side view   Bottom: top view   mm   Blue arrows: flow   Section speeds for 14 m/s in the test section")
    s = 0.62
    ax = G["frame"]["duct_axis_z"]
    side = View(170, 330, s, G["inlet_bell"]["x0"], ax)
    top = View(170, 680, s, G["inlet_bell"]["x0"], 0)
    duct(svg, side, "z")
    duct(svg, top, "y")
    for vw, a in ((side, ax), (top, 0)):
        svg.flow(vw.X(-800), vw.V(a), vw.X(-706), vw.V(a))
        svg.flow(vw.X(1056), vw.V(a), vw.X(1150), vw.V(a))
    gp, car = G["ground_plate"], G["car"]
    zt = gp["z_underside"] + gp["thickness"]
    rect_mm(svg, side, gp["x_le"], gp["x_te"], zt, gp["z_underside"], "solid")
    rect_mm(svg, side, car["x_nose"], car["x_tail"], zt + 36, zt + 3, "car", 'rx="2"')
    svg.text(40, 300, "Side view", "l")
    svg.text(40, 660, "Top view", "l")
    mods = [("Inlet bell", G["inlet_bell"]), ("Settling", G["settling"]), ("Contraction", G["contraction"]), ("Test section", G["test_section"]), ("Diffuser", G["diffuser"]), ("Fans", G["fan"])]
    for i, (name, d) in enumerate(mods):
        x0, x1 = d["x0"], d["x0"] + d["length"]
        svg.hdim(side.X(x0), side.X(x1), 175, f"{d['length']}")
        svg.text(side.X((x0 + x1) / 2), 153 - (14 if name in ("Inlet bell", "Fans") else 0), name, "l", "middle")
    total = G["fan"]["x0"] + G["fan"]["length"] - G["inlet_bell"]["x0"]
    svg.hdim(side.X(G["inlet_bell"]["x0"]), side.X(G["fan"]["x0"] + G["fan"]["length"]), 112, f"Duct length {total:,}")
    sc, ts, di = G["settling"], G["test_section"], G["diffuser"]
    svg.text(side.X(sc["x0"] + 170), side.V(ax) - 6, f"H {sc['height']}", "d", "middle", True)
    svg.text(side.X(60), side.V(ax) + 4, f"H {ts['height']}", "d", "middle", True)
    svg.text(side.X(800), side.V(ax) - 6, f"Exit {di['outlet'][0]}×{di['outlet'][1]}", "d", "middle", True)
    svg.text(top.X(sc["x0"] + 170), top.V(0) - 8, f"W {sc['width']}", "d", "middle", True)
    svg.text(top.X(170), top.V(0) - 8, f"W {ts['width']}", "d", "middle", True)
    svg.text(top.X(800), top.V(0) - 8, f"Exit {di['outlet'][0]}×{di['outlet'][1]}", "d", "middle", True)
    cr, ar = ac.contraction_ratio(), ac.diffuser_geometry()["area_ratio"]
    for x, u in ((sc["x0"] + 170, UMAX / cr), (170, UMAX), (760, UMAX / ar)):
        svg.text(top.X(x), top.V(0) + 22, f"{u:.1f} m/s", "d", "middle", True)
    svg.text(side.X(-560), side.V(ax + 154.5) - 10, "Straw honeycomb + 2 screens", "n", "middle", True)
    svg.text(side.X(1016), side.V(ax + 120) - 10, f"{G['fan']['count']} × {G['fan']['size']} mm fans (one layer)", "n", "middle", True)
    svg.text(side.X(986), side.V(ax - 120) + 18, "Safety mesh", "n", "end", True)
    svg.text(side.X(168), side.V(gp["z_underside"]) + 30, "Ground plate + 1:43 car", "n", "middle", True)
    ca = G["clear_air"]
    svg.text(40, 850, f"← Inlet clearance ≥ {ca['intake_min']}", "l")
    svg.text(1360, 850, f"Exhaust clearance ≥ {ca['exhaust_min']} →", "l", "end")
    svg.text(700, 850, f"Duct {total:,} + clearance {ca['intake_min'] + ca['exhaust_min']:,} ≈ {(total + ca['intake_min'] + ca['exhaust_min'])/1000:.1f} m (about two desks long)", "l", "middle")
    svg.save("M1-airpath.svg")


# ---------------------------------------------------------------- M2
def fig_contraction():
    con = G["contraction"]
    L = con["length"]
    svg = Svg(1250, 760, "Mini contraction curve", "Mini tunnel contraction, fifth-order polynomial walls, to scale.")
    svg.header("Figure M2  Contraction wall curves (to scale)", "Top half: side walls (top view)   Bottom half: roof and floor (side view)   s from contraction inlet, mm")
    vw = View(110, 400, 1.35, 0, 0)
    svg.line(vw.X(-25), vw.V(0), vw.X(L + 30), vw.V(0), "cl")
    svg.poly([vw.P(s, con_half(s, "w")) for s in range(0, L + 1, 2)], "c1")
    svg.poly([vw.P(s, -con_half(s, "h")) for s in range(0, L + 1, 2)], "c2")
    for s in con["plan_table_s"]:
        w, h = 2 * con_half(s, "w"), 2 * con_half(s, "h")
        svg.line(vw.X(s), vw.V(w / 2), vw.X(s), vw.V(-h / 2), "guide")
        svg.text(vw.X(s), vw.V(w / 2) - 8, f"{w:.0f}", "d", "middle", True)
        svg.text(vw.X(s), vw.V(-h / 2) + 18, f"{h:.0f}", "d", "middle", True)
        svg.text(vw.X(s), vw.V(-154.5) + 52, f"{s}", "d", "middle")
    svg.text(vw.X(L / 2), vw.V(-154.5) + 72, "s (mm)", "n", "middle")
    svg.text(vw.X(-25), vw.V(-154.5) + 96, "Values: full width (top) and full height (bottom) of the air passage", "n")
    rx = 760
    svg.text(rx, 130, "Contraction wall profile", "l")
    svg.lines(rx, 156, ["h(s) = hᵢ − (hᵢ − hₑ)·(6t⁵ − 15t⁴ + 10t³)", f"t = s / L, L = {L}", "Slope = 0 and curvature = 0 at both ends → smooth joins"], "d", 19)
    for name, y, hi, he in (("Side walls", 240, con["inlet"][0], con["exit"][0]), ("Roof/floor", 300, con["inlet"][1], con["exit"][1])):
        smax = max(abs(ac.contraction_wall_slope(s, hi, he, L)) for s in range(L + 1))
        kmax = max(abs(ac.contraction_wall_curvature(s, hi, he, L)) for s in range(L + 1))
        svg.lines(rx, y, [f"{name}: max angle {math.degrees(math.atan(smax)):.1f}°, min bend radius {1/kmax:.0f} mm"], "d")
    svg.text(rx, 360, "Construction", "l")
    svg.lines(rx, 386, ["Each wall bends one way only: 0.5–1 mm PET/PC sheet", "Bent over plywood ribs at these stations, located by 4 spines", "Seal the four corners from outside (hot glue or tape)",
                        f"Exit step ≤ {con['exit_step_max']} mm, backward-facing only"], "d", 19)
    svg.save("M2-contraction.svg")


# ---------------------------------------------------------------- M3
def fig_test_section():
    svg = Svg(1400, 1240, "Mini test section layout", "Mini test section, side and top views: ground plate, car, Pitot tube, static taps, survey points, balance box, car hatch.")
    svg.header("Figure M3  Test section layout (to scale)", "Top: side view (from −y)   Bottom: top view (+y up)   x from contraction exit; z from test-section floor; mm")
    s = 2.6
    side = View(90, 150 + 140 * s, s, -25, 0)
    top = View(90, 700 + 95 * s, s, -25, 0)
    ts, gp, car, pr = G["test_section"], G["ground_plate"], G["car"], G["probes"]
    zt = gp["z_underside"] + gp["thickness"]
    ticks = sorted({0, G["pressure_taps"]["entrance_ring"]["x"], gp["x_le"], pr["pitot_nose"]["x"], pr["fog_outlet"]["x_approx"],
                    car["x_nose"], car["x_tail"], gp["x_te"], ts["length"]} | set(ts["hatch"]["x"]))
    ry = 118
    svg.line(side.X(0), ry, side.X(ts["length"]), ry, "axis")
    for i, x in enumerate(ticks):
        svg.line(side.X(x), ry - 5, side.X(x), ry + 5, "axis")
        svg.text(side.X(x), ry - 9 - (12 if i % 2 else 0), f"{x}", "d", "middle")
        svg.line(side.X(x), ry + 6, side.X(x), top.V(-92), "guide")
    svg.text(side.X(-25), ry + 4, "x", "l")
    # side view shell
    rect_mm(svg, side, 0, ts["length"], 0, -ts["floor_t"], "solid")
    svg.line(side.X(0), side.V(ts["height"]), side.X(ts["length"]), side.V(ts["height"]), "shell0", 'style="stroke-width:3"')
    svg.text(side.X(3), side.V(ts["height"]) - 10, "Roof finger-jointed to the walls, solvent-welded", "n", "start", True)
    for z in (0, ts["height"]):
        svg.line(side.X(-25), side.V(z), side.X(0), side.V(z), "shell0")
    k = (G["diffuser"]["outlet"][1] - ts["height"]) / 2 / G["diffuser"]["length"]
    svg.line(side.X(ts["length"]), side.V(ts["height"]), side.X(ts["length"] + 24), side.V(ts["height"] + 24 * k), "shell0")
    svg.line(side.X(ts["length"]), side.V(0), side.X(ts["length"] + 24), side.V(-24 * k), "shell0")
    xr = G["pressure_taps"]["entrance_ring"]["x"]
    for z in (0, ts["height"]):
        svg.circle(side.X(xr), side.V(z), 4, "shell", 'style="fill:#187c91"')
    svg.text(side.X(xr) + 6, side.V(ts["height"]) + 16, "Entrance static ring ×4", "n", "start", True)
    cr = G["cradle"]
    ops = [(cr["front_x"], gp["wheel_openings"]["front_x_by_y"]), (cr["rear_post_x"], gp["wheel_openings"]["rear_x_by_y"])]
    xf = gp["x_te"] - gp["flap_l"]
    xs = [gp["x_le"]] + sum([[a - o[0] / 2, a + o[0] / 2] for a, o in ops], []) + [xf]
    for a, b in zip(xs[::2], xs[1::2]):
        rect_mm(svg, side, a, b, zt, gp["z_underside"], "solid")
    svg.line(side.X(xf), side.V(zt - 1.5), side.X(gp["x_te"]), side.V(zt - 4), "shell0", 'style="stroke-width:3"')
    svg.text(side.X(gp["x_te"] + 1), side.V(zt - 5) + 4, "Flap (printed with the plate)", "n", "start", True)
    svg.text(side.X(gp["x_le"]) - 4, side.V(zt) - 8, "4:1 elliptic leading edge", "n", "end", True)
    w, post = G["wheel_wells"], G["post"]
    zf = gp["z_underside"] - w["depth_max"]
    for a, o in ops:
        rect_mm(svg, side, a - o[0] / 2 - 3, a + o[0] / 2 + 3, gp["z_underside"], zf, "shell")
        rect_mm(svg, side, a - post["shroud_tube_d"] / 2, a + post["shroud_tube_d"] / 2, zf, 0, "shell")
        svg.line(side.X(a), side.V(zf + 3), side.X(a), side.V(-40), "dark", 'style="stroke-width:3;stroke:#4b5563"')
    bb = G["balance_box"]
    rect_mm(svg, side, bb["x"][0], bb["x"][1], -ts["floor_t"], -40, "pc", 'style="fill:#eef6f9"')
    svg.text(side.X(sum(bb["x"]) / 2), side.V(-26), f"Balance box {bb['x'][1]-bb['x'][0]}×{bb['y'][1]-bb['y'][0]}×{bb['depth']} (see figure M4)", "l", "middle", True)
    hx = ts["hatch"]["x"]
    rect_mm(svg, side, hx[0] - 12, hx[1] + 12, ts["height"] + 6.5, ts["height"] + 3.5, "pc", 'style="fill:#dbeafe"')
    svg.text(side.X(sum(hx) / 2), side.V(ts["height"] + 6.5) - 8, f"Car hatch x {hx[0]}–{hx[1]} (suction holds it shut; lifting it stops the fans)", "n", "middle", True)
    # car
    rect_mm(svg, side, car["x_nose"], car["x_tail"], zt + 3.3 + 30, zt + 3.3, "car", 'rx="12"')
    R = car["tyre_d_planning"] / 2
    for a in car["axle_x"]:
        svg.circle(side.X(a), side.V(zt - 0.8 + R), R * s, "dark")
    svg.text(side.X((car["x_nose"] + car["x_tail"]) / 2), side.V(zt + 22), f"1:43 car {car['length']} (schematic)", "l", "middle", True)
    # pitot
    p = pr["pitot_nose"]
    zp = zt + p["z_above_plate"]
    svg.line(side.X(p["x"]), side.V(zp), side.X(p["x"] + 16), side.V(zp), "dark", 'style="stroke-width:4;stroke:#1f2937"')
    svg.line(side.X(p["x"] + 16), side.V(zp), side.X(p["x"] + 16), side.V(ts["height"]), "dark", 'style="stroke-width:4;stroke:#1f2937"')
    svg.text(side.X(p["x"]) - 6, side.V(zp) + 4, f"Pitot Ø{p['tube_d']}", "l", "end", True)
    taps = G["pressure_taps"]
    for x in taps["side_wall_taps"]["x"]:
        svg.circle(side.X(x), side.V(taps["side_wall_taps"]["z"]), 4, "shell")
    svg.text(side.X(taps["side_wall_taps"]["x"][-1]) + 8, side.V(taps["side_wall_taps"]["z"]) + 4, "Side-wall taps Ø1 (−y side)", "n", "start", True)
    xd = side.X(ts["length"]) + 70
    svg.vdim(xd, side.V(0), side.V(gp["z_underside"]), f"Under plate {gp['z_underside']}")
    svg.vdim(xd, side.V(zt), side.V(zp), f"{p['z_above_plate']} (Pitot above plate)")
    svg.vdim(xd + 200, side.V(0), side.V(ts["height"]), f"{ts['height']}")
    svg.text(xd + 4, side.V(zt) - 2, f"Plate {gp['thickness']}", "d", "start", True)
    svg.hdim(side.X(car["x_tail"]), side.X(ts["length"]), side.V(108), f"Near wake {ts['length'] - car['x_tail']}")
    svg.text(side.X(-24), side.V(-34), f"Well depth ≤ {w['depth_max']}; shroud Ø{post['shroud_tube_d']}; post Ø{post['bare_size_w_by_len'][0]}", "n")
    # top view
    hw = ts["width"] / 2
    for sgn in (1, -1):
        svg.line(top.X(-25), top.V(sgn * hw), top.X(ts["length"]), top.V(sgn * hw), "shell0", 'style="stroke-width:3"')
        kd = (G["diffuser"]["outlet"][0] - ts["width"]) / 2 / G["diffuser"]["length"]
        svg.line(top.X(ts["length"]), top.V(sgn * hw), top.X(ts["length"] + 24), top.V(sgn * (hw + 24 * kd)), "shell0")
        svg.circle(top.X(xr), top.V(sgn * hw), 4, "shell", 'style="fill:#187c91"')
    rect_mm(svg, top, gp["x_le"], gp["x_te"], hw, -hw, "pc", 'style="fill:#eef2f6;stroke-width:1"')
    rect_mm(svg, top, car["x_nose"], car["x_tail"], 22, -22, "car", 'rx="14"')
    for a, o in ops:
        for sgn in (1, -1):
            rect_mm(svg, top, a - o[0] / 2, a + o[0] / 2, sgn * cr["centre_y"] + o[1] / 2, sgn * cr["centre_y"] - o[1] / 2, "shell", 'style="fill:#ffffff"')
    svg.text(top.X((car["x_nose"] + car["x_tail"]) / 2), top.V(0) + 4, "Car (schematic)", "l", "middle", True)
    svg.text(top.X(car["x_tail"]) + 6, top.V(-car["track"] / 2) + 30, f"Openings: front {ops[0][1][0]}×{ops[0][1][1]}, rear {ops[1][1][0]}×{ops[1][1][1]} (figure M10)", "n", "start", True)
    svg.circle(top.X(p["x"]), top.V(p["y"]), 4, "dark")
    svg.line(top.X(p["x"]), top.V(p["y"]), top.X(p["x"] + 16), top.V(p["y"]), "dark", 'style="stroke-width:4;stroke:#1f2937"')
    svg.text(top.X(p["x"]) - 6, top.V(p["y"]) + 4, f"Pitot y = +{p['y']}", "l", "end", True)
    fx = pr["fog_outlet"]["x_approx"]
    svg.line(top.X(fx - 25), top.V(-30), top.X(fx), top.V(-30), "tbd", 'marker-end="url(#o)"')
    svg.text(top.X(fx - 27), top.V(-30) + 4, "Smoke outlet (optional)", "w", "end", True)
    for xs_ in G["survey"]["stations_x"]:
        for y in G["survey"]["holes_y"]:
            svg.circle(top.X(xs_), top.V(y), 3.5, "shell", 'style="fill:#ffffff"')
    svg.text(top.X(G["survey"]["stations_x"][1]) + 8, top.V(G["survey"]["holes_y"][-1]) - 6, "Survey roof holes ×5 per station (pitch 21)", "n", "start", True)
    for x in taps["side_wall_taps"]["x"]:
        svg.circle(top.X(x), top.V(-hw), 4, "shell")
    svg.vdim(top.X(ts["length"]) + 70, top.V(hw), top.V(-hw), f"{ts['width']}")
    svg.text(top.X(-24), top.V(hw) - 10, "+y (left, looking downstream)", "n")
    sh = G["survey"]["heights_above_plate"]
    svg.text(32, 1196, f"Panels: {ts['side_wall_t']} mm clear acrylic, laser-cut (roof deflection below {ac.strip_deflection_mm(ac.depression_at_ts(UMAX), ts['width'], ts['roof_t_min']):.2f} mm at {UMAX} m/s)", "n")
    svg.text(32, 1216, f"Flow survey: car removed, at x = {G['survey']['stations_x'][0]} and {G['survey']['stations_x'][1]}, z above plate = {', '.join(map(str, sh))} (50 points)", "n")
    svg.save("M3-test-section.svg")


# ---------------------------------------------------------------- M4
def fig_saddle_balance():
    svg = Svg(1400, 1180, "Wheel saddles and balance", "Top: one wheel's V-saddle cross-section (to scale); bottom: balance box and two-load-cell series balance (schematic).")
    svg.header("Figure M4  Front V-saddle and balance (section)", "Top half to scale (one front wheel, side view); bottom half schematic, not to scale   mm")
    s = 11.0
    vw = View(80, 110 + 46 * s, s, -26, 0)
    gp, w, post, car = G["ground_plate"], G["wheel_wells"], G["post"], G["car"]
    zt = gp["z_underside"] + gp["thickness"]
    ow = gp["wheel_openings"]["front_x_by_y"][0]
    R = car["tyre_d_planning"] / 2
    phi = math.radians(G["cradle"]["contact_angle_deg"])
    zc_contact = zt - 0.3
    zc = zc_contact + R * math.cos(phi)
    xc = R * math.sin(phi)
    sink = mc.saddle()["sink_mm"]
    for x0, x1 in ((-26, -ow / 2), (ow / 2, 26)):
        rect_mm(svg, vw, x0, x1, zt, gp["z_underside"], "solid")
    rect_mm(svg, vw, -26, 26, 46, zt + 3.3, "car")
    svg.circle(vw.X(0), vw.V(zc), R * s, "dark", 'style="fill:#4b5563;opacity:0.85"')
    svg.text(vw.X(0), vw.V(zc) + 5, f"Tyre Ø{car['tyre_d_planning']}", "l", "middle", extra='style="fill:#ffffff"')
    t = math.tan(phi)
    xe = 4.5
    xw = ow / 2 + 3
    ze = zc_contact + (xe - xc) * t
    zb = zc_contact - 6
    pts = [(-xe, ze), (-xc, zc_contact), (0, zc_contact - xc * t), (xc, zc_contact), (xe, ze), (xe, zb), (-xe, zb)]
    svg.poly([vw.P(x, z) for x, z in pts], "shell", True, 'style="fill:#cbd5df"')
    for sx in (-xc, xc):
        svg.circle(vw.X(sx), vw.V(zc_contact), 4, "shell", 'style="fill:#7c3aed"')
        svg.line(vw.X(sx), vw.V(zc_contact), vw.X(0), vw.V(zc), "guide", 'style="stroke:#7c3aed;stroke-width:1.5;stroke-dasharray:6 4"')
    zf = gp["z_underside"] - w["depth_max"]
    svg.path(f"M{vw.X(-xw):.1f},{vw.V(gp['z_underside']):.1f} L{vw.X(-xw):.1f},{vw.V(zf):.1f} L{vw.X(-post['shroud_tube_d']/2):.1f},{vw.V(zf):.1f} "
             f"M{vw.X(post['shroud_tube_d']/2):.1f},{vw.V(zf):.1f} L{vw.X(xw):.1f},{vw.V(zf):.1f} L{vw.X(xw):.1f},{vw.V(gp['z_underside']):.1f}", "shell0", 'style="stroke-width:2.5"')
    d5 = post["shroud_tube_d"] / 2
    rect_mm(svg, vw, -d5, -d5 + 0.5, zf, 0, "solid")
    rect_mm(svg, vw, d5 - 0.5, d5, zf, 0, "solid")
    d3 = post["bare_size_w_by_len"][0] / 2
    rect_mm(svg, vw, -d3, d3, zb, -5, "solid", 'style="fill:#94a3b8"')
    rect_mm(svg, vw, -26, -d5 - 0.5, 0, -G["test_section"]["floor_t"], "solid")
    rect_mm(svg, vw, d5 + 0.5, 26, 0, -G["test_section"]["floor_t"], "solid")
    xd = vw.X(26) + 14
    svg.vdim(xd, vw.V(0), vw.V(gp["z_underside"]), f"Under plate {gp['z_underside']}")
    svg.vdim(xd + 110, vw.V(zf), vw.V(gp["z_underside"]), f"Well ≤ {w['depth_max']}")
    svg.vdim(xd + 110, vw.V(0), vw.V(zf), f"Shroud {zf}")
    svg.text(xd + 4, vw.V(zt) - 2, f"Plate {gp['thickness']}", "d", "start", True)
    svg.text(vw.X(-xw) - 6, vw.V(zb + 1), "V-saddle", "l", "end", True)
    svg.text(vw.X(-xw) - 6, vw.V(zf + 5), "Closed wheel well", "l", "end", True)
    svg.text(vw.X(-d5) - 6, vw.V(4), f"Shroud tube Ø{post['shroud_tube_d']} (fixed to tunnel)", "n", "end", True)
    svg.text(vw.X(d3) + 8, vw.V(-3), f"Post Ø{post['bare_size_w_by_len'][0]} (part of balance)", "n", "start", True)
    nx = 860
    svg.text(nx, 140, "Saddle geometry", "l")
    svg.lines(nx, 166, [f"Contact faces at {G['cradle']['contact_angle_deg']}° to horizontal (forces at {G['cradle']['contact_angle_deg']}° to vertical)",
                        f"Push-out condition: horizontal force / front-axle load = tan φ = {mc.saddle()['liftoff']:.2f}",
                        f"Tyre bottom {sink:.2f} mm below the contact points",
                        "Rule: contacts below plate top; heights set once with the post nuts",
                        "Saddles and rear pads 3D-printed (PETG)"], "d", 20)
    svg.lines(nx, 290, [f"Open: ride height drops about {sink:.1f} mm", f"(1:43 ride height about {min(car['ride_height'])} mm, about {sink/min(car['ride_height'])*100:.0f}%)",
                        "Record the actual ride height"], "w", 19)
    # lower schematic
    y0 = 700
    svg.line(40, y0 - 14, 1360, y0 - 14, "guide")
    svg.text(40, y0 + 6, "Schematic, not to scale: below the test-section floor", "w")
    bx0, bx1, by0, by1 = 140, 720, y0 + 40, y0 + 340
    bb, bal = G["balance_box"], G["balance"]
    svg.path(f"M{bx0},{by0} L{bx0},{by1} L{bx1},{by1} L{bx1},{by0}", "shell0", 'style="stroke-width:4"')
    svg.rect(bx0 - 4, by0 - 6, bx1 - bx0 + 8, 6, "solid")
    svg.text(bx1 + 12, by0 + 18, f"Balance box {bb['x'][1]-bb['x'][0]}×{bb['y'][1]-bb['y'][0]}×{bb['depth']} (walls are the test-section side panels, {G['test_section']['side_wall_t']} mm acrylic)", "l")
    svg.text(bx1 + 12, by0 + 40, "Open to the test section only through the post openings in the floor; no vent tube", "n")
    svg.rect(bx0, by1 - 12, bx1 - bx0, 12, "solid", 'style="fill:#d6c3a1"')
    svg.text(bx1 + 12, by1 - 2, "Floor = removable tray; the whole balance is bolted to it", "n")
    svg.circle(bx1, by0 + 150, 6, "shell")
    svg.text(bx1 + 12, by0 + 154, "Cable hole (hot-glue sealed) → HX711 ×2 outside", "n")
    for fx in (bx0 + 30, bx1 - 30):
        svg.rect(fx - 6, by1, 12, 22, "dark")
    svg.text(bx1 - 20, by1 + 52, "M6 levelling feet ×4 (in the cradle under the tray)", "n")
    # posts and frame
    for px in (330, 560):
        svg.line(px, by0 - 30, px, by0 + 70, "dark", 'style="stroke-width:5;stroke:#94a3b8"')
    svg.text(568, by0 - 18, "Posts ×4", "n")
    svg.rect(250, by0 + 70, 380, 14, "solid", 'style="fill:#d6c3a1"')
    svg.text(bx1 + 12, by0 + 82, "Frame plate: two glued 3 mm plywood layers, the same for every car", "n")
    # vertical cell lying flat, free end (left) carries the frame through a spacer
    svg.rect(300, by0 + 84, 40, 12, "shell", 'style="fill:#f59e0b"')
    svg.rect(300, by0 + 96, 300, 20, "shell", 'style="fill:#fde68a"')
    svg.text(450, by0 + 111, f"Vertical load cell {bal['vertical_cell']['capacity_kg']:.0f} kg (lies flat)", "n", "middle")
    # corner bracket at the fixed end, drag cell standing under it
    svg.path(f"M540,{by0 + 116} L620,{by0 + 116} L620,{by0 + 150} L600,{by0 + 150} L600,{by0 + 128} L540,{by0 + 128} Z", "shell", 'style="fill:#f59e0b"')
    svg.text(535, by0 + 146, "Corner bracket (steel angle)", "n", "end")
    svg.rect(580, by0 + 150, 20, 110, "shell", 'style="fill:#fde68a"')
    svg.text(572, by0 + 200, f"Drag load cell {int(bal['drag_cell']['capacity_kg']*1000)} g (stands up)", "n", "end")
    svg.text(572, by0 + 218, "senses fore-aft", "n", "end")
    svg.rect(552, by0 + 246, 28, 18, "shell", 'style="fill:#f59e0b"')
    svg.rect(220, by1 - 26, 440, 14, "solid", 'style="fill:#d6c3a1"')
    svg.text(400, by1 - 30, "Balance base plate", "n")
    # down-stop screw under the frame's free end
    svg.rect(262, by0 + 100, 22, by1 - 26 - by0 - 100, "shell", 'style="fill:#f59e0b"')
    svg.rect(259, by0 + 88, 28, 6, "dark")
    svg.text(256, by0 + 140, f"Down-stop M4 screw ({bal['stops']['gap_mm']} mm gap)", "n", "end")
    svg.text(bx0 + 8, by1 + 80, "Load path: car → saddles and pads → posts → frame → vertical cell → corner bracket → drag cell → base → tray", "n")
    svg.rect(60, by1 + 22, 1280, 12, "solid", 'style="fill:url(#hatch)"')
    svg.text(70, by1 + 18, "Desk", "n")
    ds = mc.drag_stage()
    st = bal["stops"]
    svg.lines(960, by0 + 186, [f"Stops: drag {st['drag_N']} N, vertical {st['vertical_kg']} kg", f"Moving mass ≤ {bal['moving_mass_max_kg']} kg",
                               f"Drag-direction natural frequency about {ds['f_Hz']:.0f} Hz", "The drag cell carries all the drag (no slide)", "Needs a 2 × 2 crosstalk calibration",
                               f"Fore-aft stops: fork + 2 M3 screws ({st['gap_mm']} mm gap)"], "n", 18)
    svg.save("M4-saddle-and-balance.svg")


# ---------------------------------------------------------------- M5
def fig_wiring():
    fan = G["fan"]
    svg = Svg(1400, 960, "Arduino Uno wiring", f"Uno driving {fan['count']} 2-wire fans through 1 4-channel MOSFET board, plus 2 × HX711 (drag, vertical), two BMP280s (speed), safety switches and optional outputs.")
    svg.header("Figure M5  Arduino Uno wiring", "Red: 12 V   Black: GND   Blue: signal   Green: I²C   All grounds common; never power the fans from the Uno")
    ux, uy, uw, uh = 600, 150, 240, 600
    svg.rect(ux, uy, uw, uh, "shell", 'rx="10" style="fill:#e0f2fe"')
    svg.text(ux + uw / 2, uy + 30, "Arduino Uno R3", "t", "middle")
    ly = {"D9": 305, "D2": 560, "D8": 600}
    right = ["D4", "D5", "D6", "D7", "D11", "D12", "A4", "A5"]
    ry = {p_: uy + 70 + i * 55 for i, p_ in enumerate(right)}
    for p_, y in ly.items():
        svg.text(ux + 12, y + 4, p_, "l")
    for p_, y in ry.items():
        svg.text(ux + uw - 12, y + 4, p_, "l", "end")
    svg.text(ux + uw / 2, uy + uh - 40, "5V / GND → sensors", "n", "middle")
    svg.text(ux + uw / 2, uy + uh - 20, "USB → laptop (power + CSV)", "n", "middle")
    red = 'style="stroke:#dc2626;stroke-width:3"'
    blk = 'style="stroke:#111827;stroke-width:3"'
    blu = 'style="stroke:#2563eb;stroke-width:2"'
    grn = 'style="stroke:#16a34a;stroke-width:2.5"'
    # power chain
    svg.rect(40, 120, 150, 60, "solid", 'rx="6"')
    svg.text(115, 148, "12 V supply", "l", "middle")
    svg.text(115, 166, f"≥ {G['electronics']['psu']['current_a_min']} A (old ATX is fine)", "n", "middle")
    svg.rect(220, 130, 80, 40, "shell", 'rx="6" style="fill:#fee2e2"')
    svg.text(260, 155, f"Fuse {G['electronics']['fuse_a']} A", "n", "middle")
    svg.rect(330, 130, 120, 40, "shell", 'rx="6" style="fill:#fecaca"')
    svg.text(390, 155, "Emergency stop", "l", "middle")
    svg.line(190, 150, 220, 150, "thin", red)
    svg.line(300, 150, 330, 150, "thin", red)
    svg.line(450, 150, 460, 150, "thin", red)
    fy = 250
    svg.rect(60, fy, 220, 120, "shell", 'rx="8"')
    for k in range(fan["parallel"]):
        svg.circle(87 + k * 55, fy + 35, 22, "thin")
    svg.text(170, fy + 80, f"{fan['parallel']} × QFR1212GHE (one layer)", "l", "middle")
    svg.text(170, fy + 102, f"red → {G['electronics']['fan_fuse_a']} A fuse · black → board", "n", "middle")
    svg.line(280, fy + 15, 460, fy + 15, "thin", red)
    svg.line(280, fy + 60, 320, fy + 60, "thin", blk)
    svg.rect(320, fy + 40, 110, 50, "shell", 'rx="6" style="fill:#ede9fe"')
    svg.text(375, fy + 61, "MOSFET board", "n", "middle")
    svg.text(375, fy + 80, "4 ch, 1 per fan", "n", "middle")
    svg.line(430, fy + 55, 440, fy + 55, "thin", blu)
    svg.path(f"M320,{fy + 82} L300,{fy + 82} L300,{fy + 135} L40,{fy + 135} L40,800", "thin", blk)
    svg.line(460, 150, 460, fy + 15, "thin", red)
    svg.text(468, 200, "12 V", "n")
    svg.line(440, ly["D9"], ux, ly["D9"], "thin", blu)
    svg.text(592, ly["D9"] - 6, f"PWM → {fan['count']} fans", "n", "end")
    svg.line(480, ly["D2"], ux, ly["D2"], "thin", blu)
    svg.text(592, ly["D2"] - 6, "Optional: optical rpm → D2", "n", "end")
    svg.lines(60, 420, ["SS34 across each fan (stripe to red)", "1000 µF / 25 V on the 12 V supply", "(before the boards, never across a fan)", "Opto inputs: off during Uno reset",
                        "All 4 opto inputs are on D9:", "measure the total; if over 20 mA,", "add a transistor buffer"], "n", 20)
    svg.rect(470, 640, 110, 40, "shell", 'rx="6"')
    svg.text(525, 665, "Hatch safety switch", "n", "middle")
    svg.path(f"M525,640 L525,{ly['D8']} L{ux},{ly['D8']}", "thin", blu)
    svg.line(40, 800, 860, 800, "thin", blk)
    svg.text(70, 790, "GND: 12 V supply GND, fan GND and Uno GND joined (common ground)", "n")
    svg.text(70, 822, "E-stop cuts the 12 V in hardware, independent of the Uno code", "w")
    # right side devices
    dx = 940
    for name, sub, a, b in (("HX711 (drag)", "→ 100 g load cell", "D4", "D5"), ("HX711 (vertical)", "→ 1 kg load cell", "D6", "D7")):
        svg.rect(dx, ry[a] - 22, 210, 82, "shell", 'rx="6" style="fill:#fef9c3"')
        svg.text(dx + 105, ry[a] + 4, name, "l", "middle")
        svg.text(dx + 105, ry[a] + 24, f"DT={a}  SCK={b}", "n", "middle")
        svg.text(dx + 105, ry[a] + 44, sub, "n", "middle")
        svg.line(ux + uw, ry[a], dx, ry[a], "thin", blu)
        svg.line(ux + uw, ry[b], dx, ry[b], "thin", blu)
    for p_, label in (("D11", "MOSFET → mister (optional)"), ("D12", "MOSFET → 12 V LED strip (optional)")):
        svg.line(ux + uw, ry[p_], dx, ry[p_], "thin", blu)
        svg.text(dx + 8, ry[p_] + 4, label, "n")
    bx_sda, bx_scl = 880, 900
    svg.path(f"M{ux+uw},{ry['A4']} L{bx_sda},{ry['A4']} L{bx_sda},{ry['A4']+250}", "thin", grn)
    svg.path(f"M{ux+uw},{ry['A5']} L{bx_scl},{ry['A5']} L{bx_scl},{ry['A4']+250}", "thin", grn)
    svg.text(bx_sda - 4, ry["A4"] - 6, "SDA", "n", "end")
    svg.text(bx_scl + 4, ry["A5"] - 6, "SCL", "n")
    for i, (name, sub) in enumerate((("BMP280 × 2 (speed sensor)", "I²C 0x76 low side, 0x77 high side"), ("LCD 1602 (optional)", "I²C 0x27 · shows speed and force"))):
        y = ry["A5"] + 50 + i * 100
        svg.rect(dx, y, 240, 70, "shell", 'rx="6" style="fill:#dcfce7"')
        svg.text(dx + 120, y + 28, name, "l", "middle")
        svg.text(dx + 120, y + 50, sub, "n", "middle")
        svg.line(bx_sda, y + 22, dx, y + 22, "thin", grn)
        svg.line(bx_scl, y + 46, dx, y + 46, "thin", grn)
    y = ry["A5"] + 50
    svg.lines(dx + 250, y + 10, ["Use 5 V-capable modules", "(regulator + level shifter)", "Tubing: see figure M7", "Zero before every fan start"], "n", 18)
    svg.text(40, 880, "D9 = Timer1 OC1A; D10 shares Timer1, leave it free; D13 on-board status LED", "n")
    svg.text(40, 906, 'Code: read q → PID sets PWM for constant speed; auto run "zero → ramp → settle 60 s → record 30 s → stop → re-zero"; CSV over USB to laptop', "n")
    svg.save("M5-uno-wiring.svg")


# ---------------------------------------------------------------- M6
def fig_fan_curve():
    n = G["fan"]["count"]
    svg = Svg(1240, 640, "Fan and system curves", f"Estimated curves of {n} × 120 mm fans (one layer, in parallel) at different PWM and where they meet the mini tunnel's system curve.")
    svg.header("Figure M6  Fan array vs tunnel system curve (estimate)", f"Purple: {n} × QFR1212GHE in parallel, datasheet P-Q curve   Blue: pressure the tunnel needs")
    x0, y0, w, h = 90, 560, 700, 440
    qmax, pmax = 1800, 360
    X = lambda q: x0 + q / qmax * w
    Y = lambda p: y0 - p / pmax * h
    for q in range(0, qmax + 1, 300):
        svg.line(X(q), y0, X(q), y0 - h, "grid")
        svg.text(X(q), y0 + 18, f"{q:,}", "d", "middle")
    for p in range(0, pmax + 1, 60):
        svg.line(x0, Y(p), x0 + w, Y(p), "grid")
        svg.text(x0 - 8, Y(p) + 4, f"{p}", "d", "end")
    svg.line(x0, y0, x0 + w, y0, "axis")
    svg.line(x0, y0, x0, y0 - h, "axis")
    svg.text(x0 + w / 2, y0 + 40, "Flow Q (m³/h)", "l", "middle")
    svg.text(x0 - 60, y0 - h - 14, "Δp (Pa)", "l")
    pts = []
    for i in range(0, 101):
        Q = qmax * i / 100
        U = Q / 3600 / ac.ts_area_m2()
        dp = mc.system_dp(U)
        if dp <= pmax:
            pts.append((X(Q), Y(dp)))
    svg.poly(pts, "c1")
    for d in (1.0, 0.8, 0.6, 0.4):
        curve = []
        for i in range(0, 121):
            p_ = pmax * i / 120
            Q = mc.fan_array_flow(p_, d)
            if Q <= 0:
                break
            curve.append((X(min(Q, qmax)), Y(p_)))
        svg.poly(curve, "c2")
        op = mc.operating_point(d)
        svg.circle(X(op["Q_m3h"]), Y(op["dp"]), 5, "shell", 'style="fill:#187c91"')
        svg.text(X(op["Q_m3h"]) + 8, Y(op["dp"]) - 8, f"PWM {d*100:.0f}% → {op['U']:.1f} m/s", "d", "start", True)
    margin = (mc.operating_point(1.0)["U"] / UMAX - 1) * 100
    rx = 850
    svg.text(rx, 130, "How to read it", "l")
    svg.lines(rx, 156, ["Purple: fan pressure (slower → lower left)", "Blue: pressure the tunnel needs at each flow", "Crossing: the speed the tunnel will actually run",
                        "", f"5 m/s needs about {mc.duty_for(5)*100:.0f}% PWM", f"10 m/s needs about {mc.duty_for(10)*100:.0f}% PWM (class demo)",
                        f"{UMAX} m/s needs about {mc.duty_for(UMAX)*100:.0f}% PWM", "", "PWM is only a starting point: the Arduino reads",
                        "the pressure and its PID trims to the target", "", "The system loss is an estimate:", f"top speed is only about {margin:.0f}% over {UMAX} m/s;",
                        "if short, switch to 4 × PFC1212DE;", "sweep PWM once after building to measure them"], "d", 21)
    svg.save("M6-fan-curve.svg")


# ---------------------------------------------------------------- M7
def fig_speed_sensors():
    ss = G["electronics"]["speed_sensor"]
    B_ = ss["barometer_pair"]
    e = mc.baro_pair_error_pa()
    red = 'style="stroke:#dc2626;stroke-width:3;fill:none"'
    blu = 'style="stroke:#2563eb;stroke-width:3;fill:none"'
    grn = 'style="stroke:#16a34a;stroke-width:2.5;fill:none"'
    svg = Svg(1400, 900, "Speed sensor (barometers)", "Two BMP280s, each sealed in a film canister and wrapped together in foam on the electronics board; red tube to the settling-chamber ring, blue to the test-section entrance ring, no tees.")
    svg.header("Figure M7  Speed sensor: two BMP280 barometers (no tees)",
               "Red: settling-chamber ring → high canister (0x77)   Blue: test-section entrance ring → low canister (0x76)   Two straight, equal-length tubes, no tees")
    # tunnel (schematic)
    svg.rect(60, 170, 200, 150, "shell")
    svg.text(160, 250, "Settling", "l", "middle")
    svg.line(260, 170, 330, 210, "shell0")
    svg.line(260, 320, 330, 280, "shell0")
    svg.rect(330, 210, 170, 70, "pc")
    svg.text(415, 250, "Test section", "l", "middle")
    for x_ in (130, 190):
        svg.circle(x_, 320, 5, "shell", 'style="fill:#dc2626"')
    svg.text(160, 160, "Static ring ×4 (x = −420)", "n", "middle")
    for x_ in (360, 390):
        svg.circle(x_, 280, 5, "shell", 'style="fill:#2563eb"')
    svg.text(415, 200, "Static ring ×4 (x = 30)", "n", "middle")
    svg.path("M160,320 L160,440 L560,440", "thin", red)
    svg.path("M375,280 L375,500 L560,500", "thin", blu)
    # electronics board
    svg.rect(540, 380, 470, 220, "shell", 'rx="8" style="fill:#f5efe3"')
    svg.text(560, 404, "Electronics board (H5)", "l")
    for yy in (440, 500):
        svg.rect(556, yy - 8, 24, 16, "solid")
    svg.text(556, 625, "Quick-connects (unplug to carry)", "n")
    svg.path("M580,440 L700,440 L700,460", "thin", red)
    svg.path("M580,500 L640,500 L640,420 L790,420 L790,460", "thin", blu)
    svg.rect(660, 450, 190, 130, "tbdf", 'rx="10"')
    svg.text(755, 596, "Foam around both → same temperature", "n", "middle")
    for cx_, lab in ((700, "High 0x77"), (790, "Low 0x76")):
        svg.rect(cx_ - 32, 468, 64, 96, "shell", 'rx="10"')
        svg.rect(cx_ - 20, 500, 40, 24, "solid")
        svg.text(cx_, 545, lab, "n", "middle")
    svg.rect(900, 450, 90, 60, "shell", 'rx="6" style="fill:#e0f2fe"')
    svg.text(945, 485, "Uno", "l", "middle")
    svg.path("M822,530 L870,530 L870,480 L900,480", "thin", grn)
    svg.text(945, 530, "I²C (A4/A5)", "n", "middle")
    # one canister, section
    rx = 1010
    svg.text(rx, 140, "One canister (section)", "l")
    svg.rect(rx + 30, 190, 110, 150, "shell", 'rx="12"')
    svg.rect(rx + 55, 255, 60, 30, "solid")
    svg.text(rx + 85, 275, "BMP280", "n", "middle")
    svg.rect(rx + 78, 168, 14, 22, "solid")
    svg.text(rx + 100, 182, "Barb", "n")
    svg.line(rx + 85, 340, rx + 85, 380, "thin", 'style="stroke:#111827;stroke-width:2"')
    svg.circle(rx + 85, 343, 6, "dark")
    svg.lines(rx + 150, 210, ["Film canister (35 mm)", "One barb only", "BMP280 module (5 V-capable)", "Seal the cable hole with hot glue"], "n", 18)
    svg.lines(60, 660, [f"After zeroing about ±{e:.1f} Pa (noise averaged {B_['average_s']:.0f} s + {B_['run_temp_drift_k']} K temperature difference)",
                        f"→ speed error ±{mc.speed_error(12)*100:.1f}% at 12 m/s, about ±{mc.speed_error(5)*100:.1f}% at 5 m/s",
                        f"Factory offset between the two about ±{B_['offset_between_sensors_pa']} Pa: always zero before starting the fans", "Also gives room pressure and temperature (for air density)"], "n", 20)
    svg.lines(720, 660, ["Tubes about 0.5 m, equal length; normally on the wall rings for speed control",
                         "Calibrate k: at one PWM read the wall rings, then swap both tubes to the Pitot tube and read again;",
                         "k = q Pitot ÷ Δp rings; repeat at 3 PWM settings",
                         "Drift > 2 Pa within 2 min of zeroing → use C (buy an ABP2 sensor)"], "n", 20)
    svg.save("M7-speed-sensors.svg")


# ---------------------------------------------------------------- M8
def fig_sensor_calibration():
    cal = G["electronics"]["speed_sensor"]["calibration"]
    svg = Svg(1400, 760, "Speed sensor calibration", "A syringe makes the pressure difference; a 1:10 inclined water manometer is the reference for the barometer pair.")
    svg.header("Figure M8  Bench calibration of the speed sensors (fans off)",
               "Pull the syringe slowly → manometer reading L → Δp = ρ g L / 10 ≈ 0.98 Pa/mm; record the barometers at the same time")
    svg.rect(60, 250, 200, 50, "shell", 'rx="6"')
    svg.rect(260, 265, 40, 20, "solid")
    svg.rect(20, 262, 60, 26, "solid")
    svg.text(160, 240, "60 mL syringe (pull slowly)", "l", "middle")
    svg.circle(380, 275, 7, "c2")
    svg.line(300, 275, 373, 275, "c2")
    svg.text(380, 255, "Tee", "n", "middle")
    svg.path("M380,282 L380,420 L470,420", "c2")
    svg.path("M387,275 L900,275", "c2")
    svg.rect(900, 245, 220, 60, "shell", 'rx="6" style="fill:#dcfce7"')
    svg.text(1010, 281, "Low canister (0x76)", "l", "middle")
    svg.rect(900, 140, 220, 60, "shell", 'rx="6" style="fill:#fee2e2"')
    svg.text(1010, 176, "High canister (0x77)", "l", "middle")
    svg.lines(1140, 165, ["Open to the room", "(high port left free)"], "n", 18)
    x0, y0, L = 470, 600, 560
    import math as _m
    ang = _m.atan(0.1)
    svg.line(x0, y0, x0 + L * _m.cos(ang), y0 - L * _m.sin(ang), "shell0", 'style="stroke-width:10;stroke:#e5e7eb"')
    svg.line(x0, y0, x0 + L * _m.cos(ang), y0 - L * _m.sin(ang), "c1")
    svg.rect(x0 - 40, y0 - 30, 50, 60, "pc", 'style="fill:#bfdbfe"')
    svg.text(x0 - 15, y0 + 50, "Reservoir", "n", "middle")
    svg.path(f"M470,420 L{x0-15},420 L{x0-15},{y0-30}", "c2")
    svg.line(x0, y0 + 20, x0 + L, y0 + 20, "guide")
    svg.text(x0 + L + 10, y0 - L * _m.sin(ang) + 4, "Slope 1:10", "n")
    for k in range(0, 11):
        xx = x0 + k * L / 10 * _m.cos(ang)
        yy = y0 - k * L / 10 * _m.sin(ang)
        svg.line(xx, yy - 8, xx, yy + 8, "thin")
    svg.text(x0 + L / 2, y0 + 48, "1:10 inclined manometer (clear tube + ruler, coloured water)", "l", "middle")
    svg.text(x0 + L / 2, y0 + 68, f"Reading ±{cal['read_mm_along_tube']} mm (along tube) → ±{cal['read_mm_along_tube']*0.98:.1f} Pa", "n", "middle")
    svg.lines(900, 380, ["Steps", f"1. Pinch the syringe tube 60 s: change < {cal['accept_leak_pa_per_60s']} Pa (leak test)",
                        "2. Vertical water 0 → 2 → 5 → 10 → 15 → 20 mm (0–200 mm along the tube)", "   hold 10 s per point, record L and the barometers; then step back to 0",
                        "3. Repeat 3 times; slope = gain correction (write to the spec)", f"4. Pass: linearity ≤ {cal['accept_linearity_pa_or_pct'][0]} Pa or {cal['accept_linearity_pa_or_pct'][1]}%",
                        f"   hysteresis ≤ {cal['accept_hysteresis_pa']} Pa; drift ≤ {cal['accept_drift_pa_per_2min']} Pa within 2 min of zeroing"], "n", 19)
    svg.save("M8-sensor-calibration.svg")


def fig_screw_joints():
    svg = Svg(1700, 760, "Joint sections", "Sections, to scale, of the balance tray with its wall tab and the module 2 cradle, and of the hex-nut seat of a levelling foot.")
    svg.header("Figure M9  Joint sections (to scale)", "Left: tray and module 2 cradle (section through the web at x = 245, looking along +x)   Right: hex-nut seat of a levelling foot (section through the stud, cradle base shown)   mm")
    WOOD = 'style="fill:#ead9b8"'
    BEYOND = 'style="fill:#f3ead8;stroke:#94a3b8"'
    STEEL = 'style="fill:#9ca3af;stroke:#374151"'
    # ---- left: tray, wall and module 2 cradle (y, z); the tray is not fastened to the walls ----
    a = View(60, 175, 6.5, 30, -78)
    svg.add(f'<rect x="{a.X(30):.1f}" y="{a.V(-150):.1f}" width="{67 * a.s:.1f}" height="10" style="fill:url(#hatch)"/>')
    svg.line(a.X(30), a.V(-150), a.X(97), a.V(-150), "axis", 'style="stroke-width:2"')
    # foot beyond the section (x 261): pad, stud, glued nut and lock nut
    rect_mm(svg, a, 62.5, 87.5, -146, -150, "dark")
    rect_mm(svg, a, 72, 78, -117.5, -146, "solid", STEEL)
    rect_mm(svg, a, 70, 80, -123.5, -125.5, "solid", STEEL)
    rect_mm(svg, a, 70, 80, -125.5, -130.5, "solid", STEEL)
    # base (two layers, cut) with the web's bottom tab in layer 2
    rect_mm(svg, a, 30, 90, -120.5, -123.5, "solid", WOOD)
    rect_mm(svg, a, 30, 90, -117.5, -120.5, "solid", WOOD)
    # web (cut): plate from base to tray, tabs 39.5-59.5 into base layer 2 and tray layer 1
    svg.poly([a.P(30, -117.5), a.P(39.5, -117.5), a.P(39.5, -120.5), a.P(59.5, -120.5), a.P(59.5, -117.5), a.P(90, -117.5),
              a.P(90, -92), a.P(59.5, -92), a.P(59.5, -89), a.P(39.5, -89), a.P(39.5, -92), a.P(30, -92)], "solid", True, 'style="fill:#dcc79f"')
    # tray (cut): layer 1 to y 93 with the web tab in it, layer 2 lip inside the wall
    rect_mm(svg, a, 30, 39.5, -89, -92, "solid", WOOD)
    rect_mm(svg, a, 59.5, 93, -89, -92, "solid", WOOD)
    rect_mm(svg, a, 30, 83.9, -86, -89, "solid", WOOD)
    # side wall (cut) on the foam tape; its tab (x 215-235) is behind the section, dashed
    rect_mm(svg, a, 84, 87, -78, -89, "pc")
    svg.line(a.X(83), a.V(-78), a.X(88), a.V(-78), "thin")
    svg.line(a.X(84), a.V(-89), a.X(87), a.V(-89), "dark", 'style="stroke-width:3"')
    rect_mm(svg, a, 84, 87, -89, -92, "tbd")
    lab = [(85.5, -82, "Side wall (3 mm acrylic, continues down as the balance-box wall)"), (85.5, -89, "1 mm foam tape (airtight)"), (70, -87.5, "Tray layer 2 (lip that fits inside the box walls)"),
           (91, -90.5, "Tray layer 1 (6 mm wider than the box, so the tab slot is a closed hole)"), (85.5, -91.5, "Side-wall tab (x 215–235, behind the section): locates only, no wedge"),
           (49.5, -90.5, "Web tab goes into tray layer 1 only; layer 2 stays closed (airtight)"), (70, -105, "Module 2 cradle web (2 × 3 mm plywood)"),
           (85, -119, "Cradle base (2 layers); the web's tabs go into layer 2"), (79, -137, "Levelling foot (x 261, behind the section)")]
    ly = 150
    for x, z, t in lab:
        lx = a.X(100)
        svg.line(a.X(x), a.V(z), lx - 6, ly - 4, "ext")
        svg.text(lx, ly, t, "n")
        ly += 44
    svg.vdim(a.X(95), a.V(-92), a.V(-117.5), "25.5")
    # ---- right: foot mount (u across the stud, z above the desk) ----
    b = View(980, 600, 8, -20, 0)
    svg.line(b.X(-20), b.V(0), b.X(22), b.V(0), "axis", 'style="stroke-width:2"')
    svg.add(f'<rect x="{b.X(-20):.1f}" y="{b.V(0):.1f}" width="{42 * b.s:.1f}" height="12" style="fill:url(#hatch)"/>')
    rect_mm(svg, b, -12.5, 12.5, 4, 0, "dark")
    svg.poly([b.P(-12.5, 4), b.P(-9, 9), b.P(9, 9), b.P(12.5, 4)], "solid", True, STEEL)
    rect_mm(svg, b, -3, 3, 28, 9, "solid", STEEL)
    for z0, z1 in ((8, 13), (13, 18)):
        rect_mm(svg, b, -5, -3, z1, z0, "solid", STEEL)
        rect_mm(svg, b, 3, 5, z1, z0, "solid", STEEL)
    for u0, u1 in ((-20, -5.1), (5.1, 22)):
        rect_mm(svg, b, u0, u1, 18, 15, "solid", WOOD)
    for u0, u1 in ((-20, -3.3), (3.3, 22)):
        rect_mm(svg, b, u0, u1, 21, 18, "solid", WOOD)
    rect_mm(svg, b, -20, -14, 40, 21, "solid", WOOD)
    svg.line(b.X(-20.5), b.V(40), b.X(-13.5), b.V(40), "thin")
    lab = [(-17, 34, "Cradle web (the stud is beside it, not under it)"), (0, 24, "M6 stud may come up through the base"), (14, 19.5, "Base layer 2: 6.6 hole; the nut bears against this layer"),
           (14, 16.5, "Base layer 1: hex pocket 10.15 across flats"), (4.5, 15, "M6 nut (epoxied in, 2 mm proud below)"),
           (4.5, 10.5, "M6 lock nut (tightened against the glued nut, not the plywood)"), (9, 6, "Levelling foot (bought, M6 stud)"), (16, 0, "Desk")]
    ly = 160
    for x, z, t in lab:
        lx = b.X(24)
        svg.line(b.X(x), b.V(z), lx - 6, ly - 4, "ext")
        svg.text(lx, ly, t, "n")
        ly += 44
    svg.vdim(b.X(-22), b.V(13), b.V(18), "5", left=True)
    svg.vdim(b.X(-25), b.V(15), b.V(21), "6", left=True)
    svg.save("M9-screw-joints.svg")


# ---------------------------------------------------------------- M10
def fig_car_supports():
    svg = Svg(1400, 600, "Car supports", "Side view: the same holder with the shortest and the longest car; front wheels in V-saddles, rear wheels on flat pads.")
    fit, cr, gp, car = G["ground_plate"]["car_fit"], G["cradle"], G["ground_plate"], G["car"]
    svg.header("Figure M10  One holder for every car (side view, to scale)", "Front wheels sit in the V-saddles; rear wheels rest anywhere on the flat pads. Nothing moves between cars.   mm")
    s, zt, R = 5.2, gp["z_underside"] + gp["thickness"], car["tyre_d_planning"] / 2
    zb = zt - 0.8
    f, (p0, p1), rx = cr["front_x"], cr["pad_x"], cr["rear_post_x"]
    of, ob = gp["wheel_openings"]["front_x_by_y"][0] / 2, gp["wheel_openings"]["rear_x_by_y"][0] / 2
    t = math.tan(math.radians(cr["contact_angle_deg"]))
    xc = R * math.sin(math.radians(cr["contact_angle_deg"]))
    zc = zb + mc.saddle()["sink_mm"]
    for left, wb, name in ((60, fit["wheelbase"][0], "Shortest wheelbase"), (740, fit["wheelbase"][1], "Longest wheelbase")):
        vw = View(left, 420, s, 118, 0)
        b = f + wb
        svg.text(vw.X(180), 104, name, "l", "middle")
        svg.poly([vw.P(x, z) for x, z in ((f - 22, 27), (f - 22, 33), (f - 8, 40), (f + 12, 43), (f + wb / 2 - 4, 53), (f + wb / 2 + 14, 53), (b + 8, 46), (b + 17, 44), (b + 17, 27))], "car", True)
        for x0, x1 in ((118, f - of), (f + of, rx - ob), (rx + ob, 242)):
            rect_mm(svg, vw, x0, x1, zt, gp["z_underside"], "pc")
        svg.poly([vw.P(x, z) for x, z in ((f - 4.5, 13), (f + 4.5, 13), (f + 4.5, zc + (4.5 - xc) * t), (f, zc - xc * t), (f - 4.5, zc + (4.5 - xc) * t))], "solid", True, 'style="fill:#fde68a"')
        rect_mm(svg, vw, p0, p1, zb, 13, "solid", 'style="fill:#bbf7d0"')
        for x in (f, rx):
            rect_mm(svg, vw, x - 1.5, x + 1.5, 13, -8, "solid", 'style="fill:#94a3b8"')
        rect_mm(svg, vw, 132, 225, -8, -14, "solid", 'style="fill:#d6c3a1"')
        for x in (f, b):
            svg.circle(vw.X(x), vw.V(zb + R), R * s, "dark")
        svg.hdim(vw.X(f), vw.X(b), vw.V(-20), f"Wheelbase {wb}")
    for x, col, lab in ((60, "#fde68a", "Front V-saddle"), (240, "#bbf7d0", f"Rear flat pad (x {p0}–{p1})"), (500, "#d6c3a1", "Frame plate (on the balance)"), (760, "#e3f1f7", "Ground plate (fixed to the tunnel)")):
        svg.rect(x, 564, 16, 14, "solid", f'style="fill:{col}"')
        svg.text(x + 24, 576, lab, "n")
    svg.save("M10-car-supports.svg")


def draw_all():
    fig_airpath()
    fig_contraction()
    fig_test_section()
    fig_saddle_balance()
    fig_car_supports()
    fig_wiring()
    fig_fan_curve()
    fig_speed_sensors()
    fig_sensor_calibration()
    fig_screw_joints()


if __name__ == "__main__":
    draw_all()
