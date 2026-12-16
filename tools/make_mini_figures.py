#!/usr/bin/env python3
"""Figures for the mini class-project tunnel (spec/mini.json).

Labels are drawn in Traditional Chinese; the English set is produced by translating every
label through tools/figure_labels_en.py.

Run:  python3 tools/make_mini_figures.py      -> figures/*.svg (Chinese) and figures/en/*.svg (English)
"""
import math
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import mini_calc as mc  # noqa: E402  (must come first: selects spec/mini.json)
import svg_kit as kit  # noqa: E402
from svg_kit import Svg, View  # noqa: E402

ac = mc.ac
G = mc.G
kit.OUT = ac.ROOT / "figures"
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
    svg = Svg(1400, 900, "迷你風洞總覽", "迷你版（1:43）氣流通道側視與俯視，依比例。")
    svg.header("圖 M1　迷你風洞總覽（1:43，依比例）", "上：側視　下：俯視　單位 mm　藍色箭頭為氣流方向　各段風速以測試段 14 m/s 計")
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
    svg.text(40, 300, "側視圖", "l")
    svg.text(40, 660, "俯視圖", "l")
    mods = [("喇叭口", G["inlet_bell"]), ("穩定段", G["settling"]), ("收縮段", G["contraction"]), ("測試段", G["test_section"]), ("擴散段", G["diffuser"]), ("風扇", G["fan"])]
    for i, (name, d) in enumerate(mods):
        x0, x1 = d["x0"], d["x0"] + d["length"]
        svg.hdim(side.X(x0), side.X(x1), 175, f"{d['length']}")
        svg.text(side.X((x0 + x1) / 2), 153 - (14 if name in ("喇叭口", "風扇") else 0), name, "l", "middle")
    total = G["fan"]["x0"] + G["fan"]["length"] - G["inlet_bell"]["x0"]
    svg.hdim(side.X(G["inlet_bell"]["x0"]), side.X(G["fan"]["x0"] + G["fan"]["length"]), 112, f"風管全長 {total:,}")
    sc, ts, di = G["settling"], G["test_section"], G["diffuser"]
    svg.text(side.X(sc["x0"] + 170), side.V(ax) - 6, f"高 {sc['height']}", "d", "middle", True)
    svg.text(side.X(60), side.V(ax) + 4, f"高 {ts['height']}", "d", "middle", True)
    svg.text(side.X(800), side.V(ax) - 6, f"出口 {di['outlet'][0]}×{di['outlet'][1]}", "d", "middle", True)
    svg.text(top.X(sc["x0"] + 170), top.V(0) - 8, f"寬 {sc['width']}", "d", "middle", True)
    svg.text(top.X(170), top.V(0) - 8, f"寬 {ts['width']}", "d", "middle", True)
    svg.text(top.X(800), top.V(0) - 8, f"出口 {di['outlet'][0]}×{di['outlet'][1]}", "d", "middle", True)
    cr, ar = ac.contraction_ratio(), ac.diffuser_geometry()["area_ratio"]
    for x, u in ((sc["x0"] + 170, UMAX / cr), (170, UMAX), (760, UMAX / ar)):
        svg.text(top.X(x), top.V(0) + 22, f"{u:.1f} m/s", "d", "middle", True)
    svg.text(side.X(-560), side.V(ax + 154.5) - 10, "吸管蜂巢 + 2 片網", "n", "middle", True)
    svg.text(side.X(1016), side.V(ax + 120) - 10, f"{G['fan']['count']} × {G['fan']['size']} mm 風扇（一層）", "n", "middle", True)
    svg.text(side.X(986), side.V(ax - 120) + 18, "安全網", "n", "end", True)
    svg.text(side.X(168), side.V(gp["z_underside"]) + 30, "地面板 + 1:43 車模", "n", "middle", True)
    ca = G["clear_air"]
    svg.text(40, 850, f"← 進氣端淨空 ≥ {ca['intake_min']}", "l")
    svg.text(1360, 850, f"排氣端淨空 ≥ {ca['exhaust_min']} →", "l", "end")
    svg.text(700, 850, f"風管 {total:,} + 淨空 {ca['intake_min'] + ca['exhaust_min']:,} ≈ {(total + ca['intake_min'] + ca['exhaust_min'])/1000:.1f} m（約兩張課桌長）", "l", "middle")
    svg.save("M1-airpath.svg")


# ---------------------------------------------------------------- M2
def fig_contraction():
    con = G["contraction"]
    L = con["length"]
    svg = Svg(1250, 760, "迷你收縮段曲線", "迷你風洞收縮段五次多項式曲線，依比例。")
    svg.header("圖 M2　收縮段壁面曲線（依比例）", "上半：寬度方向壁（俯視）　下半：高度方向壁（側視）　s 自收縮段入口起算，單位 mm")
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
    svg.text(vw.X(L / 2), vw.V(-154.5) + 72, "s（mm）", "n", "middle")
    svg.text(vw.X(-25), vw.V(-154.5) + 96, "標示值為全寬（上）與全高（下）＝肋板外形尺寸", "n")
    rx = 760
    svg.text(rx, 130, "曲線公式（與完整版相同）", "l")
    svg.lines(rx, 156, ["h(s) = hᵢ − (hᵢ − hₑ)·(6t⁵ − 15t⁴ + 10t³)", f"t = s / L，L = {L}", "兩端斜率 = 0、曲率 = 0 → 平順銜接"], "d", 19)
    for name, y, hi, he in (("寬度方向壁", 240, con["inlet"][0], con["exit"][0]), ("高度方向壁", 300, con["inlet"][1], con["exit"][1])):
        smax = max(abs(ac.contraction_wall_slope(s, hi, he, L)) for s in range(L + 1))
        kmax = max(abs(ac.contraction_wall_curvature(s, hi, he, L)) for s in range(L + 1))
        svg.lines(rx, y, [f"{name}：最大斜角 {math.degrees(math.atan(smax)):.1f}°，最小彎曲半徑 {1/kmax:.0f} mm"], "d")
    svg.text(rx, 360, "製作", "l")
    svg.lines(rx, 386, ["每面壁只單向彎曲：0.5–1 mm PET／PC 薄板", "彎貼在夾板或 MDF 肋板上（上表站位即肋板）", "四角用熱熔膠或膠帶從外側密封",
                        f"出口段差 ≤ {con['exit_step_max']} mm，只能是後向台階"], "d", 19)
    svg.save("M2-contraction.svg")


# ---------------------------------------------------------------- M3
def fig_test_section():
    svg = Svg(1400, 1240, "迷你測試段配置", "迷你測試段側視與俯視：地面板、車模、皮托管、靜壓孔、量測點、天平箱、車輛艙蓋。")
    svg.header("圖 M3　測試段配置（依比例）", "上：側視（從 −y 側看）　下：俯視（+y 在上）　x 自收縮段出口起算；z 自測試段地板起算；單位 mm")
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
    svg.text(side.X(3), side.V(ts["height"]) - 10, "頂板與側壁指接、溶劑焊合", "n", "start", True)
    for z in (0, ts["height"]):
        svg.line(side.X(-25), side.V(z), side.X(0), side.V(z), "shell0")
    k = (G["diffuser"]["outlet"][1] - ts["height"]) / 2 / G["diffuser"]["length"]
    svg.line(side.X(ts["length"]), side.V(ts["height"]), side.X(ts["length"] + 24), side.V(ts["height"] + 24 * k), "shell0")
    svg.line(side.X(ts["length"]), side.V(0), side.X(ts["length"] + 24), side.V(-24 * k), "shell0")
    xr = G["pressure_taps"]["entrance_ring"]["x"]
    for z in (0, ts["height"]):
        svg.circle(side.X(xr), side.V(z), 4, "shell", 'style="fill:#187c91"')
    svg.text(side.X(xr) + 6, side.V(ts["height"]) + 16, "入口靜壓環 ×4", "n", "start", True)
    ow = gp["wheel_openings"]["approx_size_x_by_y"][0]
    xf = gp["x_te"] - gp["flap_l"]
    xs = [gp["x_le"]] + sum([[a - ow / 2, a + ow / 2] for a in car["axle_x"]], []) + [xf]
    for a, b in zip(xs[::2], xs[1::2]):
        rect_mm(svg, side, a, b, zt, gp["z_underside"], "solid")
    svg.line(side.X(xf), side.V(zt - 1.5), side.X(gp["x_te"]), side.V(zt - 4), "shell0", 'style="stroke-width:3"')
    svg.text(side.X(gp["x_te"] + 1), side.V(zt - 5) + 4, "襟翼（與地板一起列印）", "n", "start", True)
    svg.text(side.X(gp["x_le"]) - 4, side.V(zt) - 8, "4:1 橢圓前緣", "n", "end", True)
    w, post = G["wheel_wells"], G["post"]
    zf = gp["z_underside"] - w["depth_max"]
    for a in car["axle_x"]:
        rect_mm(svg, side, a - 13, a + 13, gp["z_underside"], zf, "shell")
        rect_mm(svg, side, a - post["shroud_tube_d"] / 2, a + post["shroud_tube_d"] / 2, zf, 0, "shell")
        svg.line(side.X(a), side.V(zf + 3), side.X(a), side.V(-40), "dark", 'style="stroke-width:3;stroke:#4b5563"')
    bb = G["balance_box"]
    rect_mm(svg, side, bb["x"][0], bb["x"][1], -ts["floor_t"], -40, "pc", 'style="fill:#eef6f9"')
    svg.text(side.X(sum(bb["x"]) / 2), side.V(-26), f"天平箱 {bb['x'][1]-bb['x'][0]}×{bb['y'][1]-bb['y'][0]}×{bb['depth']}（見圖 M4）", "l", "middle", True)
    hx = ts["hatch"]["x"]
    rect_mm(svg, side, hx[0] - 12, hx[1] + 12, ts["height"] + 6.5, ts["height"] + 3.5, "pc", 'style="fill:#dbeafe"')
    svg.text(side.X(sum(hx) / 2), side.V(ts["height"] + 6.5) - 8, f"車輛艙蓋 x {hx[0]}–{hx[1]}（吸力壓住，掀開即停風扇）", "n", "middle", True)
    # car
    rect_mm(svg, side, car["x_nose"], car["x_tail"], zt + 3.3 + 30, zt + 3.3, "car", 'rx="12"')
    R = car["tyre_d_planning"] / 2
    for a in car["axle_x"]:
        svg.circle(side.X(a), side.V(zt - 0.8 + R), R * s, "dark")
    svg.text(side.X((car["x_nose"] + car["x_tail"]) / 2), side.V(zt + 22), f"1:43 車模 {car['length']}（示意）", "l", "middle", True)
    # pitot
    p = pr["pitot_nose"]
    zp = zt + p["z_above_plate"]
    svg.line(side.X(p["x"]), side.V(zp), side.X(p["x"] + 16), side.V(zp), "dark", 'style="stroke-width:4;stroke:#1f2937"')
    svg.line(side.X(p["x"] + 16), side.V(zp), side.X(p["x"] + 16), side.V(ts["height"]), "dark", 'style="stroke-width:4;stroke:#1f2937"')
    svg.text(side.X(p["x"]) - 6, side.V(zp) + 4, f"皮托管 Ø{p['tube_d']}", "l", "end", True)
    taps = G["pressure_taps"]
    for x in taps["side_wall_taps"]["x"]:
        svg.circle(side.X(x), side.V(taps["side_wall_taps"]["z"]), 4, "shell")
    svg.text(side.X(taps["side_wall_taps"]["x"][-1]) + 8, side.V(taps["side_wall_taps"]["z"]) + 4, "側壁靜壓孔 Ø1（−y 側）", "n", "start", True)
    xd = side.X(ts["length"]) + 70
    svg.vdim(xd, side.V(0), side.V(gp["z_underside"]), f"板下 {gp['z_underside']}")
    svg.vdim(xd, side.V(zt), side.V(zp), f"{p['z_above_plate']}（皮托管高於地面板）")
    svg.vdim(xd + 200, side.V(0), side.V(ts["height"]), f"{ts['height']}")
    svg.text(xd + 4, side.V(zt) - 2, f"板厚 {gp['thickness']}", "d", "start", True)
    svg.hdim(side.X(car["x_tail"]), side.X(ts["length"]), side.V(108), f"近尾流 {ts['length'] - car['x_tail']}")
    svg.text(side.X(-24), side.V(-34), f"井深 ≤ {w['depth_max']}；護套管 Ø{post['shroud_tube_d']}；支柱 Ø{post['bare_size_w_by_len'][0]}", "n")
    # top view
    hw = ts["width"] / 2
    for sgn in (1, -1):
        svg.line(top.X(-25), top.V(sgn * hw), top.X(ts["length"]), top.V(sgn * hw), "shell0", 'style="stroke-width:3"')
        kd = (G["diffuser"]["outlet"][0] - ts["width"]) / 2 / G["diffuser"]["length"]
        svg.line(top.X(ts["length"]), top.V(sgn * hw), top.X(ts["length"] + 24), top.V(sgn * (hw + 24 * kd)), "shell0")
        svg.circle(top.X(xr), top.V(sgn * hw), 4, "shell", 'style="fill:#187c91"')
    rect_mm(svg, top, gp["x_le"], gp["x_te"], hw, -hw, "pc", 'style="fill:#eef2f6;stroke-width:1"')
    rect_mm(svg, top, car["x_nose"], car["x_tail"], 22, -22, "car", 'rx="14"')
    for a in car["axle_x"]:
        for sgn in (1, -1):
            rect_mm(svg, top, a - ow / 2, a + ow / 2, sgn * car["track"] / 2 + 5, sgn * car["track"] / 2 - 5, "shell", 'style="fill:#ffffff"')
    svg.text(top.X((car["x_nose"] + car["x_tail"]) / 2), top.V(0) + 4, "車模（示意）", "l", "middle", True)
    svg.text(top.X(car["x_tail"]) + 6, top.V(-car["track"] / 2) + 30, f"開口 {ow}×{gp['wheel_openings']['approx_size_x_by_y'][1]} ×4，依實測軸距 {car['wheelbase']}、輪距 {car['track']} 調整", "n", "start", True)
    svg.circle(top.X(p["x"]), top.V(p["y"]), 4, "dark")
    svg.line(top.X(p["x"]), top.V(p["y"]), top.X(p["x"] + 16), top.V(p["y"]), "dark", 'style="stroke-width:4;stroke:#1f2937"')
    svg.text(top.X(p["x"]) - 6, top.V(p["y"]) + 4, f"皮托管 y = +{p['y']}", "l", "end", True)
    fx = pr["fog_outlet"]["x_approx"]
    svg.line(top.X(fx - 25), top.V(-30), top.X(fx), top.V(-30), "tbd", 'marker-end="url(#o)"')
    svg.text(top.X(fx - 27), top.V(-30) + 4, "霧氣出口（選配）", "w", "end", True)
    for xs_ in G["survey"]["stations_x"]:
        for y in G["survey"]["holes_y"]:
            svg.circle(top.X(xs_), top.V(y), 3.5, "shell", 'style="fill:#ffffff"')
    svg.text(top.X(G["survey"]["stations_x"][1]) + 8, top.V(G["survey"]["holes_y"][-1]) - 6, "量測頂板孔 ×5／站（間隔 21）", "n", "start", True)
    for x in taps["side_wall_taps"]["x"]:
        svg.circle(top.X(x), top.V(-hw), 4, "shell")
    svg.vdim(top.X(ts["length"]) + 70, top.V(hw), top.V(-hw), f"{ts['width']}")
    svg.text(top.X(-24), top.V(hw) - 10, "+y（順流向看的左側）", "n")
    sh = G["survey"]["heights_above_plate"]
    svg.text(32, 1196, f"面板：{ts['side_wall_t']} mm 透明壓克力，雷射切割（{UMAX} m/s 時頂板撓度小於 {ac.strip_deflection_mm(ac.depression_at_ts(UMAX), ts['width'], ts['roof_t_min']):.2f} mm）", "n")
    svg.text(32, 1216, f"流場量測：移除車模，於 x = {G['survey']['stations_x'][0]} 與 {G['survey']['stations_x'][1]}、地面板上方 z = {', '.join(map(str, sh))} 各點（共 50 點）", "n")
    svg.save("M3-test-section.svg")


# ---------------------------------------------------------------- M4
def fig_saddle_balance():
    svg = Svg(1400, 1180, "車輪托座與天平", "上：單一車輪 V 形托座剖面（依比例）；下：天平箱與串聯雙荷重元天平（示意）。")
    svg.header("圖 M4　車輪 V 形托座與天平（剖面）", "上半依比例（單一車輪，側視）；下半為示意、未依比例　單位 mm")
    s = 11.0
    vw = View(80, 110 + 46 * s, s, -26, 0)
    gp, w, post, car = G["ground_plate"], G["wheel_wells"], G["post"], G["car"]
    zt = gp["z_underside"] + gp["thickness"]
    ow = gp["wheel_openings"]["approx_size_x_by_y"][0]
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
    svg.text(vw.X(0), vw.V(zc) + 5, f"輪胎 Ø{car['tyre_d_planning']}", "l", "middle", extra='style="fill:#ffffff"')
    t = math.tan(phi)
    xe = 5.5
    ze = zc_contact + (xe - xc) * t
    zb = zc_contact - 6
    pts = [(-xe, ze), (-xc, zc_contact), (0, zc_contact - xc * t), (xc, zc_contact), (xe, ze), (xe, zb), (-xe, zb)]
    svg.poly([vw.P(x, z) for x, z in pts], "shell", True, 'style="fill:#cbd5df"')
    for sx in (-xc, xc):
        svg.circle(vw.X(sx), vw.V(zc_contact), 4, "shell", 'style="fill:#7c3aed"')
        svg.line(vw.X(sx), vw.V(zc_contact), vw.X(0), vw.V(zc), "guide", 'style="stroke:#7c3aed;stroke-width:1.5;stroke-dasharray:6 4"')
    zf = gp["z_underside"] - w["depth_max"]
    svg.path(f"M{vw.X(-13):.1f},{vw.V(gp['z_underside']):.1f} L{vw.X(-13):.1f},{vw.V(zf):.1f} L{vw.X(-post['shroud_tube_d']/2):.1f},{vw.V(zf):.1f} "
             f"M{vw.X(post['shroud_tube_d']/2):.1f},{vw.V(zf):.1f} L{vw.X(13):.1f},{vw.V(zf):.1f} L{vw.X(13):.1f},{vw.V(gp['z_underside']):.1f}", "shell0", 'style="stroke-width:2.5"')
    d5 = post["shroud_tube_d"] / 2
    rect_mm(svg, vw, -d5, -d5 + 0.5, zf, 0, "solid")
    rect_mm(svg, vw, d5 - 0.5, d5, zf, 0, "solid")
    d3 = post["bare_size_w_by_len"][0] / 2
    rect_mm(svg, vw, -d3, d3, zb, -5, "solid", 'style="fill:#94a3b8"')
    rect_mm(svg, vw, -26, -d5 - 0.5, 0, -G["test_section"]["floor_t"], "solid")
    rect_mm(svg, vw, d5 + 0.5, 26, 0, -G["test_section"]["floor_t"], "solid")
    xd = vw.X(26) + 14
    svg.vdim(xd, vw.V(0), vw.V(gp["z_underside"]), f"板下 {gp['z_underside']}")
    svg.vdim(xd + 110, vw.V(zf), vw.V(gp["z_underside"]), f"輪井 ≤ {w['depth_max']}")
    svg.vdim(xd + 110, vw.V(0), vw.V(zf), f"護套 {zf}")
    svg.text(xd + 4, vw.V(zt) - 2, f"地面板 {gp['thickness']}", "d", "start", True)
    svg.text(vw.X(-xe) - 8, vw.V(zb - 1.5), "V 形托座", "l", "end", True)
    svg.text(vw.X(-13) - 6, vw.V(zf + 5), "封底輪井", "l", "end", True)
    svg.text(vw.X(-d5) - 6, vw.V(4), f"護套管 Ø{post['shroud_tube_d']}（固定在風洞）", "n", "end", True)
    svg.text(vw.X(d3) + 8, vw.V(-3), f"支柱 Ø{post['bare_size_w_by_len'][0]}（屬天平）", "n", "start", True)
    nx = 860
    svg.text(nx, 140, "托座幾何", "l")
    svg.lines(nx, 166, [f"兩個接觸面與水平夾 {G['cradle']['contact_angle_deg']}°（接觸力與垂直夾同角）",
                        f"脫出條件：水平力 / 重量 = tan φ = {mc.saddle()['liftoff']:.2f}",
                        f"輪胎最低點比接觸點低 {sink:.2f} mm",
                        "規則：接觸點低於地面板頂；俯仰只用托座墊片調",
                        "托座可 3D 列印（PETG）或鋁塊銑 V 槽"], "d", 20)
    svg.lines(nx, 290, [f"待確認：車身離地會少約 {sink:.1f} mm", f"（1:43 車高約 {min(car['ride_height'])} mm，約 {sink/min(car['ride_height'])*100:.0f}%）",
                        "量測時記錄實際車高即可"], "w", 19)
    # lower schematic
    y0 = 700
    svg.line(40, y0 - 14, 1360, y0 - 14, "guide")
    svg.text(40, y0 + 6, "以下為示意，未依比例：測試段地板下方", "w")
    bx0, bx1, by0, by1 = 140, 720, y0 + 40, y0 + 340
    bb, bal = G["balance_box"], G["balance"]
    svg.path(f"M{bx0},{by0} L{bx0},{by1} L{bx1},{by1} L{bx1},{by0}", "shell0", 'style="stroke-width:4"')
    svg.rect(bx0 - 4, by0 - 6, bx1 - bx0 + 8, 6, "solid")
    svg.text(bx1 + 12, by0 + 18, f"天平箱 {bb['x'][1]-bb['x'][0]}×{bb['y'][1]-bb['y'][0]}×{bb['depth']}（側壁即測試段側板，{G['test_section']['side_wall_t']} mm 壓克力）", "l")
    svg.text(bx1 + 12, by0 + 40, "只經地板上的支柱開口與測試段相通，不需平衡管", "n")
    svg.rect(bx0, by1 - 12, bx1 - bx0, 12, "solid", 'style="fill:#d6c3a1"')
    svg.text(bx1 + 12, by1 - 2, "底板 = 可抽出托盤，整組天平鎖在上面", "n")
    svg.circle(bx1, by0 + 150, 6, "shell")
    svg.text(bx1 + 12, by0 + 154, "線材孔（熱熔膠封）→ HX711 ×2 在箱外", "n")
    for fx in (bx0 + 30, bx1 - 30):
        svg.rect(fx - 6, by1, 12, 22, "dark")
    svg.text(bx1 - 20, by1 + 52, "M6 調整腳 ×4（裝在托盤下的搖籃）", "n")
    # posts and frame
    for px in (330, 560):
        svg.line(px, by0 - 30, px, by0 + 70, "dark", 'style="stroke-width:5;stroke:#94a3b8"')
    svg.text(568, by0 - 18, "支柱 ×4", "n")
    svg.rect(250, by0 + 70, 380, 14, "solid", 'style="fill:#d6c3a1"')
    svg.text(bx1 + 12, by0 + 82, "框架：下層 + 每台車一片承載板（各 3 mm 合板）", "n")
    # vertical cell lying flat, free end (left) carries the frame through a spacer
    svg.rect(300, by0 + 84, 40, 12, "shell", 'style="fill:#f59e0b"')
    svg.rect(300, by0 + 96, 300, 20, "shell", 'style="fill:#fde68a"')
    svg.text(450, by0 + 111, f"垂直荷重元 {bal['vertical_cell']['capacity_kg']:.0f} kg（平放）", "n", "middle")
    # corner bracket at the fixed end, drag cell standing under it
    svg.path(f"M540,{by0 + 116} L620,{by0 + 116} L620,{by0 + 150} L600,{by0 + 150} L600,{by0 + 128} L540,{by0 + 128} Z", "shell", 'style="fill:#f59e0b"')
    svg.text(535, by0 + 146, "角架（鋼角碼）", "n", "end")
    svg.rect(580, by0 + 150, 20, 110, "shell", 'style="fill:#fde68a"')
    svg.text(572, by0 + 200, f"阻力荷重元 {int(bal['drag_cell']['capacity_kg']*1000)} g（直立）", "n", "end")
    svg.text(572, by0 + 218, "感測前後方向", "n", "end")
    svg.rect(552, by0 + 246, 28, 18, "shell", 'style="fill:#f59e0b"')
    svg.rect(220, by1 - 26, 440, 14, "solid", 'style="fill:#d6c3a1"')
    svg.text(400, by1 - 30, "天平底板", "n")
    # down-stop screw under the frame's free end
    svg.rect(262, by0 + 100, 22, by1 - 26 - by0 - 100, "shell", 'style="fill:#f59e0b"')
    svg.rect(259, by0 + 88, 28, 6, "dark")
    svg.text(256, by0 + 140, f"下限位 M4 螺絲（間隙 {bal['stops']['gap_mm']} mm）", "n", "end")
    svg.text(bx0 + 8, by1 + 80, "受力路徑：車 → 托座 → 支柱 → 框架 → 垂直荷重元 → 角架 → 阻力荷重元 → 底座 → 托盤", "n")
    svg.rect(60, by1 + 22, 1280, 12, "solid", 'style="fill:url(#hatch)"')
    svg.text(70, by1 + 18, "桌面", "n")
    ds = mc.drag_stage()
    st = bal["stops"]
    svg.lines(960, by0 + 186, [f"限位：阻力 {st['drag_N']} N、垂直 {st['vertical_kg']} kg", f"活動質量 ≤ {bal['moving_mass_max_kg']} kg",
                               f"阻力方向自然頻率約 {ds['f_Hz']:.0f} Hz", "阻力荷重元承受全部阻力（無滑軌）", "需 2 × 2 交叉校正",
                               f"前後限位：叉座 + 2 支 M3 螺絲（間隙 {st['gap_mm']} mm）"], "n", 18)
    svg.save("M4-saddle-and-balance.svg")


# ---------------------------------------------------------------- M5
def fig_wiring():
    fan = G["fan"]
    svg = Svg(1400, 960, "Arduino Uno 接線", f"Uno 經 1 塊 4 路 MOS 板控制 {fan['count']} 個 2 線風扇，另接 2 組 HX711（阻力、垂直）、兩顆 BMP280（風速）、安全開關與選配輸出。")
    svg.header("圖 M5　Arduino Uno 接線圖", "紅：12 V　黑：GND　藍：訊號　綠：I²C　所有 GND 必須共地；風扇電源不可取自 Uno")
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
    svg.text(ux + uw / 2, uy + uh - 40, "5V / GND → 感測器", "n", "middle")
    svg.text(ux + uw / 2, uy + uh - 20, "USB → 筆電（供電 + CSV）", "n", "middle")
    red = 'style="stroke:#dc2626;stroke-width:3"'
    blk = 'style="stroke:#111827;stroke-width:3"'
    blu = 'style="stroke:#2563eb;stroke-width:2"'
    grn = 'style="stroke:#16a34a;stroke-width:2.5"'
    # power chain
    svg.rect(40, 120, 150, 60, "solid", 'rx="6"')
    svg.text(115, 148, "12 V 電源", "l", "middle")
    svg.text(115, 166, f"≥ {G['electronics']['psu']['current_a_min']} A（可用舊 ATX）", "n", "middle")
    svg.rect(220, 130, 80, 40, "shell", 'rx="6" style="fill:#fee2e2"')
    svg.text(260, 155, f"保險絲 {G['electronics']['fuse_a']} A", "n", "middle")
    svg.rect(330, 130, 120, 40, "shell", 'rx="6" style="fill:#fecaca"')
    svg.text(390, 155, "緊急停止", "l", "middle")
    svg.line(190, 150, 220, 150, "thin", red)
    svg.line(300, 150, 330, 150, "thin", red)
    svg.line(450, 150, 460, 150, "thin", red)
    fy = 250
    svg.rect(60, fy, 220, 120, "shell", 'rx="8"')
    for k in range(fan["parallel"]):
        svg.circle(87 + k * 55, fy + 35, 22, "thin")
    svg.text(170, fy + 80, f"{fan['parallel']} × QFR1212GHE（一層）", "l", "middle")
    svg.text(170, fy + 102, f"紅 → {G['electronics']['fan_fuse_a']} A 保險絲 · 黑 → MOS 板", "n", "middle")
    svg.line(280, fy + 15, 460, fy + 15, "thin", red)
    svg.line(280, fy + 60, 320, fy + 60, "thin", blk)
    svg.rect(320, fy + 40, 110, 50, "shell", 'rx="6" style="fill:#ede9fe"')
    svg.text(375, fy + 61, "MOS 板", "n", "middle")
    svg.text(375, fy + 80, "4 路，每扇一路", "n", "middle")
    svg.line(430, fy + 55, 440, fy + 55, "thin", blu)
    svg.path(f"M320,{fy + 82} L300,{fy + 82} L300,{fy + 135} L40,{fy + 135} L40,800", "thin", blk)
    svg.line(460, 150, 460, fy + 15, "thin", red)
    svg.text(468, 200, "12 V", "n")
    svg.line(440, ly["D9"], ux, ly["D9"], "thin", blu)
    svg.text(592, ly["D9"] - 6, f"PWM → {fan['count']} 個風扇", "n", "end")
    svg.line(480, ly["D2"], ux, ly["D2"], "thin", blu)
    svg.text(592, ly["D2"] - 6, "選配：光學轉速計 → D2", "n", "end")
    svg.lines(60, 420, ["每個風扇並一顆 SS34（條紋朝紅線）", "1000 µF / 25 V 接在 12 V 電源側", "（板子之前，不可接在風扇兩端）", "光耦輸入：Uno 重開機時風扇不轉",
                        "4 個光耦輸入都接 D9：", "先量總電流，超過 20 mA", "就加一顆電晶體"], "n", 20)
    svg.rect(470, 640, 110, 40, "shell", 'rx="6"')
    svg.text(525, 665, "艙蓋安全開關", "n", "middle")
    svg.path(f"M525,640 L525,{ly['D8']} L{ux},{ly['D8']}", "thin", blu)
    svg.line(40, 800, 860, 800, "thin", blk)
    svg.text(70, 790, "GND：12 V 電源 GND、風扇 GND、Uno GND 接在一起（共地）", "n")
    svg.text(70, 822, "急停切斷的是 12 V（硬體），不依賴 Uno 程式", "w")
    # right side devices
    dx = 940
    for name, sub, a, b in (("HX711（阻力）", "→ 100 g 荷重元", "D4", "D5"), ("HX711（垂直）", "→ 1 kg 荷重元", "D6", "D7")):
        svg.rect(dx, ry[a] - 22, 210, 82, "shell", 'rx="6" style="fill:#fef9c3"')
        svg.text(dx + 105, ry[a] + 4, name, "l", "middle")
        svg.text(dx + 105, ry[a] + 24, f"DT={a}  SCK={b}", "n", "middle")
        svg.text(dx + 105, ry[a] + 44, sub, "n", "middle")
        svg.line(ux + uw, ry[a], dx, ry[a], "thin", blu)
        svg.line(ux + uw, ry[b], dx, ry[b], "thin", blu)
    for p_, label in (("D11", "MOSFET → 霧化器（選配）"), ("D12", "MOSFET → 12 V LED 燈條（選配）")):
        svg.line(ux + uw, ry[p_], dx, ry[p_], "thin", blu)
        svg.text(dx + 8, ry[p_] + 4, label, "n")
    bx_sda, bx_scl = 880, 900
    svg.path(f"M{ux+uw},{ry['A4']} L{bx_sda},{ry['A4']} L{bx_sda},{ry['A4']+250}", "thin", grn)
    svg.path(f"M{ux+uw},{ry['A5']} L{bx_scl},{ry['A5']} L{bx_scl},{ry['A4']+250}", "thin", grn)
    svg.text(bx_sda - 4, ry["A4"] - 6, "SDA", "n", "end")
    svg.text(bx_scl + 4, ry["A5"] - 6, "SCL", "n")
    for i, (name, sub) in enumerate((("BMP280 × 2（風速感測器）", "I²C 0x76 低壓、0x77 高壓"), ("LCD 1602（選配）", "I²C 0x27 · 顯示風速與力"))):
        y = ry["A5"] + 50 + i * 100
        svg.rect(dx, y, 240, 70, "shell", 'rx="6" style="fill:#dcfce7"')
        svg.text(dx + 120, y + 28, name, "l", "middle")
        svg.text(dx + 120, y + 50, sub, "n", "middle")
        svg.line(bx_sda, y + 22, dx, y + 22, "thin", grn)
        svg.line(bx_scl, y + 46, dx, y + 46, "thin", grn)
    y = ry["A5"] + 50
    svg.lines(dx + 250, y + 10, ["選 5 V 可用的模組", "（板上有穩壓與電平轉換）", "管路見圖 M7", "每次開風扇前先歸零"], "n", 18)
    svg.text(40, 880, "D9 = Timer1 OC1A；D10 同屬 Timer1，保持空著；D13 板上狀態燈", "n")
    svg.text(40, 906, "程式：讀 q → PID 調 PWM 定速；自動跑「歸零 → 升速 → 穩定 60 s → 擷取 30 s → 停機 → 再歸零」；每筆 CSV 經 USB 傳到筆電", "n")
    svg.save("M5-uno-wiring.svg")


# ---------------------------------------------------------------- M6
def fig_fan_curve():
    n = G["fan"]["count"]
    svg = Svg(1240, 640, "風扇曲線與系統曲線", f"{n} 個 120 mm 風扇（一層並聯）在不同 PWM 下的估計曲線，與迷你風洞系統曲線的交點。")
    svg.header("圖 M6　風扇陣列 vs 風洞系統曲線（估計）", f"紫線：{n} 個 QFR1212GHE 並聯，原廠 P-Q 曲線　藍線：風洞需要的壓力")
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
    svg.text(x0 + w / 2, y0 + 40, "流量 Q（m³/h）", "l", "middle")
    svg.text(x0 - 60, y0 - h - 14, "Δp（Pa）", "l")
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
    svg.text(rx, 130, "怎麼讀", "l")
    svg.lines(rx, 156, ["紫線：風扇能給的壓力（轉速越低越往左下）", "藍線：風洞在各流量下需要的壓力", "交點：實際會跑到的風速",
                        "", f"5 m/s 約需 PWM {mc.duty_for(5)*100:.0f}%", f"10 m/s 約需 PWM {mc.duty_for(10)*100:.0f}%（課堂展示）",
                        f"{UMAX} m/s 約需 PWM {mc.duty_for(UMAX)*100:.0f}%", "", "PWM 只是起點：Arduino 會讀壓差、",
                        "用 PID 自動調到目標風速", "", "系統損失是估計值：", f"最高風速只比 {UMAX} m/s 高約 {margin:.0f}%；",
                        "不夠時改用 4 × PFC1212DE；", "裝好後用 PWM 掃描實測一次"], "d", 21)
    svg.save("M6-fan-curve.svg")


# ---------------------------------------------------------------- M7
def fig_speed_sensors():
    ss = G["electronics"]["speed_sensor"]
    B_ = ss["barometer_pair"]
    e = mc.baro_pair_error_pa()
    red = 'style="stroke:#dc2626;stroke-width:3;fill:none"'
    blu = 'style="stroke:#2563eb;stroke-width:3;fill:none"'
    grn = 'style="stroke:#16a34a;stroke-width:2.5;fill:none"'
    svg = Svg(1400, 900, "風速感測器（氣壓計）", "兩顆 BMP280 各封在底片盒裡、包泡棉放在電子板上；紅管接穩定段靜壓環、藍管接測試段入口靜壓環，不用三通。")
    svg.header("圖 M7　風速感測器：兩顆 BMP280 氣壓計（不用三通）",
               "紅管：穩定段靜壓環 → 高壓盒（0x77）　藍管：測試段入口靜壓環 → 低壓盒（0x76）　兩條直管、等長、不用三通")
    # tunnel (schematic)
    svg.rect(60, 170, 200, 150, "shell")
    svg.text(160, 250, "穩定段", "l", "middle")
    svg.line(260, 170, 330, 210, "shell0")
    svg.line(260, 320, 330, 280, "shell0")
    svg.rect(330, 210, 170, 70, "pc")
    svg.text(415, 250, "測試段", "l", "middle")
    for x_ in (130, 190):
        svg.circle(x_, 320, 5, "shell", 'style="fill:#dc2626"')
    svg.text(160, 160, "靜壓環 ×4（x = −420）", "n", "middle")
    for x_ in (360, 390):
        svg.circle(x_, 280, 5, "shell", 'style="fill:#2563eb"')
    svg.text(415, 200, "靜壓環 ×4（x = 30）", "n", "middle")
    svg.path("M160,320 L160,440 L560,440", "thin", red)
    svg.path("M375,280 L375,500 L560,500", "thin", blu)
    # electronics board
    svg.rect(540, 380, 470, 220, "shell", 'rx="8" style="fill:#f5efe3"')
    svg.text(560, 404, "電子板（H5）", "l")
    for yy in (440, 500):
        svg.rect(556, yy - 8, 24, 16, "solid")
    svg.text(556, 625, "快接頭（搬運時拔開）", "n")
    svg.path("M580,440 L700,440 L700,460", "thin", red)
    svg.path("M580,500 L640,500 L640,420 L790,420 L790,460", "thin", blu)
    svg.rect(660, 450, 190, 130, "tbdf", 'rx="10"')
    svg.text(755, 596, "泡棉包住兩盒 → 溫度相同", "n", "middle")
    for cx_, lab in ((700, "高壓 0x77"), (790, "低壓 0x76")):
        svg.rect(cx_ - 32, 468, 64, 96, "shell", 'rx="10"')
        svg.rect(cx_ - 20, 500, 40, 24, "solid")
        svg.text(cx_, 545, lab, "n", "middle")
    svg.rect(900, 450, 90, 60, "shell", 'rx="6" style="fill:#e0f2fe"')
    svg.text(945, 485, "Uno", "l", "middle")
    svg.path("M822,530 L870,530 L870,480 L900,480", "thin", grn)
    svg.text(945, 530, "I²C（A4/A5）", "n", "middle")
    # one canister, section
    rx = 1010
    svg.text(rx, 140, "一個壓力盒（剖面）", "l")
    svg.rect(rx + 30, 190, 110, 150, "shell", 'rx="12"')
    svg.rect(rx + 55, 255, 60, 30, "solid")
    svg.text(rx + 85, 275, "BMP280", "n", "middle")
    svg.rect(rx + 78, 168, 14, 22, "solid")
    svg.text(rx + 100, 182, "接管嘴", "n")
    svg.line(rx + 85, 340, rx + 85, 380, "thin", 'style="stroke:#111827;stroke-width:2"')
    svg.circle(rx + 85, 343, 6, "dark")
    svg.lines(rx + 150, 210, ["底片盒（35 mm）", "只留一個管嘴", "BMP280 模組（5 V 可用）", "電線孔用熱熔膠封"], "n", 18)
    svg.lines(60, 660, [f"歸零後誤差約 ±{e:.1f} Pa（雜訊平均 {B_['average_s']:.0f} s ＋ 兩顆溫差 {B_['run_temp_drift_k']} K）",
                        f"→ 12 m/s 風速誤差 ±{mc.speed_error(12)*100:.1f}%，5 m/s 約 ±{mc.speed_error(5)*100:.1f}%",
                        f"兩顆出廠差約 ±{B_['offset_between_sensors_pa']} Pa：每次開風扇前一定要歸零", "另外提供室內氣壓與溫度（算空氣密度）"], "n", 20)
    svg.lines(720, 660, ["管線約 0.5 m、兩條等長；平時接壁面靜壓環控制風速",
                         "校正 k：同一 PWM 先讀壁面環，再把兩條管換接皮托管讀一次；",
                         "k = q 皮托 ÷ Δp 壁面環；做 3 個 PWM",
                         "歸零 2 分鐘內漂移 > 2 Pa → 改用 C（買 ABP2 差壓計）"], "n", 20)
    svg.save("M7-speed-sensors.svg")


# ---------------------------------------------------------------- M8
def fig_sensor_calibration():
    cal = G["electronics"]["speed_sensor"]["calibration"]
    svg = Svg(1400, 760, "風速感測器校正", "用針筒產生壓差，以 1:10 傾斜水柱計為標準，校正氣壓計對。")
    svg.header("圖 M8　風速感測器桌上校正（不用開風扇）",
               "針筒慢慢抽氣 → 傾斜水柱計讀數 L → Δp = ρ g L / 10 ≈ 0.98 Pa/mm；同時記錄氣壓計讀數")
    svg.rect(60, 250, 200, 50, "shell", 'rx="6"')
    svg.rect(260, 265, 40, 20, "solid")
    svg.rect(20, 262, 60, 26, "solid")
    svg.text(160, 240, "60 mL 針筒（慢慢拉）", "l", "middle")
    svg.circle(380, 275, 7, "c2")
    svg.line(300, 275, 373, 275, "c2")
    svg.text(380, 255, "三通", "n", "middle")
    svg.path("M380,282 L380,420 L470,420", "c2")
    svg.path("M387,275 L900,275", "c2")
    svg.rect(900, 245, 220, 60, "shell", 'rx="6" style="fill:#dcfce7"')
    svg.text(1010, 281, "低壓盒（0x76）", "l", "middle")
    svg.rect(900, 140, 220, 60, "shell", 'rx="6" style="fill:#fee2e2"')
    svg.text(1010, 176, "高壓盒（0x77）", "l", "middle")
    svg.lines(1140, 165, ["開著通室內", "（高壓口不接）"], "n", 18)
    x0, y0, L = 470, 600, 560
    import math as _m
    ang = _m.atan(0.1)
    svg.line(x0, y0, x0 + L * _m.cos(ang), y0 - L * _m.sin(ang), "shell0", 'style="stroke-width:10;stroke:#e5e7eb"')
    svg.line(x0, y0, x0 + L * _m.cos(ang), y0 - L * _m.sin(ang), "c1")
    svg.rect(x0 - 40, y0 - 30, 50, 60, "pc", 'style="fill:#bfdbfe"')
    svg.text(x0 - 15, y0 + 50, "水槽", "n", "middle")
    svg.path(f"M470,420 L{x0-15},420 L{x0-15},{y0-30}", "c2")
    svg.line(x0, y0 + 20, x0 + L, y0 + 20, "guide")
    svg.text(x0 + L + 10, y0 - L * _m.sin(ang) + 4, "斜率 1:10", "n")
    for k in range(0, 11):
        xx = x0 + k * L / 10 * _m.cos(ang)
        yy = y0 - k * L / 10 * _m.sin(ang)
        svg.line(xx, yy - 8, xx, yy + 8, "thin")
    svg.text(x0 + L / 2, y0 + 48, "1:10 傾斜水柱計（透明管＋尺，加食用色素）", "l", "middle")
    svg.text(x0 + L / 2, y0 + 68, f"讀數精度 ±{cal['read_mm_along_tube']} mm（沿管）→ ±{cal['read_mm_along_tube']*0.98:.1f} Pa", "n", "middle")
    svg.lines(900, 380, ["步驟", "1. 全部接好，捏住針筒管 60 s：讀數變化須 < " + f"{cal['accept_leak_pa_per_60s']} Pa（漏氣測試）",
                        "2. 垂直水柱 0 → 2 → 5 → 10 → 15 → 20 mm（沿管 0–200 mm）", "   每點停 10 s，記錄 L 與氣壓計；再反向回到 0",
                        "3. 重複 3 次；斜率 = 增益修正（寫回 spec）", "4. 合格：直線誤差 ≤ " + f"{cal['accept_linearity_pa_or_pct'][0]} Pa 或 {cal['accept_linearity_pa_or_pct'][1]}%",
                        f"   遲滯 ≤ {cal['accept_hysteresis_pa']} Pa；歸零後 2 分鐘漂移 ≤ {cal['accept_drift_pa_per_2min']} Pa"], "n", 19)
    svg.save("M8-sensor-calibration.svg")


def fig_screw_joints():
    svg = Svg(1700, 760, "接合剖面", "天平托盤、側壁凸榫與模組 2 搖籃，以及調整腳的六角螺母座，剖面依比例。")
    svg.header("圖 M9　接合剖面（依比例）", "左：托盤與模組 2 搖籃（剖於腹板 x = 245，看向 +x）　右：調整腳的六角螺母座（剖於螺桿中心，以搖籃底座為例）　單位 mm")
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
    lab = [(85.5, -82, "側壁（壓克力 3 mm，延伸成天平箱壁）"), (85.5, -89, "1 mm 泡棉膠帶（氣密）"), (70, -87.5, "托盤第 2 層（唇緣，套入箱壁內）"),
           (91, -90.5, "托盤第 1 層（比箱寬 6 mm，凸榫槽為封閉孔）"), (85.5, -91.5, "側壁凸榫（x 215–235，在剖面後方）：只定位，不用楔子"),
           (49.5, -90.5, "腹板凸榫只進托盤第 1 層，第 2 層封閉（氣密）"), (70, -105, "模組 2 搖籃腹板（2 層 3 mm 夾板）"),
           (85, -119, "搖籃底座（2 層），腹板凸榫插入第 2 層"), (79, -137, "調整腳（x 261，在剖面後方）")]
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
    lab = [(-17, 34, "搖籃腹板（螺桿在其旁邊，不在其下）"), (0, 24, "M6 螺桿可穿出底座上方"), (14, 19.5, "底座第 2 層：6.6 孔，螺母頂住這一層"),
           (14, 16.5, "底座第 1 層：六角孔 10.15（對邊）"), (4.5, 15, "M6 螺母（環氧膠固定，下方凸出 2 mm）"),
           (4.5, 10.5, "M6 鎖緊螺母（鎖在固定螺母上，不鎖在木板上）"), (9, 6, "調整腳（自購，M6 螺桿）"), (16, 0, "桌面")]
    ly = 160
    for x, z, t in lab:
        lx = b.X(24)
        svg.line(b.X(x), b.V(z), lx - 6, ly - 4, "ext")
        svg.text(lx, ly, t, "n")
        ly += 44
    svg.vdim(b.X(-22), b.V(13), b.V(18), "5", left=True)
    svg.vdim(b.X(-25), b.V(15), b.V(21), "6", left=True)
    svg.save("M9-screw-joints.svg")


def draw_all():
    fig_airpath()
    fig_contraction()
    fig_test_section()
    fig_saddle_balance()
    fig_wiring()
    fig_fan_curve()
    fig_speed_sensors()
    fig_sensor_calibration()
    fig_screw_joints()


if __name__ == "__main__":
    from figure_labels_en import EN

    figures = pathlib.Path(__file__).resolve().parent.parent / "figures"
    kit.OUT, kit.TR = figures, None
    draw_all()
    kit.OUT, kit.TR = figures / "en", EN
    draw_all()
    if kit.MISSING:
        print("untranslated labels:", *sorted(kit.MISSING), sep="\n  ")
        sys.exit(1)
