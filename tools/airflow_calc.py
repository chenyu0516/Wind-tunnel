#!/usr/bin/env python3
"""Generic airflow-path calculations shared by the tunnel tools.

Loads the spec named by WT_SPEC (default spec/mini.json). mini_calc.py builds the mini report on top of it.
Other tools import the functions below; keep them free of side effects.
"""
import json
import math
import os
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
# Set WT_SPEC to another spec file (e.g. spec/mini.json) before importing to use a different design.
SPEC_PATH = ROOT / os.environ.get("WT_SPEC", "spec/mini.json")
G = json.loads(SPEC_PATH.read_text())

RHO = G["air"]["rho_kg_m3"]
NU = G["air"]["nu_m2_s"]

# Loss coefficients referred to test-section dynamic pressure.
PLAN_K = G.get("losses_K") or {
    "inlet_conditioning": 0.13,
    "contraction": 0.03,
    "ts_walls": 0.05,
    "ground_plate": 0.03,
    "model_supports": 0.03,
    "diffuser": 0.17,
    "safety_screen": 0.15,
    "fan_plane_q": 0.15,
}
PLAN_K = {k: v for k, v in PLAN_K.items() if not k.startswith("_")}
DESIGN_MARGIN = 1.5
FAN_EFFICIENCY = 0.40


# ---------- geometry helpers ----------
def ts_area_m2():
    ts = G["test_section"]
    return ts["width"] * ts["height"] / 1e6


def settling_area_m2():
    sc = G["settling"]
    return sc["width"] * sc["height"] / 1e6


def contraction_ratio():
    return settling_area_m2() / ts_area_m2()


def smooth_step(t):
    return 6 * t**5 - 15 * t**4 + 10 * t**3


def contraction_dim(s, hi, he, L):
    """Full dimension (height or width) at distance s from the contraction inlet."""
    return hi - (hi - he) * smooth_step(s / L)


def contraction_wall_slope(s, hi, he, L):
    """Slope of one wall (= half the dimension change), dz/ds."""
    t = s / L
    return -(hi - he) / 2 * 30 * t**2 * (1 - t) ** 2 / L


def contraction_wall_curvature(s, hi, he, L):
    t = s / L
    return -(hi - he) / 2 * (60 * t - 180 * t**2 + 120 * t**3) / L**2


def module_chain():
    """(name, x0, x1) for each module along the duct."""
    m = []
    for key in ("inlet_bell", "settling", "contraction", "test_section", "diffuser"):
        d = G[key]
        m.append((key, d["x0"], d["x0"] + d["length"]))
    f = G["fan"]
    m.append(("fan", f["x0"], f["x0"] + f.get("length", f.get("length_approx"))))
    return m


def diffuser_geometry():
    """Round (outlet_d) or rectangular (outlet [w, h]) diffuser exit; angle from equivalent diameters."""
    d = G["diffuser"]
    a_in = d["inlet"][0] * d["inlet"][1] / 1e6
    if "outlet_d" in d:
        a_out = math.pi * (d["outlet_d"] / 1000) ** 2 / 4
    else:
        a_out = d["outlet"][0] * d["outlet"][1] / 1e6
    d_eq_in = math.sqrt(4 * a_in / math.pi)
    d_eq_out = math.sqrt(4 * a_out / math.pi)
    half_angle = math.degrees(math.atan((d_eq_out - d_eq_in) / 2 / (d["length"] / 1000)))
    out = {"area_in": a_in, "area_out": a_out, "area_ratio": a_out / a_in,
           "d_eq_in_mm": d_eq_in * 1000, "d_eq_out_mm": d_eq_out * 1000, "half_angle_deg": half_angle}
    if "outlet" in d:
        L = d["length"]
        out["wall_angle_w_deg"] = math.degrees(math.atan((d["outlet"][0] - d["inlet"][0]) / 2 / L))
        out["wall_angle_h_deg"] = math.degrees(math.atan((d["outlet"][1] - d["inlet"][1]) / 2 / L))
    return out


# ---------- flow helpers ----------
def q_of(U):
    return 0.5 * RHO * U**2


def flow_m3h(U):
    return U * ts_area_m2() * 3600


def system_K():
    return sum(PLAN_K.values())


def fan_duty(U):
    q = q_of(U)
    dp = q * system_K()
    Q = U * ts_area_m2()
    return {"U": U, "q": q, "Q_m3h": Q * 3600, "dp_calc": dp, "dp_margin": dp * DESIGN_MARGIN,
            "P_elec_W": Q * dp * DESIGN_MARGIN / FAN_EFFICIENCY}


def static_profile(U):
    """Static pressure relative to the room (Pa) and mean speed (m/s) at key stations."""
    q = q_of(U)
    cr = contraction_ratio()
    ar = diffuser_geometry()["area_ratio"]
    K = PLAN_K
    st = []
    st.append(("room", -2600, 0.0, 0.0))
    st.append(("settling (after screens)", -1000, -q / cr**2 - K["inlet_conditioning"] * q, U / cr))
    k_up = K["inlet_conditioning"] + K["contraction"]
    st.append(("test-section entrance", 0, -q - k_up * q, U))
    k_ts = k_up + K["ts_walls"] + K["ground_plate"] + K["model_supports"]
    st.append(("test-section exit (no shim)", 800, -q - k_ts * q, U))
    k_d = k_ts + K["diffuser"]
    st.append(("diffuser exit, before mesh", 2200, -q / ar**2 - k_d * q, U / ar))
    k_m = k_d + K["safety_screen"]
    st.append(("fan inlet, after mesh", 2200, -q / ar**2 - k_m * q, U / ar))
    return st


def depression_at_ts(U):
    q = q_of(U)
    return q * (1 + PLAN_K["inlet_conditioning"] + PLAN_K["contraction"])


def leak_speed(dp):
    return math.sqrt(2 * dp / RHO)


def roof_shim_mm(k_gradient):
    """Area growth that keeps static pressure constant against a distributed loss k (referred to q).
    q ~ 1/A^2, so dA/A = k/2; roof height grows by that fraction."""
    return G["test_section"]["height"] * k_gradient / 2


def strip_deflection_mm(p_pa, span_mm, t_mm, E=2.35e9, nu=0.37, clamped=False):
    """Mid-span deflection of a long plate strip under uniform pressure."""
    D = E * (t_mm / 1000) ** 3 / (12 * (1 - nu**2))
    b = span_mm / 1000
    coef = 1 if clamped else 5
    return coef * p_pa * b**4 / (384 * D) * 1000


def blasius_bl_mm(x_mm, U):
    rex = U * x_mm / 1000 / NU
    return 5 * x_mm / math.sqrt(rex)


def turbulent_bl_mm(x_mm, U):
    rex = U * x_mm / 1000 / NU
    return 0.37 * x_mm / rex**0.2


def screen_K_wieghardt(beta, re_w):
    """Wieghardt correlation for woven screens, local K."""
    return 6.5 * (1 - beta) / beta**2 * re_w ** (-1 / 3)


def friction_factor_smooth(re):
    return 0.25 / math.log10(5.74 / re**0.9) ** 2


def roller_top_above_tyre_bottom(tyre_d, roller_d, centres):
    """Height of the roller tops above the lowest point of the tyre (mm)."""
    R, r, a = tyre_d / 2, roller_d / 2, centres / 2
    drop = math.sqrt((R + r) ** 2 - a**2)  # tyre centre to roller centre, vertical
    return R + r - drop


def cradle_contact_angle_deg(tyre_d, roller_d, centres):
    """Angle of each tyre-roller contact normal from vertical."""
    R, r, a = tyre_d / 2, roller_d / 2, centres / 2
    return math.degrees(math.asin(a / (R + r)))


def liftoff_ratio(tyre_d, roller_d, centres):
    """Horizontal/vertical load ratio at which the upstream roller unloads (wheel starts to climb)."""
    return math.tan(math.radians(cradle_contact_angle_deg(tyre_d, roller_d, centres)))


def drag_stage(blade_k=2000.0, cell_capacity_kg=0.3, cell_defl_mm=0.3, moving_kg=2.5, drag_N=0.3):
    """Blades and drag cell act as parallel springs between the moving frame and the base."""
    k_cell = cell_capacity_kg * 9.81 / (cell_defl_mm / 1000)
    k_tot = k_cell + blade_k
    return {"k_cell": k_cell, "k_blades": blade_k, "cell_share": k_cell / k_tot,
            "defl_um": drag_N / k_tot * 1e6, "f_Hz": math.sqrt(k_tot / moving_kg) / (2 * math.pi)}
