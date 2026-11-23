FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

// Mini wind tunnel (1:43, Arduino Uno): the model the laser cutter and 3D printer work from (build_plan_mini.md).
// Units mm. Frame from spec/mini.json: x downstream, y left, z up;
// x = 0 at contraction exit, z = 0 on the test-section floor inner surface, duct axis z = 63.
//
// Every part name starts with how the part is made:
//   LC3-PLY  laser-cut 3 mm plywood          LC3-ACR  laser-cut 3 mm clear acrylic
//   PET      cut from 1 mm PET sheet (its flat pattern is in the laser view)
//   3DP      3D-printed PETG                 BUY      bought part, shown for reference
//   REF      not part of the tunnel (desks)
// The laser cutter takes 3 mm at most, so thicker parts are two 3 mm layers glued together ("layer 1/2").
// View "Laser sheets" lays every LC3 and PET part flat at z = 0, packed onto beds of the given size.
// Export each bed's top faces as DXF. Parts bigger than the bed are set aside to the right and turned red.
// "Slot clearance" is the total play added to every slot, notch, groove and finger cut (each side gets half),
// so parts fit after cutting; the sheets themselves stay at the nominal 3 mm.
// Laminated parts (two or three glued 3 mm layers) have two 3 mm dowel holes at the same place in every layer:
// push toothpicks or 3 mm dowels through while the glue sets, so the layers line up.

export enum TunnelView
{
    annotation { "Name" : "Assembled" }
    ASSEMBLED,
    annotation { "Name" : "Laser sheets (flat)" }
    LASER
}

const BED_X_BOUNDS = { (millimeter) : [100, 600, 3000] } as LengthBoundSpec;
const BED_Y_BOUNDS = { (millimeter) : [100, 400, 3000] } as LengthBoundSpec;
const CLR_BOUNDS = { (millimeter) : [0, 0.15, 1] } as LengthBoundSpec;

const ZC = 63;      // duct axis height
const T = 3;        // laser-cut sheet thickness
const SH = 1;       // PET sheet thickness (bell and contraction)
// Every levelling foot mounts on the underside of a plate FOOT_H above the desk (cradle bases, the contraction prop pad
// and the four risers under the balance tray), so all 13 feet are the same part. Set FOOT_H from the feet bought:
// foot body + 7 mm (glued nut proud 2 + lock nut 5) + a few mm left for adjusting. The prop pad sits right under the
// bottom spine, so the desk follows from it.
const FOOT_H = 26.5;
const DESK = ZC - 186.5 - FOOT_H;   // desk top (-150 at FOOT_H 26.5)
const BASE0 = DESK + FOOT_H;        // underside of every foot mount
const DOWEL = 3;
// Car fit: the planning car's axles and track. Each car gets its own carrier (top layer of the balance frame plate)
// and four printed wheel inserts in the ground plate; the windows under them allow axles within +-AX_RANGE of these
// stations and a track of TRACK_MIN..TRACK_MAX (wheel centres).
const CAR_AXLES = [147, 210];
const CAR_TRACK = 38;
const AX_RANGE = 6;
const TRACK_MIN = 30;
const TRACK_MAX = 46;
// 3D printer bed (unknown yet): the printed ground plate must fit it with 10 mm to spare, so its leading edge moves
// back as the bed gets smaller (trailing edge stays at x 294). Change it when the printer is known.
const PRINT_BED = 220;
const GP_X1 = 294;
const GP_X0 = max(42, GP_X1 - (PRINT_BED - 10));    // alignment holes through laminated layers (toothpick or 3 mm dowel)

// Bar load-cell mounting holes: hole centres from each end of the cell, two per end (TAL220 / TAL221 style).
// Check against the cells bought and change here: everything that bolts to a cell follows these numbers.
const VCELL_HOLES = [5, 20];   // 1 kg cell (80 x 12.7 x 12.7): two M4 threaded holes per end, 15 mm apart
const DCELL_HOLES = [6, 14];   // 100 g cell (placeholder 47 x 12.7 x 12.7): two M3 threaded holes per end, 8 mm apart

function mmv(x is number, y is number, z is number) returns Vector
{
    return vector(x, y, z) * millimeter;
}

function bodies(id is Id) returns Query
{
    return qCreatedBy(id, EntityType.BODY);
}

function blk(context is Context, id is Id, a is array, b is array)
{
    fCuboid(context, id, { "corner1" : mmv(a[0], a[1], a[2]), "corner2" : mmv(b[0], b[1], b[2]) });
}

// Block split into two 3 mm layers along axis ax (0 = x, 1 = y, 2 = z): id + "a" (lower), id + "b" (upper).
function lam(context is Context, id is Id, a is array, b is array, ax is number)
{
    const m = (a[ax] + b[ax]) / 2;
    var b1 = b;
    b1[ax] = m;
    var a2 = a;
    a2[ax] = m;
    blk(context, id + "a", a, b1);
    blk(context, id + "b", a2, b);
}

function cyl(context is Context, id is Id, a is array, b is array, d is number)
{
    fCylinder(context, id, { "bottomCenter" : mmv(a[0], a[1], a[2]), "topCenter" : mmv(b[0], b[1], b[2]), "radius" : d / 2 * millimeter });
}

function cut(context is Context, id is Id, targets is Query, tools is Query, keep is boolean)
{
    opBoolean(context, id, { "tools" : tools, "targets" : targets, "operationType" : BooleanOperationType.SUBTRACTION, "keepTools" : keep });
}

function fuse(context is Context, id is Id, q is Query)
{
    opBoolean(context, id, { "tools" : q, "operationType" : BooleanOperationType.UNION });
}

// Cylinders from a list of [a, b, d] (end points and diameter); returns all of them (hole or bolt tools).
function cyls(context is Context, id is Id, list is array) returns Query
{
    var q = [];
    for (var i = 0; i < size(list); i += 1)
    {
        cyl(context, id + ("c" ~ i), list[i][0], list[i][1], list[i][2]);
        q = append(q, bodies(id + ("c" ~ i)));
    }
    return qUnion(q);
}

// Cut holes [a, b, d] into targets.
function drill(context is Context, id is Id, targets is Query, list is array)
{
    cut(context, id + "x", targets, cyls(context, id + "t", list), false);
}

// Bolt or screw from a (under the head) to b (tip), shank diameter d, head hd x hh outside a; one body.
function bolt(context is Context, id is Id, a is array, b is array, d is number, hd is number, hh is number)
{
    const va = vector(a[0], a[1], a[2]);
    const u = normalize(vector(b[0], b[1], b[2]) - va);
    const h0 = va - u * hh;
    cyl(context, id + "s", a, b, d);
    cyl(context, id + "h", [h0[0], h0[1], h0[2]], a, hd);
    fuse(context, id + "u", bodies(id));
}

// Polygons (points [u, v] in the sketch plane pl) extruded along the plane normal by depth; one body per polygon.
function polysExtrude(context is Context, id is Id, pl is Plane, polys is array, depth is number)
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    for (var i = 0; i < size(polys); i += 1)
    {
        var p = [];
        for (var q in polys[i])
        {
            p = append(p, vector(q[0], q[1]) * millimeter);
        }
        p = append(p, p[0]);
        skPolyline(sk, "p" ~ i, { "points" : p });
    }
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : pl.normal,
                "endBound" : BoundingType.BLIND, "endDepth" : depth * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : bodies(id + "sk") });
}

// Sketch planes for polysExtrude: x-z polygons pushed through y = y1 .. y1 - depth, x-y polygons from z = z0 up.
function xzPlane(y1 is number) returns Plane
{
    return plane(mmv(0, y1, 0), vector(0, -1, 0), vector(1, 0, 0));
}

function xyPlane(z0 is number) returns Plane
{
    return plane(mmv(0, 0, z0), vector(0, 0, 1), vector(1, 0, 0));
}

// Diffuser passage half-width and half-height at station x (168 x 126 at x = 336 to 240 x 240 at x = 986).
function difW(x is number) returns number
{
    return (168 + 72 * (x - 336) / 650) / 2;
}

function difH(x is number) returns number
{
    return (126 + 114 * (x - 336) / 650) / 2;
}

// Top of a cradle web at station x: the given z, or (undefined) the outer face of the diffuser floor.
function cradleTop(top, x is number) returns number
{
    return top == undefined ? ZC - difH(x) - T : top;
}

function tagQ(context is Context, q is Query, name is string, c is Color)
{
    setProperty(context, { "entities" : q, "propertyType" : PropertyType.NAME, "value" : name });
    setProperty(context, { "entities" : q, "propertyType" : PropertyType.APPEARANCE, "value" : c });
}

function tag(context is Context, id is Id, name is string, c is Color)
{
    tagQ(context, bodies(id), name, c);
}

// Name a laser-cut (mat "PLY" / "ACR") or PET part and return its entry for the laser view.
// Each entry must be exactly one body.
function lc(context is Context, q is Query, mat is string, name is string, c is Color) returns map
{
    const full = (mat == "PET" ? "PET" : "LC3-" ~ mat) ~ " | " ~ name;
    tagQ(context, q, full, c);
    return { "q" : q, "m" : mat, "nm" : full };
}

// Same, for a part with openings that smaller parts can be nested in on the laser bed.
// holes: [[cornerA, cornerB], ...], world points [x, y, z] on opposite corners of each rectangular opening.
function lch(context is Context, q is Query, mat is string, name is string, c is Color, holes is array) returns map
{
    var e = lc(context, q, mat, name, c);
    e.holes = holes;
    return e;
}

function shellBox(context is Context, id is Id, a is array, b is array, ia is array, ib is array)
{
    blk(context, id + "o", a, b);
    blk(context, id + "i", ia, ib);
    cut(context, id + "s", bodies(id + "o"), bodies(id + "i"), false);
}

function pipe(context is Context, id is Id, a is array, b is array, od is number, bore is number)
{
    cyl(context, id + "o", a, b, od);
    cyl(context, id + "i", a, b, bore);
    cut(context, id + "s", bodies(id + "o"), bodies(id + "i"), false);
}

// Half-width and half-height of a contraction rib opening at station x: outside of the 1 mm sheet + 0.2 mm.
function ribHole(x is number) returns array
{
    const t = min(max((x + 378) / 378, 0), 1);
    const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
    return [(412 - 244 * f) / 2 + SH + 0.2, (309 - 183 * f) / 2 + SH + 0.2];
}

// Rectangular duct along x from four 3 mm panels with finger-jointed corners; inner w x h centred on (y 0, z zc).
// Bodies id + "t", "b", "l", "r". Top and bottom own the end fingers. Fingers are about 20 mm long, and short
// frames (collar, sleeves) still get at least 3 per corner so every corner interlocks.
// clr: slot clearance; every finger is clr/2 shorter than the gap it fits in.
function boxPanels(context is Context, id is Id, x0 is number, x1 is number, w is number, h is number, zc is number, clr is number)
{
    const W = w / 2;
    const H = h / 2;
    blk(context, id + "t", [x0, -W - T, zc + H], [x1, W + T, zc + H + T]);
    blk(context, id + "b", [x0, -W - T, zc - H - T], [x1, W + T, zc - H]);
    blk(context, id + "l", [x0, W, zc - H - T], [x1, W + T, zc + H + T]);
    blk(context, id + "r", [x0, -W - T, zc - H - T], [x1, -W, zc + H + T]);
    var n = max(round((x1 - x0) / 20), 3);
    if (n % 2 == 0)
    {
        n += 1;
    }
    const L = (x1 - x0) / n;
    const corners = [[1, 1], [-1, 1], [1, -1], [-1, -1]];
    for (var c = 0; c < 4; c += 1)
    {
        const sy = corners[c][0];
        const sz = corners[c][1];
        const ya = sy > 0 ? W : -W - T - 0.5;
        const za = sz > 0 ? zc + H : zc - H - T - 0.5;
        var toSide = [];
        var toTop = [];
        for (var k = 0; k < n; k += 1)
        {
            const gid = id + ("g" ~ c) + ("k" ~ k);
            const xa = k == 0 ? x0 - 0.5 : x0 + k * L - clr / 4;
            const xb = k == n - 1 ? x1 + 0.5 : x0 + (k + 1) * L + clr / 4;
            blk(context, gid, [xa, ya, za], [xb, ya + T + 0.5, za + T + 0.5]);
            if (k % 2 == 0)
            {
                toSide = append(toSide, bodies(gid));
            }
            else
            {
                toTop = append(toTop, bodies(gid));
            }
        }
        const sidePanel = bodies(id + (sy > 0 ? "l" : "r"));
        const capPanel = bodies(id + (sz > 0 ? "t" : "b"));
        cut(context, id + ("c" ~ c) + "s", sidePanel, qUnion(toSide), false);
        cut(context, id + ("c" ~ c) + "t", capPanel, qUnion(toTop), false);
    }
}

// Rectangle r = [y0, y1, z0, z1] in the y-z plane at station x (sketch x = world y, sketch y = world z).
function rectSection(context is Context, id is Id, x is number, r is array) returns Query
{
    const sk = newSketchOnPlane(context, id, { "sketchPlane" : plane(mmv(x, 0, 0), vector(1, 0, 0), vector(0, 1, 0)) });
    skRectangle(sk, "r", { "firstCorner" : vector(r[0], r[2]) * millimeter, "secondCorner" : vector(r[1], r[3]) * millimeter });
    skSolve(sk);
    return qSketchRegion(id);
}

// One duct wall lofted through rectangular sections secs[i] at stations xs[i].
function loftWall(context is Context, id is Id, xs is array, secs is array)
{
    var profiles = [];
    var sketches = [];
    for (var i = 0; i < size(xs); i += 1)
    {
        profiles = append(profiles, rectSection(context, id + ("s" ~ i), xs[i], secs[i]));
        sketches = append(sketches, bodies(id + ("s" ~ i)));
    }
    opLoft(context, id + "lo", { "profileSubqueries" : profiles, "bodyType" : ToolBodyType.SOLID });
    opDeleteBodies(context, id + "d", { "entities" : qUnion(sketches) });
}

// Four separate duct walls of thickness t through stations xs with inner sizes ws x hs (centred on the duct axis).
// Top and bottom fit between the sides; the sides are 2 t taller and cover their edges.
// Bodies id + "t", "b", "l", "r". Each wall bends one way only, so it can be cut from a flat sheet.
function ductWalls(context is Context, id is Id, xs is array, ws is array, hs is array, t is number)
{
    const names = ["t", "b", "l", "r"];
    for (var j = 0; j < 4; j += 1)
    {
        var secs = [];
        for (var i = 0; i < size(xs); i += 1)
        {
            const W = ws[i] / 2;
            const H = hs[i] / 2;
            var r = [-W - t, -W, ZC - H - t, ZC + H + t];
            if (j == 0)
            {
                r = [-W + 0.05, W - 0.05, ZC + H, ZC + H + t];
            }
            else if (j == 1)
            {
                r = [-W + 0.05, W - 0.05, ZC - H - t, ZC - H];
            }
            else if (j == 2)
            {
                r = [W, W + t, ZC - H - t, ZC + H + t];
            }
            secs = append(secs, r);
        }
        loftWall(context, id + names[j], xs, secs);
    }
}

// Side profile (points [x, z]) extruded across y0..y1.
function sideExtrude(context is Context, id is Id, pts is array, y0 is number, y1 is number)
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(mmv(0, y1, 0), vector(0, -1, 0), vector(1, 0, 0)) });
    var p = [];
    for (var q in pts)
    {
        p = append(p, vector(q[0], q[1]) * millimeter);
    }
    p = append(p, p[0]);
    skPolyline(sk, "p", { "points" : p });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : vector(0, -1, 0),
                "endBound" : BoundingType.BLIND, "endDepth" : (y1 - y0) * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : bodies(id + "sk") });
}

// Tube of diameter d along a polyline of [x, y, z] points, fused into one body.
// Each segment runs d/2 past both ends so neighbouring segments overlap at the bends.
function tubePath(context is Context, id is Id, pts is array, d is number)
{
    var q = [];
    for (var i = 1; i < size(pts); i += 1)
    {
        const a = vector(pts[i - 1][0], pts[i - 1][1], pts[i - 1][2]);
        const b = vector(pts[i][0], pts[i][1], pts[i][2]);
        const u = normalize(b - a) * (d / 2);
        fCylinder(context, id + ("c" ~ i), { "bottomCenter" : (a - u) * millimeter, "topCenter" : (b + u) * millimeter, "radius" : d / 2 * millimeter });
        q = append(q, bodies(id + ("c" ~ i)));
    }
    fuse(context, id + "u", qUnion(q));
}

// Flat board whose inner edge is a smooth curve (2D points [u, v] in plane pl, u increasing)
// and whose outer edge is the straight line v = vOuter; extruded along the plane normal.
function curveBoard(context is Context, id is Id, pl is Plane, pts is array, vOuter is number, depth is number)
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    var p = [];
    for (var q in pts)
    {
        p = append(p, vector(q[0], q[1]) * millimeter);
    }
    const n = size(pts);
    const a = vector(pts[n - 1][0], vOuter) * millimeter;
    const b = vector(pts[0][0], vOuter) * millimeter;
    skFitSpline(sk, "c", { "points" : p });
    skLineSegment(sk, "l1", { "start" : p[n - 1], "end" : a });
    skLineSegment(sk, "l2", { "start" : a, "end" : b });
    skLineSegment(sk, "l3", { "start" : b, "end" : p[0] });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : pl.normal,
                "endBound" : BoundingType.BLIND, "endDepth" : depth * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : bodies(id + "sk") });
}

// Sleeve tabs: for each strip (top, bottom, left, right) two 15 mm wide boxes [corner a, corner b] spanning x xa..xa+3,
// the strip's 3 mm thickness grown by e on every side across x (e = 0: the tabs; e = clr/2: the slots they go in).
function sleeveTabs(xa is number, e is number) returns array
{
    const W = 87.3;
    const H = 66.3;
    var out = [];
    for (var j = 0; j < 4; j += 1)
    {
        var pair = [];
        for (var c in [-1, 1])
        {
            if (j < 2)
            {
                const z0 = j == 0 ? ZC + H : ZC - H - T;
                pair = append(pair, [[xa, c * 40 - 7.5 - e, z0 - e], [xa + 3, c * 40 + 7.5 + e, z0 + T + e]]);
            }
            else
            {
                const y0 = j == 2 ? W : -W - T;
                pair = append(pair, [[xa, y0 - e, ZC + c * 30 - 7.5 - e], [xa + 3, y0 + T + e, ZC + c * 30 + 7.5 + e]]);
            }
        }
        out = append(out, pair);
    }
    return out;
}

// Contraction bend curve at station x: half-height (tb, top/bottom sheets) or half-width (side sheets) of the passage.
function contrR(x is number, tb is boolean) returns number
{
    const t = min(max((x + 378) / 378, 0), 1);
    const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
    return tb ? (309 - 183 * f) / 2 : (412 - 244 * f) / 2;
}

// Distance along a contraction sheet from its inlet edge (x = -378) to station x (its flat-pattern coordinate).
function sheetLen(x is number, tb is boolean) returns number
{
    var s = 0;
    var x0 = -378;
    var r0 = contrR(-378, tb);
    const n = 200;
    for (var k = 1; k <= n; k += 1)
    {
        const xx = -378 + (x + 378) * k / n;
        const rr = contrR(xx, tb);
        s += sqrt((xx - x0) ^ 2 + (rr - r0) ^ 2);
        x0 = xx;
        r0 = rr;
    }
    return s;
}

// Score lines on the top face (z = t) of a flat pattern: segments [[x0, y0], [x1, y1]] split the face, so they come out
// in the DXF as open lines (laser them at score power, not cut).
function scoreLines(context is Context, id is Id, body is Query, segs is array, t is number)
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(mmv(0, 0, t), vector(0, 0, 1), vector(1, 0, 0)) });
    for (var i = 0; i < size(segs); i += 1)
    {
        skLineSegment(sk, "l" ~ i, { "start" : vector(segs[i][0][0], segs[i][0][1]) * millimeter, "end" : vector(segs[i][1][0], segs[i][1][1]) * millimeter });
    }
    skSolve(sk);
    const top = qCoincidesWithPlane(qOwnedByBody(body, EntityType.FACE), plane(mmv(0, 0, t), vector(0, 0, 1)));
    opSplitFace(context, id + "sp", { "faceTargets" : top, "edgeTools" : qCreatedBy(id + "sk", EntityType.EDGE), "direction" : vector(0, 0, 1) });
    opDeleteBodies(context, id + "del", { "entities" : bodies(id + "sk") });
}

// Flat pattern of a sheet bent one way: stations xs, distance of the sheet from the duct axis rs (the bend curve),
// half-width across the bend hw. Returns outline points [s, v] with s = distance along the sheet.
function unroll(xs is array, rs is array, hw is array) returns array
{
    var s = 0;
    var up = [];
    var dn = [];
    for (var i = 0; i < size(xs); i += 1)
    {
        if (i > 0)
        {
            s += sqrt((xs[i] - xs[i - 1]) ^ 2 + (rs[i] - rs[i - 1]) ^ 2);
        }
        up = append(up, [s, hw[i]]);
        dn = append(dn, [s, -hw[i]]);
    }
    for (var i = size(dn) - 1; i >= 0; i -= 1)
    {
        up = append(up, dn[i]);
    }
    return up;
}

// Closed outline (points [x, y]) on the XY plane, extruded t upwards.
function flatPoly(context is Context, id is Id, pts is array, t is number)
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : XY_PLANE });
    var p = [];
    for (var q in pts)
    {
        p = append(p, vector(q[0], q[1]) * millimeter);
    }
    p = append(p, p[0]);
    skPolyline(sk, "p", { "points" : p });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : vector(0, 0, 1),
                "endBound" : BoundingType.BLIND, "endDepth" : t * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : bodies(id + "sk") });
}

// How to lay one part flat: largest planar face down, longest straight edge of that face along x.
// Returns its flat footprint w x h and the nesting openings in footprint coordinates.
function flatInfo(context is Context, e is map) returns map
{
    const q = e.q;
    const faces = evaluateQuery(context, qGeometry(qOwnedByBody(q, EntityType.FACE), GeometryType.PLANE));
    var best = faces[0];
    var bestA = 0 * meter * meter;
    for (var f in faces)
    {
        const a = evArea(context, { "entities" : f });
        if (a > bestA)
        {
            bestA = a;
            best = f;
        }
    }
    const pl = evPlane(context, { "face" : best });
    var dir = pl.x;
    var bestL = 0 * meter;
    for (var ed in evaluateQuery(context, qGeometry(qAdjacent(best, AdjacencyType.EDGE, EntityType.EDGE), GeometryType.LINE)))
    {
        const len = evLength(context, { "entities" : ed });
        if (len > bestL)
        {
            bestL = len;
            dir = evLine(context, { "edge" : ed }).direction;
        }
    }
    const zAx = -pl.normal;
    dir = normalize(dir - dot(dir, zAx) * zAx);
    const cs = coordSystem(pl.origin, dir, zAx);
    const T0 = fromWorld(cs);
    const bx = evBox3d(context, { "topology" : q, "cSys" : cs, "tight" : true });
    const mn = bx.minCorner / millimeter;
    const mx = bx.maxCorner / millimeter;
    var holes = [];
    if (e.holes != undefined)
    {
        for (var hp in e.holes)
        {
            const a = (T0 * mmv(hp[0][0], hp[0][1], hp[0][2])) / millimeter;
            const b = (T0 * mmv(hp[1][0], hp[1][1], hp[1][2])) / millimeter;
            holes = append(holes, [min(a[0], b[0]) - mn[0], min(a[1], b[1]) - mn[1], max(a[0], b[0]) - mn[0], max(a[1], b[1]) - mn[1]]);
        }
    }
    return { "q" : q, "T0" : T0, "mn" : mn, "mx" : mx, "w" : mx[0] - mn[0], "h" : mx[1] - mn[1], "holes" : holes, "nm" : e.nm };
}

// Move a part (flatInfo p) so its flat footprint starts at (px, py) on z = 0, turned 90 degrees if rot.
function placeFlat(context is Context, id is Id, p is map, px is number, py is number, rot is boolean)
{
    var R = identityTransform();
    var x0 = p.mn[0];
    var y0 = p.mn[1];
    if (rot)
    {
        R = rotationAround(line(mmv(0, 0, 0), vector(0, 0, 1)), 90 * degree);
        x0 = -p.mx[1];
        y0 = p.mn[0];
    }
    const tr = transform(mmv(px - x0, py - y0, -p.mn[2])) * R * p.T0;
    opTransform(context, id, { "bodies" : p.q, "transform" : tr });
}

function bedOutline(context is Context, id is Id, x0 is number, y0 is number, bedX is number, bedY is number)
{
    const sk = newSketchOnPlane(context, id, { "sketchPlane" : XY_PLANE });
    skRectangle(sk, "r", { "firstCorner" : vector(x0, y0) * millimeter, "secondCorner" : vector(x0 + bedX, y0 + bedY) * millimeter });
    skSolve(sk);
}

function without(arr is array, k is number) returns array
{
    var out = [];
    for (var i = 0; i < size(arr); i += 1)
    {
        if (i != k)
        {
            out = append(out, arr[i]);
        }
    }
    return out;
}

// Pack all laser and PET parts onto beds: one row of beds per material (acrylic, plywood, PET),
// each bed outlined by a sketch rectangle. Largest parts first; each part goes into the free rectangle
// it fills best on any bed (either way round), and the openings of ring-shaped parts (ribs, frames,
// the hatch opening) become free space for smaller parts. Parts that fit no bed go to the right of
// the row, in red. Returns a one-line summary (shown as the feature's info message).
function layFlat(context is Context, id is Id, items is array, bedX is number, bedY is number) returns string
{
    var report = "";
    const GAP = 6;
    const SG = 60;
    const mats = ["ACR", "PLY", "PET"];
    var n = 0;
    var Y0 = 0;
    for (var g = 0; g < size(mats); g += 1)
    {
        var parts = [];
        for (var it in items)
        {
            if (it.m == mats[g])
            {
                parts = append(parts, flatInfo(context, it));
            }
        }
        if (size(parts) == 0)
        {
            continue;
        }
        parts = sort(parts, function(a, b)
            {
                return b.w * b.h - a.w * a.h;
            });
        var beds = [];   // per bed: free rectangles [x, y, w, h]; a part needs (w + GAP) x (h + GAP)
        var big = [];
        for (var p in parts)
        {
            const fitsN = p.w + 2 * GAP <= bedX && p.h + 2 * GAP <= bedY;
            const fitsR = p.h + 2 * GAP <= bedX && p.w + 2 * GAP <= bedY;
            if (!fitsN && !fitsR)
            {
                big = append(big, p);
                continue;
            }
            var bs = -1;
            var bi = -1;
            var br = false;
            var bestScore = inf;
            for (var s = 0; s < size(beds); s += 1)
            {
                for (var i = 0; i < size(beds[s]); i += 1)
                {
                    const cand = beds[s][i];
                    for (var r in [false, true])
                    {
                        const cw = r ? p.h : p.w;
                        const chh = r ? p.w : p.h;
                        if (cw + GAP <= cand[2] + 1e-6 && chh + GAP <= cand[3] + 1e-6)
                        {
                            const score = cand[2] * cand[3] - (cw + GAP) * (chh + GAP);
                            if (score < bestScore)
                            {
                                bestScore = score;
                                bs = s;
                                bi = i;
                                br = r;
                            }
                        }
                    }
                }
            }
            if (bs < 0)
            {
                beds = append(beds, [[GAP, GAP, bedX - GAP, bedY - GAP]]);
                bs = size(beds) - 1;
                bi = 0;
                br = !fitsN || (fitsR && p.h > p.w);
            }
            const fr = beds[bs][bi];
            const w = br ? p.h : p.w;
            const h = br ? p.w : p.h;
            const W = w + GAP;
            const H = h + GAP;
            var free = without(beds[bs], bi);
            const rw = fr[2] - W;
            const th = fr[3] - H;
            var pieces = rw < th ? [[fr[0] + W, fr[1], rw, H], [fr[0], fr[1] + H, fr[2], th]] : [[fr[0] + W, fr[1], rw, fr[3]], [fr[0], fr[1] + H, W, th]];
            for (var hl in p.holes)
            {
                // opening in bed coordinates (footprint coordinates, turned if the part is turned)
                var hr = [fr[0] + hl[0], fr[1] + hl[1], fr[0] + hl[2], fr[1] + hl[3]];
                if (br)
                {
                    hr = [fr[0] + h - hl[3], fr[1] + hl[0], fr[0] + h - hl[1], fr[1] + hl[2]];
                }
                pieces = append(pieces, [hr[0] + GAP, hr[1] + GAP, hr[2] - hr[0] - GAP, hr[3] - hr[1] - GAP]);
            }
            for (var pc in pieces)
            {
                if (pc[2] > 10 && pc[3] > 10)
                {
                    free = append(free, pc);
                }
            }
            beds[bs] = free;
            placeFlat(context, id + ("t" ~ n), p, bs * (bedX + SG) + fr[0], Y0 + fr[1], br);
            n += 1;
        }
        for (var s = 0; s < size(beds); s += 1)
        {
            bedOutline(context, id + ("bed" ~ g ~ "s" ~ s), s * (bedX + SG), Y0, bedX, bedY);
        }
        var bx = size(beds) * (bedX + SG);
        var bigH = 0;
        for (var p in big)
        {
            const rot = p.h > p.w;
            placeFlat(context, id + ("t" ~ n), p, bx, Y0 + GAP, rot);
            n += 1;
            tagQ(context, p.q, p.nm ~ " [BIGGER THAN BED: split or cut elsewhere]", color(0.9, 0.1, 0.1));
            bx += (rot ? p.h : p.w) + GAP;
            bigH = max(bigH, rot ? p.w : p.h);
        }
        report = report ~ mats[g] ~ ": " ~ size(parts) ~ " parts on " ~ size(beds) ~ " beds" ~ (size(big) > 0 ? ", " ~ size(big) ~ " too big" : "") ~ ". ";
        Y0 -= max(bedY, bigH + GAP) + 150;
    }
    return report;
}

// Hexagon (across flats af) centred on (x, y) as polygon points [x, y].
function hexPts(x is number, y is number, af is number) returns array
{
    const R = af / sqrt(3);
    var p = [];
    for (var k = 0; k < 6; k += 1)
    {
        p = append(p, [x + R * cos(k * 60 * degree), y + R * sin(k * 60 * degree)]);
    }
    return p;
}

// M6 foot mount in a two-layer plywood plate whose lower layer is zBot..zBot+3: a hex pocket through the lower layer
// holds a standard M6 nut (10 AF x 5, glued in, 2 mm proud below), the upper layer has a 6.6 mm hole for the stud,
// and the foot's load pushes the nut up against the upper layer. A second M6 nut on the stud, tightened up against
// the glued nut, locks the foot (it presses the glued nut further in, never out). Returns both nuts.
function hexNutMount(context is Context, id is Id, x is number, y is number, zBot is number, ply is Query, clr is number) returns Query
{
    polysExtrude(context, id + "pk", xyPlane(zBot - 0.5), [hexPts(x, y, 10 + clr)], 3.5);
    cyl(context, id + "ho", [x, y, zBot + 2.9], [x, y, zBot + 6.5], 6.6);
    cut(context, id + "c", ply, qUnion([bodies(id + "pk"), bodies(id + "ho")]), false);
    polysExtrude(context, id + "n", xyPlane(zBot - 2), [hexPts(x, y, 10)], 5);
    polysExtrude(context, id + "l", xyPlane(zBot - 7), [hexPts(x, y, 10)], 5);
    const q = qUnion([bodies(id + "n"), bodies(id + "l")]);
    cyl(context, id + "bo", [x, y, zBot - 8], [x, y, zBot + 4], 6);
    cut(context, id + "bc", q, bodies(id + "bo"), false);
    return q;
}

// M6 levelling foot: rubber pad on the desk plus bolt up into the part above (top z).
function levelFoot(context is Context, id is Id, x is number, y is number, zTop is number)
{
    cyl(context, id + "pad", [x, y, DESK], [x, y, DESK + 4], 18);
    cyl(context, id + "bolt", [x, y, DESK + 4], [x, y, zTop], 6);
    fuse(context, id + "u", bodies(id));
}

// One 120 x 120 x 38 fan centred at (yc, zc).
function fan(context is Context, id is Id, x0 is number, yc is number, zc is number, n is string, frameColor is Color, rotorColor is Color)
{
    const x1 = x0 + 38;
    blk(context, id + "fr", [x0, yc - 60, zc - 60], [x1, yc + 60, zc + 60]);
    cyl(context, id + "vh", [x0 - 1, yc, zc], [x1 + 1, yc, zc], 116);
    cut(context, id + "vc", bodies(id + "fr"), bodies(id + "vh"), false);
    blk(context, id + "s0", [x1 - 4, yc + 18, zc - 2], [x1, yc + 59, zc + 2]);
    blk(context, id + "s1", [x1 - 4, yc - 59, zc - 2], [x1, yc - 18, zc + 2]);
    blk(context, id + "s2", [x1 - 4, yc - 2, zc + 18], [x1, yc + 2, zc + 59]);
    blk(context, id + "s3", [x1 - 4, yc - 2, zc - 59], [x1, yc + 2, zc - 18]);
    const frame = qUnion([bodies(id + "fr"), bodies(id + "s0"), bodies(id + "s1"), bodies(id + "s2"), bodies(id + "s3")]);
    fuse(context, id + "fu", frame);
    // 4.3 mm mounting holes through the frame corners, 105 mm apart
    var mh = [];
    for (var cy in [-52.5, 52.5])
    {
        for (var cz in [-52.5, 52.5])
        {
            mh = append(mh, [[x0 - 1, yc + cy, zc + cz], [x1 + 1, yc + cy, zc + cz], 4.3]);
        }
    }
    drill(context, id + "mh", frame, mh);
    tagQ(context, frame, "BUY | A5 Fan QFR1212GHE frame " ~ n, frameColor);

    cyl(context, id + "hub", [x0 + 2, yc, zc], [x1 - 4, yc, zc], 40);
    var rotor = [bodies(id + "hub")];
    for (var k = 0; k < 7; k += 1)
    {
        const bid = id + ("b" ~ k);
        blk(context, bid, [-1, -12, 18], [1, 12, 56]);
        const tr = transform(mmv((x0 + x1) / 2 - 1, yc, zc)) *
            rotationAround(line(mmv(0, 0, 0), vector(1, 0, 0)), k * 360 / 7 * degree) *
            rotationAround(line(mmv(0, 0, 0), vector(0, 0, 1)), 35 * degree);
        opTransform(context, bid + "t", { "bodies" : bodies(bid), "transform" : tr });
        rotor = append(rotor, bodies(bid));
    }
    fuse(context, id + "ru", qUnion(rotor));
    tagQ(context, qUnion(rotor), "BUY | A5 Fan rotor " ~ n, rotorColor);
}

annotation { "Feature Type Name" : "MiniWindTunnel" }
export const miniWindTunnel = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "View" }
        definition.view is TunnelView;
        annotation { "Name" : "Laser bed length" }
        isLength(definition.bedX, BED_X_BOUNDS);
        annotation { "Name" : "Laser bed width" }
        isLength(definition.bedY, BED_Y_BOUNDS);
        annotation { "Name" : "Slot clearance" }
        isLength(definition.clr, CLR_BOUNDS);
    }
    {
        const WOOD = color(0.80, 0.68, 0.50);
        const PET = color(0.92, 0.90, 0.82, 0.6);
        const PC = color(0.62, 0.80, 1.0, 0.28);
        const STEEL = color(0.45, 0.47, 0.50);
        const ALU = color(0.78, 0.80, 0.84);
        const BLACK = color(0.12, 0.12, 0.14);
        const DARK = color(0.25, 0.25, 0.28);
        const CELLC = color(0.70, 0.72, 0.60);
        const PRINT = color(0.95, 0.55, 0.15);
        const RED = color(0.80, 0.08, 0.08);
        const WHITE = color(0.95, 0.95, 0.95);
        const BRASS = color(0.80, 0.62, 0.25);
        const SILICONE = color(0.92, 0.92, 0.88, 0.7);
        const DESKC = color(0.72, 0.58, 0.40);
        const SPINE = color(0.62, 0.45, 0.28);
        const HIGHP = color(0.90, 0.30, 0.30, 0.85);
        const LOWP = color(0.30, 0.50, 0.90, 0.85);
        const wallNames = ["t", "b", "l", "r"];
        const wallLabels = ["top", "bottom", "left", "right"];
        var L = [];   // laser-cut and PET parts, one body per entry (for the laser view)
        const clr = definition.clr / millimeter;   // slot clearance (total play per slot)
        const SCREW = color(0.55, 0.57, 0.60);

        // ---------- A1 inlet bell: 4 PET sheets bent over 8 plywood gussets, 4 plywood lip strips in front ----------
        // Elliptic lip, 63 long x 42 radial. Each sheet bends one way only, so it is cut flat (pattern in the laser view).
        var bx = [];
        var bw = [];
        var bh = [];
        for (var k = 0; k <= 8; k += 1)
        {
            const phi = (90 - 11.25 * k) * degree;
            const d = 42 * (1 - cos(phi));
            bx = append(bx, -633 - 63 * sin(phi));
            bw = append(bw, 412 + 2 * d);
            bh = append(bh, 309 + 2 * d);
        }
        ductWalls(context, id + "bell", bx, bw, bh, SH);
        for (var j = 0; j < 4; j += 1)
        {
            tag(context, id + "bell" + wallNames[j], "PET | A1 Inlet bell sheet " ~ wallLabels[j] ~ " (cut from its flat pattern)", PET);
        }
        const HO = 205.5;   // lip strips and gussets: outer half-height
        const WO = 257;     // outer half-width
        // Lip: two glued 3 mm layers of four strips each (the one-piece ring, 514 x 411, does not fit the bed).
        // Layer 1 (x -699..-696): top and bottom run full width. Layer 2 (x -702..-699): the sides run full height.
        // So the corner seams of the two layers are staggered and every corner is lapped.
        blk(context, id + "lip1t", [-699, -WO, ZC + 196.5], [-696, WO, ZC + HO]);
        blk(context, id + "lip1b", [-699, -WO, ZC - HO], [-696, WO, ZC - 196.5]);
        blk(context, id + "lip1l", [-699, 248, ZC - 196.5], [-696, WO, ZC + 196.5]);
        blk(context, id + "lip1r", [-699, -WO, ZC - 196.5], [-696, -248, ZC + 196.5]);
        blk(context, id + "lip2t", [-702, -248, ZC + 196.5], [-699, 248, ZC + HO]);
        blk(context, id + "lip2b", [-702, -248, ZC - HO], [-699, 248, ZC - 196.5]);
        blk(context, id + "lip2l", [-702, 248, ZC - HO], [-699, WO, ZC + HO]);
        blk(context, id + "lip2r", [-702, -WO, ZC - HO], [-699, -248, ZC + HO]);
        // gussets: inner edge follows the outside of the sheet, outer edge straight; a tab on the front edge goes
        // through a closed slot in lip layer 1, the tail is glued onto the settling chamber inside a notch in the inlet collar
        var gTop = [];
        var gBot = [];
        var gL = [];
        var gR = [];
        for (var k = 0; k <= 8; k += 1)
        {
            gTop = append(gTop, [bx[k], ZC + bh[k] / 2 + SH + 0.3]);
            gBot = append(gBot, [bx[k], ZC - bh[k] / 2 - SH - 0.3]);
            gL = append(gL, [bx[k], bw[k] / 2 + SH + 0.3]);
            gR = append(gR, [bx[k], -bw[k] / 2 - SH - 0.3]);
        }
        var lipSlots = [];
        var icolNotch = [];
        const e2 = clr / 2;
        for (var i = 0; i < 8; i += 1)
        {
            const gid = id + ("bg" ~ i);
            const s = i % 2 == 0 ? 1 : -1;
            if (i < 4)
            {
                // top (i 0, 1) and bottom (i 2, 3) gussets in planes y = +-130
                const c = s * 130;
                const up = i < 2;
                curveBoard(context, gid + "c", plane(mmv(0, c + 1.5, 0), vector(0, -1, 0), vector(1, 0, 0)), up ? gTop : gBot, up ? ZC + HO : ZC - HO, 3);
                blk(context, gid + "e", [-633, c - 1.5, up ? ZC + 157.5 : ZC - HO], [-603, c + 1.5, up ? ZC + HO : ZC - 157.5]);
                blk(context, gid + "t", [-699, c - 1.5, up ? ZC + 199.5 : ZC - 204], [-696, c + 1.5, up ? ZC + 204 : ZC - 199.5]);
                lipSlots = append(lipSlots, [[-699.5, c - 1.5 - e2, up ? ZC + 199.5 - e2 : ZC - 204 - e2], [-695.5, c + 1.5 + e2, up ? ZC + 204 + e2 : ZC - 199.5 + e2]]);
                icolNotch = append(icolNotch, [[-634, c - 1.5 - e2, up ? ZC + 157 : ZC - 161], [-603 + e2, c + 1.5 + e2, up ? ZC + 161 : ZC - 157]]);
            }
            else
            {
                // left (i 4, 5) and right (i 6, 7) gussets in planes z = axis +-90
                const c = ZC + s * 90;
                const lft = i < 6;
                curveBoard(context, gid + "c", plane(mmv(0, 0, c - 1.5), vector(0, 0, 1), vector(1, 0, 0)), lft ? gL : gR, lft ? WO : -WO, 3);
                blk(context, gid + "e", [-633, lft ? 209 : -WO, c - 1.5], [-603, lft ? WO : -209, c + 1.5]);
                blk(context, gid + "t", [-699, lft ? 250.5 : -255.5, c - 1.5], [-696, lft ? 255.5 : -250.5, c + 1.5]);
                lipSlots = append(lipSlots, [[-699.5, lft ? 250.5 - e2 : -255.5 - e2, c - 1.5 - e2], [-695.5, lft ? 255.5 + e2 : -250.5 + e2, c + 1.5 + e2]]);
                icolNotch = append(icolNotch, [[-634, lft ? 208.5 : -212.5, c - 1.5 - e2], [-603 + e2, lft ? 212.5 : -208.5, c + 1.5 + e2]]);
            }
            fuse(context, gid + "u", bodies(gid));
            L = append(L, lc(context, bodies(gid), "PLY", "A1 Bell gusset " ~ (i + 1) ~ " (tab through lip layer 1)", SPINE));
        }
        var lip1 = [];
        var lip2 = [];
        for (var j = 0; j < 4; j += 1)
        {
            lip1 = append(lip1, bodies(id + ("lip1" ~ wallNames[j])));
            lip2 = append(lip2, bodies(id + ("lip2" ~ wallNames[j])));
        }
        var slotT = [];
        for (var i = 0; i < size(lipSlots); i += 1)
        {
            blk(context, id + ("lipS" ~ i), lipSlots[i][0], lipSlots[i][1]);
            slotT = append(slotT, bodies(id + ("lipS" ~ i)));
        }
        cut(context, id + "lipSc", qUnion(lip1), qUnion(slotT), false);
        drill(context, id + "lipDw", qUnion(concatenateArrays([lip1, lip2])), [[[-703, 0, ZC + 201], [-695, 0, ZC + 201], DOWEL], [[-703, 0, ZC - 201], [-695, 0, ZC - 201], DOWEL]]);
        for (var j = 0; j < 4; j += 1)
        {
            L = append(L, lc(context, bodies(id + ("lip1" ~ wallNames[j])), "PLY", "A1 Bell lip layer 1 of 2, strip " ~ wallLabels[j] ~ (j < 2 ? " (full width, gusset slots)" : " (gusset slots)"), WOOD));
            L = append(L, lc(context, bodies(id + ("lip2" ~ wallNames[j])), "PLY", "A1 Bell lip layer 2 of 2, strip " ~ wallLabels[j] ~ (j < 2 ? "" : " (full height)"), WOOD));
        }
        // Inlet collar: four strips with finger-jointed corners glued round the chamber's inlet end (x -633..-593).
        // Each gusset tail sits in a notch that is closed at its downstream end, so the tail is glued on three sides.
        boxPanels(context, id + "icol", -633, -593, 418, 315, ZC, clr);
        var nT = [];
        for (var i = 0; i < size(icolNotch); i += 1)
        {
            blk(context, id + ("icN" ~ i), icolNotch[i][0], icolNotch[i][1]);
            nT = append(nT, bodies(id + ("icN" ~ i)));
        }
        cut(context, id + "icNc", bodies(id + "icol"), qUnion(nT), false);
        for (var j = 0; j < 4; j += 1)
        {
            L = append(L, lc(context, bodies(id + "icol" + wallNames[j]), "PLY", "A1 Inlet collar strip " ~ wallLabels[j] ~ " (notched for 2 gusset tails)", WOOD));
        }

        // ---------- A1 settling chamber (finger-jointed plywood), honeycomb, screens in pull-out frames ----------
        boxPanels(context, id + "set", -633, -378, 412, 309, ZC, clr);
        const scrX = [-513, -450];
        const FW = 199.7;          // screen frame half-width: 0.3 mm inside the roof-slot ends and the side-rail grooves
        const SLW = 200;           // roof slot half-length (6 mm short of the walls, so the roof stays one piece)
        const F0 = ZC - 154.5;     // chamber floor (inside)
        const G2 = 3.5 + clr;      // half-width of the roof slot and rail grooves the 7 mm frame pair slides in
        var slotQ = [];
        for (var i = 0; i < 2; i += 1)
        {
            blk(context, id + ("slot" ~ i), [scrX[i] - G2, -SLW, ZC + 153], [scrX[i] + G2, SLW, ZC + 159]);
            slotQ = append(slotQ, bodies(id + ("slot" ~ i)));
        }
        // 1 mm static-tap holes at x = -420 (fittings glued on outside)
        cyl(context, id + "sth0", [-420, 0, ZC + 153], [-420, 0, ZC + 159], 1);
        cyl(context, id + "sth1", [-420, 0, ZC - 159], [-420, 0, ZC - 153], 1);
        cyl(context, id + "sth2", [-420, 205, ZC], [-420, 210, ZC], 1);
        cyl(context, id + "sth3", [-420, -210, ZC], [-420, -205, ZC], 1);
        cut(context, id + "setc", bodies(id + "set"), qUnion(append(slotQ, qUnion([bodies(id + "sth0"), bodies(id + "sth1"), bodies(id + "sth2"), bodies(id + "sth3")]))), false);
        for (var j = 0; j < 4; j += 1)
        {
            L = append(L, lc(context, bodies(id + "set" + wallNames[j]), "PLY", "A1 Settling chamber panel " ~ wallLabels[j] ~ (j == 0 ? " (2 screen slots)" : (j == 1 ? " (4 cradle-tab slots)" : "")), WOOD));
        }
        blk(context, id + "hc", [-616, -206, ZC - 154.5], [-576, 206, ZC + 154.5]);
        tag(context, id + "hc", "3DP | A1 Honeycomb (printed hex tiles, or 6 mm straws; 40 deep)", color(0.95, 0.93, 0.75, 0.55));
        // Screen rails at each station, glued to the floor and both side walls; they fill the gap between the frame
        // edges and the walls (no bypass) and their grooves hold the frame pair square in x.
        // Floor rail: three layers stacked up from the floor, wall to wall; layer 3 has a closed slot the frame stands in.
        // Side rails: three layers stacked in from each wall, standing on the floor rail; layer 3 has the groove
        // (open at the roof, closed at the bottom by a 3 mm bridge; the frame's bottom corners are notched to clear it).
        const railY = [[203, 206], [200, 203], [197, 200]];
        for (var i = 0; i < 2; i += 1)
        {
            const xs = scrX[i];
            const rid = id + ("rail" ~ i);
            for (var m = 0; m < 3; m += 1)
            {
                blk(context, rid + ("f" ~ m), [xs - 12, -206, F0 + 3 * m], [xs + 12, 206, F0 + 3 * m + 3]);
                blk(context, rid + ("l" ~ m), [xs - 12, railY[m][0], F0 + 9], [xs + 12, railY[m][1], ZC + 154.5]);
                blk(context, rid + ("r" ~ m), [xs - 12, -railY[m][1], F0 + 9], [xs + 12, -railY[m][0], ZC + 154.5]);
            }
            blk(context, rid + "gf", [xs - G2, -196.7, F0 + 5], [xs + G2, 196.7, F0 + 10]);
            blk(context, rid + "gl", [xs - G2, 196, F0 + 12], [xs + G2, 201, ZC + 155]);
            blk(context, rid + "gr", [xs - G2, -201, F0 + 12], [xs + G2, -196, ZC + 155]);
            cut(context, rid + "gc", qUnion([bodies(rid + "f2"), bodies(rid + "l2"), bodies(rid + "r2")]),
                    qUnion([bodies(rid + "gf"), bodies(rid + "gl"), bodies(rid + "gr")]), false);
            drill(context, rid + "dwf", qUnion([bodies(rid + "f0"), bodies(rid + "f1"), bodies(rid + "f2")]),
                    [[[xs + 8, 150, F0 - 1], [xs + 8, 150, F0 + 10], DOWEL], [[xs - 8, -150, F0 - 1], [xs - 8, -150, F0 + 10], DOWEL]]);
            drill(context, rid + "dwl", qUnion([bodies(rid + "l0"), bodies(rid + "l1"), bodies(rid + "l2")]),
                    [[[xs + 8, 196, ZC + 140], [xs + 8, 207, ZC + 140], DOWEL], [[xs - 8, 196, ZC - 125], [xs - 8, 207, ZC - 125], DOWEL]]);
            drill(context, rid + "dwr", qUnion([bodies(rid + "r0"), bodies(rid + "r1"), bodies(rid + "r2")]),
                    [[[xs + 8, -207, ZC + 140], [xs + 8, -196, ZC + 140], DOWEL], [[xs - 8, -207, ZC - 125], [xs - 8, -196, ZC - 125], DOWEL]]);
            for (var m = 0; m < 3; m += 1)
            {
                const ly = " layer " ~ (m + 1) ~ " of 3" ~ (m == 2 ? " (groove)" : "");
                L = append(L, lc(context, bodies(rid + ("f" ~ m)), "PLY", "A1 Screen " ~ (i + 1) ~ " floor rail" ~ ly, WOOD));
                L = append(L, lc(context, bodies(rid + ("l" ~ m)), "PLY", "A1 Screen " ~ (i + 1) ~ " left rail" ~ ly, WOOD));
                L = append(L, lc(context, bodies(rid + ("r" ~ m)), "PLY", "A1 Screen " ~ (i + 1) ~ " right rail" ~ ly, WOOD));
            }
        }
        for (var i = 0; i < 2; i += 1)
        {
            const xs = scrX[i];
            const sid = id + ("scr" ~ i);
            // frame pair: stands on floor-rail layer 2, rides in the rail grooves, fills the roof slot; the grip above the roof is narrower
            const fx = [[xs - 3.5, xs - 0.5], [xs + 0.5, xs + 3.5]];
            for (var m = 0; m < 2; m += 1)
            {
                const fid = sid + ("f" ~ (m + 1));
                shellBox(context, fid + "s", [fx[m][0], -FW, F0 + 6], [fx[m][1], FW, ZC + 157.5], [fx[m][0] - 1, -185, ZC - 130], [fx[m][1] + 1, 185, ZC + 139.5]);
                blk(context, fid + "t", [fx[m][0], -150, ZC + 157.5], [fx[m][1], 150, ZC + 165.5]);
                fuse(context, fid + "u", bodies(fid));
            }
            const frames = qUnion([bodies(sid + "f1"), bodies(sid + "f2")]);
            blk(context, sid + "n1", [xs - 4, 196.4, F0 + 5], [xs + 4, 201, F0 + 12.3]);
            blk(context, sid + "n2", [xs - 4, -201, F0 + 5], [xs + 4, -196.4, F0 + 12.3]);
            cut(context, sid + "nc", frames, qUnion([bodies(sid + "n1"), bodies(sid + "n2")]), false);
            drill(context, sid + "dw", frames, [[[xs - 4, 192, ZC - 138], [xs + 4, 192, ZC - 138], DOWEL], [[xs - 4, -192, ZC + 147], [xs + 4, -192, ZC + 147], DOWEL]]);
            for (var m = 0; m < 2; m += 1)
            {
                L = append(L, lch(context, bodies(sid + ("f" ~ (m + 1))), "PLY", "A1 Screen " ~ (i + 1) ~ " frame " ~ (m == 0 ? "front (pulls out through roof slot)" : "back"), WOOD,
                            [[[fx[m][0], -185, ZC - 130], [fx[m][0], 185, ZC + 139.5]]]));
            }
            blk(context, sid + "m", [xs - 0.5, -188, ZC - 140], [xs + 0.5, 188, ZC + 147]);
            tag(context, sid + "m", "BUY | A1 Screen " ~ (i + 1) ~ " mesh (voile or stainless, 60-70 % open), glued between frames", color(0.3, 0.3, 0.32, 0.35));
        }

        // ---------- A2 contraction 6:1, 5th-order profile: 4 PET sheets ----------
        var cx = [];
        var cw = [];
        var ch = [];
        for (var k = 0; k <= 10; k += 1)
        {
            const t = k / 10;
            const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
            cx = append(cx, -378 + 378 * t);
            cw = append(cw, 412 - 244 * f);
            ch = append(ch, 309 - 183 * f);
        }
        ductWalls(context, id + "con", cx, cw, ch, SH);
        for (var j = 0; j < 4; j += 1)
        {
            tag(context, id + "con" + wallNames[j], "PET | A2 Contraction sheet " ~ wallLabels[j] ~ " (cut from its flat pattern)", PET);
        }
        // ribs: each is two 3 mm plywood layers glued (6 mm), half-lapped with the spines
        const GR = 2;   // glue groove: layer 2's opening is this much bigger than the sheet all round
        const ribS = [0, 76, 151, 189, 227, 302, 378];
        var ribs = [];
        var ribSlots = [];
        var spineSlots = [];
        for (var k = 0; k < size(ribS); k += 1)
        {
            const s = ribS[k];
            const t = s / 378;
            const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
            const w = 412 - 244 * f + 2 * SH + 0.4;   // 0.2 mm clearance around the sheets
            const h = 309 - 183 * f + 2 * SH + 0.4;
            const xa = min(max(-378 + s - 3, -378), -6);
            const rid = id + ("rib" ~ k);
            // Layer 1 (upstream) locates the sheet: its opening is sized at its upstream face, so the narrowing
            // sheet rests on its edge and never cuts into the rib. Layer 2's opening is GR larger all round, which
            // leaves a 3 mm deep glue groove between layer 1's downstream face and the sheet: it is filled from the
            // downstream side, so each sheet is bonded to every rib over a 3 mm band instead of along a line.
            // The last rib is the test section's stop face, so it keeps layer 2 tight and has its groove in layer 1
            // (open upstream) instead.
            const gA = k == size(ribS) - 1 ? GR : 0;
            const gB = GR - gA;
            const ho = [ribHole(xa)[0] + gA, ribHole(xa)[1] + gA];
            const hi = [ribHole(xa + 3)[0] + gB, ribHole(xa + 3)[1] + gB];
            shellBox(context, rid + "a", [xa, -w / 2 - 25, ZC - h / 2 - 25], [xa + 3, w / 2 + 25, ZC + h / 2 + 25],
                    [xa - 1, -ho[0], ZC - ho[1]], [xa + 4, ho[0], ZC + ho[1]]);
            shellBox(context, rid + "b", [xa + 3, -w / 2 - 25, ZC - h / 2 - 25], [xa + 6, w / 2 + 25, ZC + h / 2 + 25],
                    [xa + 2, -hi[0], ZC - hi[1]], [xa + 7, hi[0], ZC + hi[1]]);
            ribs = append(ribs, bodies(rid));
            // half-lap slots: rib is notched from its outer edge (12.5 deep) at the middle of each side,
            // spine is notched from its curved inner edge (12.5 deep) at each rib station
            const sid = id + ("rs" ~ k);
            const hs = 3 + clr / 2;   // half-width of the 6 mm slots
            blk(context, sid + "t", [xa - 1, -hs, ZC + h / 2 + 12.5], [xa + 7, hs, ZC + h / 2 + 26]);
            blk(context, sid + "b", [xa - 1, -hs, ZC - h / 2 - 26], [xa + 7, hs, ZC - h / 2 - 12.5]);
            blk(context, sid + "l", [xa - 1, w / 2 + 12.5, ZC - hs], [xa + 7, w / 2 + 26, ZC + hs]);
            blk(context, sid + "r", [xa - 1, -w / 2 - 26, ZC - hs], [xa + 7, -w / 2 - 12.5, ZC + hs]);
            ribSlots = append(ribSlots, bodies(sid));
            const pid = id + ("ps" ~ k);
            const pa = xa - clr / 2;
            const pb = xa + 6 + clr / 2;
            blk(context, pid + "t", [pa, -4, ZC + h / 2 - 4], [pb, 4, ZC + h / 2 + 12.5]);
            blk(context, pid + "b", [pa, -4, ZC - h / 2 - 12.5], [pb, 4, ZC - h / 2 + 4]);
            blk(context, pid + "l", [pa, w / 2 - 4, ZC - 4], [pb, w / 2 + 12.5, ZC + 4]);
            blk(context, pid + "r", [pa, -w / 2 - 12.5, ZC - 4], [pb, -w / 2 + 4, ZC + 4]);
            spineSlots = append(spineSlots, bodies(pid));
        }

        // Four spines, each two 3 mm plywood layers: inner edge = sheet outer surface curve, outer edge straight,
        // so the ribs drop into the slots already spaced and squared. They run 30 mm past the inlet rib
        // (stepping out over the settling chamber, into a notch in the joint collar) and 8 mm past the exit rib (over sleeve 1).
        var vTop = [];
        var vBot = [];
        var vL = [];
        var vR = [];
        for (var k = 0; k <= 20; k += 1)
        {
            const t = k / 20;
            const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
            const x = -378 + 378 * t;
            const h = 309 - 183 * f + 2 * SH + 0.4;
            const w = 412 - 244 * f + 2 * SH + 0.4;
            vTop = append(vTop, [x, ZC + h / 2]);
            vBot = append(vBot, [x, ZC - h / 2]);
            vL = append(vL, [x, w / 2]);
            vR = append(vR, [x, -w / 2]);
        }
        const spines = [
                { "nm" : "spT", "pts" : vTop, "vo" : ZC + 180.5, "ax" : 1, "label" : "A2 Spine top",
                    "e" : [[[-408, -3, ZC + 157.5], [-378, 3, ZC + 180.5]], [[0, -3, ZC + 69.3], [8, 3, ZC + 180.5]]] },
                { "nm" : "spB", "pts" : vBot, "vo" : ZC - 180.5, "ax" : 1, "label" : "A2 Spine bottom (straight edge = assembly datum)",
                    "e" : [[[-408, -3, ZC - 180.5], [-378, 3, ZC - 157.5]], [[0, -3, ZC - 180.5], [8, 3, ZC - 69.3]]] },
                { "nm" : "spL", "pts" : vL, "vo" : 232, "ax" : 2, "label" : "A2 Spine left",
                    "e" : [[[-408, 209, ZC - 3], [-378, 232, ZC + 3]], [[0, 90.3, ZC - 3], [8, 232, ZC + 3]]] },
                { "nm" : "spR", "pts" : vR, "vo" : -232, "ax" : 2, "label" : "A2 Spine right",
                    "e" : [[[-408, -232, ZC - 3], [-378, -209, ZC + 3]], [[0, -232, ZC - 3], [8, -90.3, ZC + 3]]] }
            ];
        var spineQ = [];
        var spineEntries = [];
        for (var j = 0; j < 4; j += 1)
        {
            const sp = spines[j];
            for (var ly = 0; ly < 2; ly += 1)
            {
                const sid = id + sp.nm + (ly == 0 ? "a" : "b");
                var pl = plane(mmv(0, ly == 0 ? 3 : 0, 0), vector(0, -1, 0), vector(1, 0, 0));
                if (sp.ax == 2)
                {
                    pl = plane(mmv(0, 0, ly == 0 ? ZC : ZC - 3), vector(0, 0, 1), vector(1, 0, 0));
                }
                curveBoard(context, sid + "c", pl, sp.pts, sp.vo, 3);
                for (var m = 0; m < 2; m += 1)
                {
                    var a = sp.e[m][0];
                    var b = sp.e[m][1];
                    const mid = (a[sp.ax] + b[sp.ax]) / 2;
                    if (ly == 0)
                    {
                        a[sp.ax] = mid;
                    }
                    else
                    {
                        b[sp.ax] = mid;
                    }
                    blk(context, sid + ("e" ~ m), a, b);
                }
                fuse(context, sid + "u", bodies(sid));
                spineQ = append(spineQ, bodies(sid));
                spineEntries = append(spineEntries, { "q" : bodies(sid), "label" : sp.label ~ " layer " ~ (ly + 1) ~ " of 2" });
            }
        }
        cut(context, id + "ribcut", qUnion(ribs), qUnion(ribSlots), false);
        cut(context, id + "spcut", qUnion(spineQ), qUnion(spineSlots), false);
        // dowel holes: ribs at two opposite corners of the border, spines between ribs 0-1 and 4-5, 6 mm in from the straight edge
        var ribDw = [];
        for (var k = 0; k < size(ribS); k += 1)
        {
            const t = ribS[k] / 378;
            const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
            const w = 412 - 244 * f + 2 * SH + 0.4;
            const h = 309 - 183 * f + 2 * SH + 0.4;
            const xa = min(max(-378 + ribS[k] - 3, -378), -6);
            ribDw = append(ribDw, [[xa - 1, w / 2 + 12.5, ZC + h / 2 + 12.5], [xa + 7, w / 2 + 12.5, ZC + h / 2 + 12.5], DOWEL]);
            ribDw = append(ribDw, [[xa - 1, -w / 2 - 12.5, ZC - h / 2 - 12.5], [xa + 7, -w / 2 - 12.5, ZC - h / 2 - 12.5], DOWEL]);
        }
        drill(context, id + "ribDw", qUnion(ribs), ribDw);
        var spDw = [];
        for (var xd in [-340, -100])
        {
            spDw = append(spDw, [[xd, -4, ZC + 174.5], [xd, 4, ZC + 174.5], DOWEL]);
            spDw = append(spDw, [[xd, -4, ZC - 174.5], [xd, 4, ZC - 174.5], DOWEL]);
            spDw = append(spDw, [[xd, 226, ZC - 4], [xd, 226, ZC + 4], DOWEL]);
            spDw = append(spDw, [[xd, -226, ZC - 4], [xd, -226, ZC + 4], DOWEL]);
        }
        drill(context, id + "spDw", qUnion(spineQ), spDw);
        for (var k = 0; k < size(ribS); k += 1)
        {
            const xa = min(max(-378 + ribS[k] - 3, -378), -6);
            const gA = k == size(ribS) - 1 ? GR : 0;
            const gB = GR - gA;
            const ho = [ribHole(xa)[0] + gA, ribHole(xa)[1] + gA];
            const hi = [ribHole(xa + 3)[0] + gB, ribHole(xa + 3)[1] + gB];
            L = append(L, lch(context, bodies(id + ("rib" ~ k) + "a"), "PLY", "A2 Contraction rib s=" ~ ribS[k] ~ " layer 1 of 2" ~ (gA > 0 ? " (glue groove)" : ""), WOOD,
                        [[[xa, -ho[0], ZC - ho[1]], [xa, ho[0], ZC + ho[1]]]]));
            L = append(L, lch(context, bodies(id + ("rib" ~ k) + "b"), "PLY", "A2 Contraction rib s=" ~ ribS[k] ~ " layer 2 of 2" ~ (gB > 0 ? " (glue groove)" : " (test-section stop face)"), WOOD,
                        [[[xa + 3, -hi[0], ZC - hi[1]], [xa + 3, hi[0], ZC + hi[1]]]]));
        }
        for (var e in spineEntries)
        {
            L = append(L, lc(context, e.q, "PLY", e.label, SPINE));
        }
        // Joint collar: rib 0 only covers 1.8 mm of the chamber panels' end grain, so a frame of four 3 mm plywood strips
        // with finger-jointed corners (3 fingers each) is glued around the outside of the chamber's outlet end, butting
        // rib 0's upstream face. Each strip has a closed notch the spine tab sits in (glued on three sides).
        // The collar stops at x = -414, clear of the static-tap ring at x = -420.
        boxPanels(context, id + "col", -414, -378, 418, 315, ZC, clr);
        const hn = 3 + clr / 2;
        blk(context, id + "colN0", [-408 - clr / 2, -hn, ZC + 157], [-377, hn, ZC + 161]);
        blk(context, id + "colN1", [-408 - clr / 2, -hn, ZC - 161], [-377, hn, ZC - 157]);
        blk(context, id + "colN2", [-408 - clr / 2, 208.5, ZC - hn], [-377, 212.5, ZC + hn]);
        blk(context, id + "colN3", [-408 - clr / 2, -212.5, ZC - hn], [-377, -208.5, ZC + hn]);
        cut(context, id + "colc", bodies(id + "col"), qUnion([bodies(id + "colN0"), bodies(id + "colN1"), bodies(id + "colN2"), bodies(id + "colN3")]), false);
        for (var j = 0; j < 4; j += 1)
        {
            L = append(L, lc(context, bodies(id + "col" + wallNames[j]), "PLY", "A2 Joint collar strip " ~ wallLabels[j] ~ " (chamber to rib 0, notched for spine)", WOOD));
        }

        // ---------- A3 test section 168 x 126 x 336: flat 3 mm clear acrylic panels (laser-cut, solvent-glued) ----------
        // The side panels run down past the floor at x 87..273 and form the side walls of the balance box (C),
        // so the test section and the balance are one module with no separate plenum.
        // Floor and walls are finger-jointed along both bottom corners (17 fingers of ~20 mm; the walls own the end ones),
        // so the panels square themselves while the capillary solvent cement is run in. Where a wall continues down into
        // the balance box, the floor's fingers pass through slots in the wall.
        blk(context, id + "tsF", [0, -87, -3], [336, 87, 0]);
        // the box part of each side wall has two 20 mm tabs (x 125-145 and 215-235) that go down through the tray (C)
        const sideProfile = [[0, -3], [87, -3], [87, -89], [125, -89], [125, -103], [145, -103], [145, -89], [215, -89], [215, -103], [235, -103], [235, -89],
                [273, -89], [273, -3], [336, -3], [336, 129], [0, 129]];
        sideExtrude(context, id + "tsL", sideProfile, 84, 87);
        sideExtrude(context, id + "tsR", sideProfile, -87, -84);
        const nTs = 17;
        for (var sd = 0; sd < 2; sd += 1)
        {
            const y0 = sd == 0 ? 84 : -87;
            var toFloor = [];
            var toWall = [];
            for (var k = 0; k < nTs; k += 1)
            {
                const xa = k == 0 ? -0.5 : 336 * k / nTs - clr / 4;
                const xb = k == nTs - 1 ? 336.5 : 336 * (k + 1) / nTs + clr / 4;
                const jid = id + ("tsJ" ~ sd) + ("k" ~ k);
                if (k % 2 == 0)
                {
                    // wall finger: notch the floor
                    blk(context, jid, [xa, sd == 0 ? y0 : y0 - 0.5, -3.5], [xb, sd == 0 ? y0 + 3.5 : y0 + 3, 0.5]);
                    toWall = append(toWall, bodies(jid));
                }
                else
                {
                    // floor finger: slot or notch in the wall
                    blk(context, jid, [xa, sd == 0 ? y0 - 0.5 : y0, -3], [xb, sd == 0 ? y0 + 3 : y0 + 3.5, 0]);
                    toFloor = append(toFloor, bodies(jid));
                }
            }
            cut(context, id + ("tsJf" ~ sd), bodies(id + "tsF"), qUnion(toWall), false);
            cut(context, id + ("tsJw" ~ sd), bodies(id + (sd == 0 ? "tsL" : "tsR")), qUnion(toFloor), false);
        }
        // Roof: welded on like the floor. It is as wide as the walls' outside (174), and the walls run up to its top
        // (z 129); along both top corners they share 17 fingers of about 20 mm (the walls own the end ones), so the closed
        // box is one rigid, sealed piece. The car goes in through the hatch.
        blk(context, id + "tsT" + "p", [0, -87, 126], [336, 87, 129]);
        for (var sd = 0; sd < 2; sd += 1)
        {
            const y0 = sd == 0 ? 84 : -87;
            var toRoof = [];
            var toWallT = [];
            for (var k = 0; k < nTs; k += 1)
            {
                const xa = k == 0 ? -0.5 : 336 * k / nTs - clr / 4;
                const xb = k == nTs - 1 ? 336.5 : 336 * (k + 1) / nTs + clr / 4;
                const jid = id + ("tsK" ~ sd) + ("k" ~ k);
                if (k % 2 == 0)
                {
                    // wall finger: notch the roof
                    blk(context, jid, [xa, sd == 0 ? y0 : y0 - 0.5, 125.5], [xb, sd == 0 ? y0 + 3.5 : y0 + 3, 129.5]);
                    toWallT = append(toWallT, bodies(jid));
                }
                else
                {
                    // roof finger: notch the wall top
                    blk(context, jid, [xa, sd == 0 ? y0 - 0.5 : y0, 126], [xb, sd == 0 ? y0 + 3 : y0 + 3.5, 129.5]);
                    toRoof = append(toRoof, bodies(jid));
                }
            }
            cut(context, id + ("tsKr" ~ sd), bodies(id + "tsT"), qUnion(toWallT), false);
            cut(context, id + ("tsKw" ~ sd), bodies(id + (sd == 0 ? "tsL" : "tsR")), qUnion(toRoof), false);
        }
        blk(context, id + "tsTo", [120, -75, 125], [300, 75, 130]);
        cut(context, id + "tsTc", bodies(id + "tsT"), bodies(id + "tsTo"), false);

        // ---------- A3 car hatch: plug fills the opening (0.5 mm recess), cover rests on a foam gasket ----------
        // Two glued acrylic rectangles and nothing else: the plug locates the hatch in the opening and suction holds
        // it shut (no magnets). A lift tab on the cover overhangs the left wall by 11 mm, so it can be lifted with a finger.
        blk(context, id + "hPlug", [120.3, -74.7, 126.5], [299.7, 74.7, 129.5]);
        L = append(L, lc(context, bodies(id + "hPlug"), "ACR", "A3 Car hatch plug (glued under the cover)", PC));
        blk(context, id + "hCov", [108, -86, 129.5], [312, 86, 132.5]);
        blk(context, id + "hTab", [195, 86, 129.5], [225, 98, 132.5]);
        fuse(context, id + "hFu", qUnion([bodies(id + "hCov"), bodies(id + "hTab")]));
        L = append(L, lc(context, qUnion([bodies(id + "hCov"), bodies(id + "hTab")]), "ACR", "A3 Car hatch cover with lift tab", PC));
        shellBox(context, id + "hGsk", [116, -79, 129], [304, 79, 129.5], [120, -75, 128.9], [300, 75, 129.6]);
        tag(context, id + "hGsk", "BUY | A3 Hatch gasket (2 mm foam tape, compressed)", DARK);
        // Interlock: a wired magnetic door sensor (MC-38 type, 27 x 14 x 8). The switch half is glued on the roof top just
        // upstream of the cover, so it moves with the roof when the roof is shimmed; the magnet half is glued on the cover
        // beside it, 4 mm away. Contacts closed = magnet beside it = hatch shut (D8 reads LOW); lifting the hatch opens them.
        blk(context, id + "hSw", [92, -70, 129], [106, -43, 137]);
        tag(context, id + "hSw", "BUY | D Hatch sensor MC-38, switch half (glued on the roof top; closed when the magnet is beside it; fans off when lifted)", BLACK);
        blk(context, id + "hSm", [110, -70, 132.5], [124, -43, 140.5]);
        tag(context, id + "hSm", "BUY | D Hatch sensor MC-38, magnet half (glued on the cover)", DARK);

        // ---------- H1 slip-joint sleeves: four 3 mm plywood strips each, finger-jointed corners (0.3 mm clearance; tape the seam) ----------
        // Each strip has two 15 mm tabs on the end that meets the module it belongs to; the tabs go 3 mm into slots in
        // that module's face (sleeve 1: layer 2 of the last contraction rib; sleeve 2: layer 1 of the diffuser inlet
        // frame), so each sleeve is keyed and glued into a 6 mm plywood frame instead of butted on its end grain.
        // The tab layout is in sleeveTabs(); the diffuser frame cuts its slots from the same function.
        const sleeves = [[0, 20, "H1 Sleeve 1 (tabs into the last contraction rib)"], [316, 336, "H1 Sleeve 2 (tabs into the diffuser inlet frame)"]];
        for (var i = 0; i < 2; i += 1)
        {
            const x0 = sleeves[i][0];
            const x1 = sleeves[i][1];
            const sid = id + ("sl" ~ (i + 1));
            boxPanels(context, sid, x0, x1, 174.6, 132.6, ZC, clr);
            const tabs = sleeveTabs(i == 0 ? x0 - 3 : x1, 0);
            for (var j = 0; j < 4; j += 1)
            {
                for (var m = 0; m < 2; m += 1)
                {
                    blk(context, sid + ("tab" ~ j ~ m), tabs[j][m][0], tabs[j][m][1]);
                }
                const strip = qUnion([bodies(sid + wallNames[j]), bodies(sid + ("tab" ~ j ~ 0)), bodies(sid + ("tab" ~ j ~ 1))]);
                fuse(context, sid + ("tf" ~ j), strip);
                L = append(L, lc(context, strip, "PLY", sleeves[i][2] ~ " strip " ~ wallLabels[j] ~ " (2 tabs)", WOOD));
            }
        }
        // slots for sleeve 1's tabs in the last rib's layer 2 (x -3..0), closed by layer 1 behind them
        var s1Sl = [];
        const s1T = sleeveTabs(-3, clr / 2);
        for (var j = 0; j < 4; j += 1)
        {
            for (var m = 0; m < 2; m += 1)
            {
                blk(context, id + ("s1sl" ~ j ~ m), s1T[j][m][0], s1T[j][m][1]);
                s1Sl = append(s1Sl, bodies(id + ("s1sl" ~ j ~ m)));
            }
        }
        cut(context, id + "s1slc", bodies(id + ("rib" ~ (size(ribS) - 1)) + "b"), qUnion(s1Sl), false);

        // ---------- B ground plate (3D-printed, one piece), per-car wheel inserts, saddles ----------
        // Printed in PETG upside down (top face on the bed): plate, 4:1 elliptic leading edge and the two flap brackets in
        // one part. Its length follows PRINT_BED; it keeps the full width. Over each wheel is a window with a 2 mm ledge
        // 1.5 mm down. A printed WHEEL INSERT (one per wheel, one set per car) drops into it: its flange fills the window
        // flush, and under it hang a closed well, the opening around the tyre and the post shroud, placed for that car.
        var gpPts = [[GP_X1, 21]];
        for (var k = 0; k <= 12; k += 1)
        {
            const phi = (-90 + 15 * k) * degree;
            gpPts = append(gpPts, [GP_X0 + 6 - 6 * cos(phi), 22.5 + 1.5 * sin(phi)]);
        }
        gpPts = append(gpPts, [GP_X1, 24]);
        sideExtrude(context, id + "gp", gpPts, -83, 83);
        sideExtrude(context, id + "flap", [[294.5, 21], [310, 19.5], [310, 21], [294.5, 24]], -83, 83);
        // flap mount: two brackets printed with the plate; the flap is screwed to them with countersunk M2 screws
        // through slots, so its angle can be set and locked
        var fbQ = [];
        for (var i = 0; i < 2; i += 1)
        {
            const yb = i == 0 ? 40 : -40;
            blk(context, id + ("fb" ~ i), [282, yb - 4, 15], [306, yb + 4, 21]);
            fbQ = append(fbQ, bodies(id + ("fb" ~ i)));
        }
        cut(context, id + "fbc", qUnion(fbQ), bodies(id + "flap"), true);
        blk(context, id + "fbs0", [297, 38.9, 14], [305, 41.1, 22]);
        blk(context, id + "fbs1", [297, -41.1, 14], [305, -38.9, 22]);
        cut(context, id + "fbsc", qUnion(fbQ), qUnion([bodies(id + "fbs0"), bodies(id + "fbs1")]), false);
        drill(context, id + "flapH", bodies(id + "flap"), [[[301, 40, 18], [301, 40, 25], 2.2], [[301, -40, 18], [301, -40, 25], 2.2]]);
        var fsq = [];
        for (var i = 0; i < 2; i += 1)
        {
            const yb = i == 0 ? 40 : -40;
            cyl(context, id + ("fsS" ~ i), [301, yb, 13.4], [301, yb, 22.5], 2);
            pipe(context, id + ("fsN" ~ i), [301, yb, 13.4], [301, yb, 15], 4, 2);
            fsq = append(fsq, bodies(id + ("fsS" ~ i)));
            fsq = append(fsq, bodies(id + ("fsN" ~ i)));
        }
        tagQ(context, qUnion(fsq), "BUY | B Flap screws M2 x 10 countersunk + nuts", SCREW);
        L = append(L, lc(context, bodies(id + "flap"), "ACR", "B Ground plate trailing-edge flap (sand the taper; countersink the 2 M2 holes)", WHITE));

        // windows (cover every wheel position in the car-fit range) and the standoff holes
        const CUPX = 13;    // half-size of an insert's well outside (opening 20 x 10 + 3 mm walls)
        const CUPY = 8;
        const wheels = [[0, -1], [0, 1], [1, -1], [1, 1]];
        const legs = [[GP_X0 + 16, -70], [GP_X0 + 16, 70], [280, -70], [280, 70]];
        var gpCut = [];
        var flOp = [];
        for (var i = 0; i < 4; i += 1)
        {
            const xc = CAR_AXLES[wheels[i][0]];
            const c = wheels[i][1];
            const lx = AX_RANGE + CUPX + 0.5;
            const ly0 = TRACK_MIN / 2 - CUPY - 0.5;
            const ly1 = TRACK_MAX / 2 + CUPY + 0.5;
            const wid = id + ("gwin" ~ i);
            blk(context, wid + "l", [xc - lx, c > 0 ? ly0 : -ly1, 20], [xc + lx, c > 0 ? ly1 : -ly0, 25]);
            blk(context, wid + "u", [xc - lx - 2, c > 0 ? ly0 - 2 : -ly1 - 2, 22.5], [xc + lx + 2, c > 0 ? ly1 + 2 : -ly0 + 2, 25]);
            gpCut = append(gpCut, bodies(wid));
            // test-section floor: opening for the post over the same range
            blk(context, id + ("flop" ~ i), [xc - AX_RANGE - 2.8, c > 0 ? TRACK_MIN / 2 - 2.8 : -TRACK_MAX / 2 - 2.8, -4],
                    [xc + AX_RANGE + 2.8, c > 0 ? TRACK_MAX / 2 + 2.8 : -TRACK_MIN / 2 + 2.8, 1]);
            flOp = append(flOp, bodies(id + ("flop" ~ i)));
            cyl(context, id + ("gpH" ~ i), [legs[i][0], legs[i][1], 20], [legs[i][0], legs[i][1], 25], 3.2);
            gpCut = append(gpCut, bodies(id + ("gpH" ~ i)));
        }
        cut(context, id + "gpc", bodies(id + "gp"), qUnion(gpCut), false);
        cut(context, id + "flopc", bodies(id + "tsF"), qUnion(flOp), false);
        fuse(context, id + "gpu", qUnion([bodies(id + "gp"), qUnion(fbQ)]));
        tagQ(context, qUnion([bodies(id + "gp"), qUnion(fbQ)]), "3DP | B Ground plate with leading edge and flap brackets (one print, top face down)", WHITE);

        // wheel inserts for the planning car, saddles, posts (posts are clamped to the car carrier in the frame plate)
        const TR = 8;
        const ANG = 20.9 * degree;
        const TZ = 31.2;
        const cxo = TR * sin(ANG);
        const czo = TZ - TR * cos(ANG);
        const sl = tan(ANG);
        const HW = 4.5;
        for (var i = 0; i < 4; i += 1)
        {
            const xc = CAR_AXLES[wheels[i][0]];
            const c = wheels[i][1];
            const x = xc;
            const y = c * CAR_TRACK / 2;
            const n = i + 1;
            const lx = AX_RANGE + CUPX + 0.5;
            const ly0 = TRACK_MIN / 2 - CUPY - 0.5;
            const ly1 = TRACK_MAX / 2 + CUPY + 0.5;
            const iid = id + ("ins" ~ i);
            const e = clr / 2;
            blk(context, iid + "pl", [xc - lx + e, (c > 0 ? ly0 : -ly1) + e, 21], [xc + lx - e, (c > 0 ? ly1 : -ly0) - e, 22.5]);
            blk(context, iid + "fl", [xc - lx - 2 + e, (c > 0 ? ly0 - 2 : -ly1 - 2) + e, 22.5], [xc + lx + 2 - e, (c > 0 ? ly1 + 2 : -ly0 + 2) - e, 24]);
            shellBox(context, iid + "cup", [x - CUPX, y - CUPY, 9], [x + CUPX, y + CUPY, 21], [x - 10, y - 5, 12], [x + 10, y + 5, 22]);
            pipe(context, iid + "sh", [x, y, 1], [x, y, 9], 6, 4.6);
            fuse(context, iid + "u", bodies(iid));
            blk(context, id + ("insO" ~ i), [x - 10, y - 5, 20.5], [x + 10, y + 5, 24.5]);
            cyl(context, id + ("insP" ~ i), [x, y, 8], [x, y, 12.5], 4.6);
            cut(context, id + ("insC" ~ i), bodies(iid), qUnion([bodies(id + ("insO" ~ i)), bodies(id + ("insP" ~ i))]), false);
            tag(context, iid, "3DP | B Wheel insert " ~ n ~ " for the planning car (flange, well, post shroud; one set of 4 per car)", DARK);

            sideExtrude(context, id + ("sad" ~ i), [[x - HW, 13], [x + HW, 13], [x + HW, czo + (HW - cxo) * sl],
                        [x, czo - cxo * sl], [x - HW, czo + (HW - cxo) * sl]], y - 4, y + 4);
            // blind 3 mm hole: the M3 rod is screwed into it (tap it, or melt in an M3 heat-set insert instead)
            cyl(context, id + ("sadH" ~ i), [x, y, 12.5], [x, y, 19], 3);
            cut(context, id + ("sadC" ~ i), bodies(id + ("sad" ~ i)), bodies(id + ("sadH" ~ i)), false);
            tag(context, id + ("sad" ~ i), "3DP | B V-saddle " ~ n ~ " (blind M3 hole underneath)", PRINT);

            cyl(context, id + ("tyre" ~ i), [x, y - 3, TZ], [x, y + 3, TZ], 16);
            tag(context, id + ("tyre" ~ i), "BUY | Car tyre " ~ n, BLACK);

            // post: M3 threaded rod clamped to the car carrier by a nut above it and a nut below it
            cyl(context, id + ("post" ~ i), [x, y, -14], [x, y, 19], 3);
            tag(context, id + ("post" ~ i), "BUY | C Saddle post " ~ n ~ " (M3 threaded rod, clamped to the car carrier)", STEEL);
            pipe(context, id + ("pnA" ~ i), [x, y, -8], [x, y, -5.6], 6.2, 3);
            pipe(context, id + ("pnB" ~ i), [x, y, -13.4], [x, y, -11], 6.2, 3);
            tagQ(context, qUnion([bodies(id + ("pnA" ~ i)), bodies(id + ("pnB" ~ i))]), "BUY | C Saddle post " ~ n ~ " M3 nuts (above and below the carrier; set the height)", SCREW);
        }
        // standoffs (M3 female-female): countersunk M3 screw down through the plate, M3 screw up through the floor
        var gsq = [];
        for (var i = 0; i < 4; i += 1)
        {
            pipe(context, id + ("gpl" ~ i), [legs[i][0], legs[i][1], 0], [legs[i][0], legs[i][1], 21], 6, 3);
            tag(context, id + ("gpl" ~ i), "BUY | B Ground plate standoff M3 x 21 female-female " ~ (i + 1), ALU);
            cyl(context, id + ("gsT" ~ i), [legs[i][0], legs[i][1], 17], [legs[i][0], legs[i][1], 24], 3);
            bolt(context, id + ("gsB" ~ i), [legs[i][0], legs[i][1], -3], [legs[i][0], legs[i][1], 4], 3, 5.5, 2);
            gsq = append(gsq, bodies(id + ("gsT" ~ i)));
            gsq = append(gsq, bodies(id + ("gsB" ~ i)));
        }
        tagQ(context, qUnion(gsq), "BUY | B Ground plate screws M3 x 8 (countersunk on top, pan head under the floor)", SCREW);

        // ---------- 1:43 car (planning shape) ----------
        sideExtrude(context, id + "car", [[126, 27], [126, 37], [129, 41], [152, 44], [170, 57], [218, 58], [229, 52], [231, 44], [231, 27]], -19, 19);
        try silent(opFillet(context, id + "car" + "fil", { "entities" : qCreatedBy(id + "car" + "ex", EntityType.EDGE), "radius" : 1.5 * millimeter }));
        tag(context, id + "car", "BUY | 1:43 diecast car (planning shape)", RED);

        // ---------- probes and taps ----------
        cyl(context, id + "pit1", [55, 55, 87], [85, 55, 87], 4);
        cyl(context, id + "pit2", [85, 55, 85], [85, 55, 150], 4);
        cut(context, id + "pitc", bodies(id + "tsT"), bodies(id + "pit2"), true);
        const pitot = qUnion([bodies(id + "pit1"), bodies(id + "pit2")]);
        fuse(context, id + "pitf", pitot);
        tagQ(context, pitot, "BUY | D Pitot tube D4 (brass)", BRASS);

        const taps = [
                [[-420, 209, ZC], [-420, 215, ZC]], [[-420, -209, ZC], [-420, -215, ZC]],
                [[-420, 0, ZC + 157.5], [-420, 0, ZC + 163.5]], [[-420, 0, ZC - 157.5], [-420, 0, ZC - 163.5]],
                [[30, 87, ZC], [30, 93, ZC]], [[30, -87, ZC], [30, -93, ZC]],
                [[30, 0, ZC + 66], [30, 0, ZC + 72]], [[30, 0, ZC - 66], [30, 0, ZC - 72]],
                [[42, -87, 75], [42, -93, 75]], [[126, -87, 75], [126, -93, 75]],
                [[210, -87, 75], [210, -93, 75]], [[294, -87, 75], [294, -93, 75]]
            ];
        var tapQ = [];
        for (var i = 0; i < size(taps); i += 1)
        {
            cyl(context, id + ("tap" ~ i), taps[i][0], taps[i][1], 2.5);
            tapQ = append(tapQ, bodies(id + ("tap" ~ i)));
        }
        tagQ(context, qUnion(tapQ), "BUY | D Wall static tap fittings", BRASS);
        // 1 mm tap holes in the test-section panels (laser-cut, square to the wall)
        const tapHoles = [[[GP_X0 + 16, 70, -4], [GP_X0 + 16, 70, 1]], [[GP_X0 + 16, -70, -4], [GP_X0 + 16, -70, 1]], [[280, 70, -4], [280, 70, 1]], [[280, -70, -4], [280, -70, 1]],
                [[30, 83, ZC], [30, 88, ZC]], [[30, -88, ZC], [30, -83, ZC]], [[30, 0, 125], [30, 0, 130]], [[30, 0, -4], [30, 0, 1]],
                [[42, -88, 75], [42, -83, 75]], [[126, -88, 75], [126, -83, 75]], [[210, -88, 75], [210, -83, 75]], [[294, -88, 75], [294, -83, 75]]];
        var thQ = [];
        for (var i = 0; i < size(tapHoles); i += 1)
        {
            cyl(context, id + ("tth" ~ i), tapHoles[i][0], tapHoles[i][1], i < 4 ? 3.2 : 1);   // first 4: M3 holes for the ground-plate standoffs
            thQ = append(thQ, bodies(id + ("tth" ~ i)));
        }
        cut(context, id + "tthc", qUnion([bodies(id + "tsF"), bodies(id + "tsL"), bodies(id + "tsR"), bodies(id + "tsT")]), qUnion(thQ), false);

        // ---------- C balance box: part of module 2, directly under the test-section floor ----------
        // Walls: the two side panels (tsL/tsR) plus two end walls; floor = removable tray that carries the balance.
        // The box is sealed except through the wheel wells, so its pressure matches the air at the car.
        // Tray layer 1 (z -92..-89) is the box floor under the wall edges (1 mm foam tape between them seals the box);
        // layer 2 (z -89..-86) is a lip that fits inside the four walls, so the tray goes back in the same place.
        // The tray is held on by tabs and wedges: each side wall has two 20 mm tabs that go down through slots in tray
        // layer 1 (which is 6 mm wider than the box, so the slots are closed), and a laser-cut plywood wedge driven
        // through a slot in each tab under the tray pulls the tray up against the walls. Knock the 4 wedges out and the
        // tray drops out with the balance.
        blk(context, id + "bxF" + "a", [87, -93, -92], [273, 93, -89]);
        blk(context, id + "bxF" + "b", [90 + clr, -84 + clr, -89], [270 - clr, 84 - clr, -86]);
        // End walls: as wide as the box outside (174), finger-jointed to the side walls along both vertical corners
        // (5 fingers of about 17 mm; the side walls own the end ones), and two 20 mm tabs up into slots in the floor.
        for (var e = 0; e < 2; e += 1)
        {
            const ex = e == 0 ? 87 : 270;
            const eid = id + ("bxE" ~ (e + 1));
            blk(context, eid + "w", [ex, -87, -89], [ex + 3, 87, -3]);
            for (var c in [-1, 1])
            {
                blk(context, eid + (c > 0 ? "tp" : "tn"), [ex, c * 40 - 10, -3], [ex + 3, c * 40 + 10, 0]);
            }
            fuse(context, eid + "u", bodies(eid));
            var toEnd = [];
            var toSide = [];
            var flSl = [];
            for (var sd = 0; sd < 2; sd += 1)
            {
                const y0 = sd == 0 ? 84 : -87;
                for (var k = 0; k < 5; k += 1)
                {
                    const za = k == 0 ? -89.5 : -89 + 86 * k / 5 - clr / 4;
                    const zb = k == 4 ? -3 : -89 + 86 * (k + 1) / 5 + clr / 4;
                    const jid = id + ("bxJ" ~ e) + ("j" ~ sd ~ k);
                    if (k % 2 == 0)
                    {
                        // side-wall finger: notch the end wall
                        blk(context, jid, [ex - 0.5, sd == 0 ? y0 : y0 - 0.5, za], [ex + 3.5, sd == 0 ? y0 + 3.5 : y0 + 3, zb]);
                        toEnd = append(toEnd, bodies(jid));
                    }
                    else
                    {
                        // end-wall finger: notch the side wall's edge
                        blk(context, jid, [e == 0 ? ex - 0.5 : ex, sd == 0 ? y0 - 0.5 : y0, za], [e == 0 ? ex + 3 : ex + 3.5, sd == 0 ? y0 + 3 : y0 + 3.5, zb]);
                        toSide = append(toSide, bodies(jid));
                    }
                }
            }
            for (var c in [-1, 1])
            {
                blk(context, id + ("bxJ" ~ e) + (c > 0 ? "sp" : "sn"), [ex - clr / 2, c * 40 - 10 - clr / 2, -3.5], [ex + 3 + clr / 2, c * 40 + 10 + clr / 2, 0.5]);
                flSl = append(flSl, bodies(id + ("bxJ" ~ e) + (c > 0 ? "sp" : "sn")));
            }
            cut(context, id + ("bxJ" ~ e) + "ce", bodies(eid), qUnion(toEnd), false);
            cut(context, id + ("bxJ" ~ e) + "cs", qUnion([bodies(id + "tsL"), bodies(id + "tsR")]), qUnion(toSide), false);
            cut(context, id + ("bxJ" ~ e) + "cf", bodies(id + "tsF"), qUnion(flSl), false);
        }
        const tabX = [125, 215];
        var wallTabs = [];
        var traySl = [];
        var wdgQ = [];
        for (var sd = 0; sd < 2; sd += 1)
        {
            const y0 = sd == 0 ? 84 : -87;
            const sg = sd == 0 ? 1 : -1;
            for (var m = 0; m < 2; m += 1)
            {
                const tx = tabX[m];
                blk(context, id + ("wtab" ~ sd ~ m), [tx + 8.5 - clr / 2, y0 - 1, -98.5], [tx + 11.5 + clr / 2, y0 + 4, -91.5]);
                wallTabs = append(wallTabs, bodies(id + ("wtab" ~ sd ~ m)));
                blk(context, id + ("tsl" ~ sd ~ m), [tx - clr / 2, y0 - clr / 2, -92.5], [tx + 20 + clr / 2, y0 + 3 + clr / 2, -88.9]);
                traySl = append(traySl, bodies(id + ("tsl" ~ sd ~ m)));
                // wedge: 3 mm plywood, 34 long, 5 -> 8 mm tall; top edge bears on the tray, sloped edge on the slot bottom
                const wid = id + ("wdg" ~ sd ~ m);
                const ya = sg * 70;
                const yb = sg * 104;
                polysExtrude(context, wid, plane(mmv(tx + 8.5, 0, 0), vector(1, 0, 0), vector(0, 1, 0)),
                        [[[ya, -92], [yb, -92], [yb, -100], [ya, -97]]], 3);
                wdgQ = append(wdgQ, bodies(wid));
            }
        }
        cut(context, id + "wtabc", qUnion([bodies(id + "tsL"), bodies(id + "tsR")]), qUnion(wallTabs), false);
        cut(context, id + "tslc", bodies(id + "bxF" + "a"), qUnion(traySl), false);

        // Balance with NO slide, laid out like the UPenn build guide (Weakly et al., ASEE 2024):
        // the drag cell STANDS UP from the base, a corner bracket on its top end joins it to the
        // vertical (lift) cell, which lies flat and carries the frame on its free end.
        // Load path: car -> saddles -> posts -> frame -> 1 kg vertical cell -> corner bracket -> 100 g drag cell -> foot -> base.
        // The weight runs along the drag cell's length, so it does not bend the drag cell sideways.
        // Every joint on the load path is bolted: the cells' threaded holes are VCELL_HOLES / DCELL_HOLES from their ends.
        const vF = 154.7;   // vertical cell free end (upstream)
        const vX = 234.7;   // vertical cell fixed end (downstream)
        const vH = [vF + VCELL_HOLES[0], vF + VCELL_HOLES[1], vX - VCELL_HOLES[1], vX - VCELL_HOLES[0]];
        const dT = -32;     // drag cell top
        const dB = -79;     // drag cell bottom
        const dH = [dT - DCELL_HOLES[0], dT - DCELL_HOLES[1], dB + DCELL_HOLES[1], dB + DCELL_HOLES[0]];
        // Frame plate: layer 1 (z -14..-11) is part of the balance; layer 2 (z -11..-8) is the CAR CARRIER, one laser-cut
        // per car, located on 2 dowels and held by 4 M3 screws. Each saddle post is clamped to the carrier by a nut above
        // and a nut below it (the lower nut sits in a window in layer 1), so changing cars = changing the carrier.
        lam(context, id + "frm", [132, -37, -14], [225, 37, -8], 2);
        blk(context, id + "flug" + "v", [160, 28, -26], [165, 36, -18]);
        blk(context, id + "flug" + "p", [153, 28, -18], [172, 36, -14]);
        fuse(context, id + "flug" + "u", bodies(id + "flug"));
        drill(context, id + "flugH", bodies(id + "flug"), [[[156.5, 32, -13], [156.5, 32, -17.5], 4], [[168.5, 32, -13], [168.5, 32, -17.5], 4]]);
        tag(context, id + "flug", "3DP | C Frame stop lug (2 M3 heat-set inserts, screwed up to the frame)", PRINT);
        blk(context, id + "vsp1", [vF, -6.35, -16.3], [vF + 25, 6.35, -14]);
        tag(context, id + "vsp1", "3DP | C Spacer: vertical cell free end to frame (2 M4 through frame and spacer)", PRINT);
        blk(context, id + "vcell", [vF, -6.35, -29], [vX, 6.35, -16.3]);
        tag(context, id + "vcell", "BUY | C 1 kg vertical load cell (lies flat; free end carries the frame)", CELLC);
        // Both cell joints are bought 2 mm steel angle brackets, drilled to the cells' hole patterns.
        blk(context, id + "brkH", [210, -8, -31], [240, 8, -29]);
        blk(context, id + "brkV", [238, -8, -50], [240, 8, -29]);
        fuse(context, id + "brkF", qUnion([bodies(id + "brkH"), bodies(id + "brkV")]));
        tagQ(context, qUnion([bodies(id + "brkH"), bodies(id + "brkV")]), "BUY | C Steel angle bracket joining the two cells (2 mm; drill 2 x 4.3 for the 1 kg cell, 2 x 3.4 for the drag cell)", STEEL);
        // the drag cell stands just downstream of the bracket's vertical leg, so both cells' bolts can be reached
        blk(context, id + "dcell", [240, -6.35, dB], [252.7, 6.35, dT]);
        tag(context, id + "dcell", "BUY | C 100 g drag load cell (stands up; senses fore-aft; top end bolted to the corner bracket)", CELLC);
        blk(context, id + "dfoot" + "h", [252.7, -8, -80], [268, 8, -78]);
        blk(context, id + "dfoot" + "v", [252.7, -8, -78], [254.7, 8, -58]);
        fuse(context, id + "dfoot" + "u", bodies(id + "dfoot"));
        tag(context, id + "dfoot", "BUY | C Steel angle bracket, drag cell foot (2 mm; drill 2 x 3.4 for the cell, 2 x 3.4 for the base plate)", STEEL);
        lam(context, id + "bbase", [120, -45, -86], [269, 45, -80], 2);

        // Overload stops, adjustable so the 0.3 mm gaps can be set on the bench (tray out):
        // down-stop = M4 pan-head screw, head up, in a printed pillar under the frame;
        // fore-aft = printed fork around the frame lug with an M3 screw from each side.
        blk(context, id + "zpil" + "p", [139, -6, -74], [151, 6, -20.5]);
        blk(context, id + "zpil" + "f", [133, -6, -80], [157, 6, -74]);
        fuse(context, id + "zpil" + "u", bodies(id + "zpil"));
        cyl(context, id + "zpH1", [145, 0, -30.5], [145, 0, -20], 5.6);
        cyl(context, id + "zpH2", [145, 0, -45], [145, 0, -30], 4.2);
        cyl(context, id + "zpH3", [136, 0, -81], [136, 0, -74.5], 4);
        cyl(context, id + "zpH4", [154, 0, -81], [154, 0, -74.5], 4);
        cut(context, id + "zpc", bodies(id + "zpil"), qUnion([bodies(id + "zpH1"), bodies(id + "zpH2"), bodies(id + "zpH3"), bodies(id + "zpH4")]), false);
        tag(context, id + "zpil", "3DP | C Down-stop pillar (M4 heat-set insert on top; foot with 2 M3 inserts underneath)", PRINT);
        cyl(context, id + "zscH", [145, 0, -17.3], [145, 0, -14.3], 8);
        cyl(context, id + "zscN", [145, 0, -20.5], [145, 0, -17.3], 7.5);
        cyl(context, id + "zscS", [145, 0, -40], [145, 0, -17.3], 4);
        fuse(context, id + "zscU", qUnion([bodies(id + "zscH"), bodies(id + "zscN"), bodies(id + "zscS")]));
        tagQ(context, qUnion([bodies(id + "zscH"), bodies(id + "zscN"), bodies(id + "zscS")]),
                "BUY | C Down-stop M4 x 25 pan-head screw + lock nut (head 0.3 mm under the frame)", STEEL);
        blk(context, id + "fkA", [151, 26, -80], [157, 38, -19]);
        blk(context, id + "fkB", [168, 26, -80], [174, 38, -19]);
        blk(context, id + "fkC", [151, 26, -80], [174, 38, -74]);
        fuse(context, id + "fkU", qUnion([bodies(id + "fkA"), bodies(id + "fkB"), bodies(id + "fkC")]));
        cyl(context, id + "fkH1", [150, 32, -22], [158, 32, -22], 2.5);
        cyl(context, id + "fkH2", [167, 32, -22], [175, 32, -22], 2.5);
        cyl(context, id + "fkH3", [155, 32, -81], [155, 32, -74.5], 4);
        cyl(context, id + "fkH4", [170, 32, -81], [170, 32, -74.5], 4);
        cut(context, id + "fkc", qUnion([bodies(id + "fkA"), bodies(id + "fkB"), bodies(id + "fkC")]),
                qUnion([bodies(id + "fkH1"), bodies(id + "fkH2"), bodies(id + "fkH3"), bodies(id + "fkH4")]), false);
        tagQ(context, qUnion([bodies(id + "fkA"), bodies(id + "fkB"), bodies(id + "fkC")]), "3DP | C Stop fork around the frame lug (M3 tapped holes; 2 M3 inserts underneath)", PRINT);
        const fs = [[145.6, 148.6, 151, 159.7], [179.4, 176.4, 174, 165.3]];   // head end, head/nut, nut/arm, tip
        for (var i = 0; i < 2; i += 1)
        {
            const sid = id + ("fks" ~ i);
            cyl(context, sid + "h", [fs[i][0], 32, -22], [fs[i][1], 32, -22], 5.5);
            cyl(context, sid + "n", [fs[i][1], 32, -22], [fs[i][2], 32, -22], 6.2);
            cyl(context, sid + "s", [fs[i][0], 32, -22], [fs[i][3], 32, -22], 3);
            fuse(context, sid + "u", bodies(sid));
            tag(context, sid, "BUY | C Fore-aft stop M3 x 16 screw + lock nut (tip 0.3 mm from the lug)", STEEL);
        }

        // holes: posts and bolts through the frame, cell bolts through spacer and bracket, screws through base and tray
        const postXY = [[CAR_AXLES[0], -CAR_TRACK / 2], [CAR_AXLES[0], CAR_TRACK / 2], [CAR_AXLES[1], -CAR_TRACK / 2], [CAR_AXLES[1], CAR_TRACK / 2]];
        const carrierScr = [[136, 31], [136, -31], [221, 31], [221, -31]];
        const lugScr = [[156.5, 32], [168.5, 32]];
        var frmA = [[[143, 33, -15], [143, 33, -10], DOWEL], [[214, -33, -15], [214, -33, -10], DOWEL]];
        var frmB = [[[143, 33, -12], [143, 33, -7], DOWEL], [[214, -33, -12], [214, -33, -7], DOWEL]];
        for (var k = 0; k < 2; k += 1)
        {
            frmA = append(frmA, [[vH[k], 0, -15], [vH[k], 0, -10], 4.3]);
            frmB = append(frmB, [[vH[k], 0, -12], [vH[k], 0, -7], 8]);        // clears the M4 bolt heads
            frmA = append(frmA, [[lugScr[k][0], lugScr[k][1], -15], [lugScr[k][0], lugScr[k][1], -10], 3.4]);
            frmB = append(frmB, [[lugScr[k][0], lugScr[k][1], -12], [lugScr[k][0], lugScr[k][1], -7], 6.5]);   // clears the M3 heads
        }
        for (var p in carrierScr)
        {
            frmA = append(frmA, [[p[0], p[1], -15], [p[0], p[1], -10], 3.4]);
            frmB = append(frmB, [[p[0], p[1], -12], [p[0], p[1], -7], 3.4]);
        }
        for (var p in postXY)
        {
            frmB = append(frmB, [[p[0], p[1], -12], [p[0], p[1], -7], 3.2]);
        }
        drill(context, id + "frmHa", bodies(id + "frm" + "a"), frmA);
        drill(context, id + "frmHb", bodies(id + "frm" + "b"), frmB);
        // windows in layer 1 for the lower post nuts over the whole adjustment range
        var winQ = [];
        for (var ax = 0; ax < 2; ax += 1)
        {
            for (var c in [-1, 1])
            {
                const wid = id + ("fwin" ~ ax ~ (c > 0 ? "p" : "n"));
                const ya = c > 0 ? TRACK_MIN / 2 - 3.6 : -TRACK_MAX / 2 - 3.6;
                const yb = c > 0 ? TRACK_MAX / 2 + 3.6 : -TRACK_MIN / 2 + 3.6;
                blk(context, wid, [CAR_AXLES[ax] - AX_RANGE - 3.6, ya, -14.5], [CAR_AXLES[ax] + AX_RANGE + 3.6, yb, -10.9]);
                winQ = append(winQ, bodies(wid));
            }
        }
        cut(context, id + "fwinc", bodies(id + "frm" + "a"), qUnion(winQ), false);
        drill(context, id + "vspH", bodies(id + "vsp1"), [[[vH[0], 0, -17], [vH[0], 0, -13], 4.3], [[vH[1], 0, -17], [vH[1], 0, -13], 4.3]]);
        var vcH = [];
        for (var k = 0; k < 4; k += 1)
        {
            vcH = append(vcH, [[vH[k], 0, -30], [vH[k], 0, -15], 4]);
        }
        drill(context, id + "vcellH", bodies(id + "vcell"), vcH);
        drill(context, id + "brkHH", qUnion([bodies(id + "brkH"), bodies(id + "brkV")]), [[[vH[2], 0, -33], [vH[2], 0, -28], 4.3], [[vH[3], 0, -33], [vH[3], 0, -28], 4.3],
                    [[237, 0, dH[0]], [241, 0, dH[0]], 3.4], [[237, 0, dH[1]], [241, 0, dH[1]], 3.4]]);
        var dcH = [];
        for (var k = 0; k < 4; k += 1)
        {
            dcH = append(dcH, [[239, 0, dH[k]], [253.7, 0, dH[k]], 3]);
        }
        drill(context, id + "dcellH", bodies(id + "dcell"), dcH);
        drill(context, id + "dfootH", bodies(id + "dfoot"), [[[252, 0, dH[2]], [256, 0, dH[2]], 3.4], [[252, 0, dH[3]], [256, 0, dH[3]], 3.4],
                    [[261, 4.5, -81], [261, 4.5, -77], 3.4], [[261, -4.5, -81], [261, -4.5, -77], 3.4]]);
        // printed parts screw down to the base plate: M3 from below, heads sunk in a 6 mm counterbore in base layer 1
        const baseUp = [[136, 0], [154, 0], [155, 32], [170, 32], [261, 4.5], [261, -4.5]];   // last two: steel foot (nuts on top)
        const baseTray = [[124, 41], [124, -41], [262, 41], [262, -41]];
        var bbH = [[[128, 30, -87], [128, 30, -79], DOWEL], [[258, -30, -87], [258, -30, -79], DOWEL]];
        var cbr = [];
        for (var p in baseUp)
        {
            bbH = append(bbH, [[p[0], p[1], -87], [p[0], p[1], -79], 3.4]);
            cbr = append(cbr, [[p[0], p[1], -87], [p[0], p[1], -83], 6]);
        }
        for (var p in baseTray)
        {
            bbH = append(bbH, [[p[0], p[1], -87], [p[0], p[1], -79], 3.4]);
        }
        drill(context, id + "bbH", bodies(id + "bbase"), bbH);
        drill(context, id + "bbC", bodies(id + "bbase" + "a"), cbr);
        var trH = [[[108, 30, -93], [108, 30, -85], DOWEL], [[252, -30, -93], [252, -30, -85], DOWEL]];
        for (var p in baseTray)
        {
            trH = append(trH, [[p[0], p[1], -93], [p[0], p[1], -85], 3.4]);
        }
        drill(context, id + "trH", bodies(id + "bxF"), trH);

        // fasteners
        var m4 = [];
        var m3 = [];
        var ins = [];
        for (var k = 0; k < 2; k += 1)
        {
            bolt(context, id + ("bvF" ~ k), [vH[k], 0, -11], [vH[k], 0, -24], 4, 7, 2.8);
            bolt(context, id + ("bvX" ~ k), [vH[k + 2], 0, -31], [vH[k + 2], 0, -22], 4, 7, 2.8);
            bolt(context, id + ("bdT" ~ k), [238, 0, dH[k]], [246.7, 0, dH[k]], 3, 5.5, 2);
            bolt(context, id + ("bdB" ~ k), [254.7, 0, dH[k + 2]], [245.4, 0, dH[k + 2]], 3, 5.5, 2);
            bolt(context, id + ("bLg" ~ k), [lugScr[k][0], lugScr[k][1], -11], [lugScr[k][0], lugScr[k][1], -17], 3, 5.5, 2);
            pipe(context, id + ("iLg" ~ k), [lugScr[k][0], lugScr[k][1], -17.5], [lugScr[k][0], lugScr[k][1], -14], 4, 3);
            m4 = append(m4, bodies(id + ("bvF" ~ k)));
            m4 = append(m4, bodies(id + ("bvX" ~ k)));
            m3 = append(m3, bodies(id + ("bdT" ~ k)));
            m3 = append(m3, bodies(id + ("bdB" ~ k)));
            m3 = append(m3, bodies(id + ("bLg" ~ k)));
            ins = append(ins, bodies(id + ("iLg" ~ k)));
        }
        tagQ(context, qUnion(m4), "BUY | C Load-cell bolts M4 (2 x 16 frame + spacer, 2 x 10 bracket)", SCREW);
        var m3b = [];
        for (var i = 0; i < size(baseUp); i += 1)
        {
            bolt(context, id + ("bBu" ~ i), [baseUp[i][0], baseUp[i][1], -84], [baseUp[i][0], baseUp[i][1], -75], 3, 5.5, 2);
            m3b = append(m3b, bodies(id + ("bBu" ~ i)));
            if (i < 4)
            {
                pipe(context, id + ("iBu" ~ i), [baseUp[i][0], baseUp[i][1], -80], [baseUp[i][0], baseUp[i][1], -74.5], 4, 3);
                ins = append(ins, bodies(id + ("iBu" ~ i)));
            }
        }
        var nuts = [];
        for (var i = 0; i < size(baseTray); i += 1)
        {
            bolt(context, id + ("bBt" ~ i), [baseTray[i][0], baseTray[i][1], -80], [baseTray[i][0], baseTray[i][1], -96], 3, 5.5, 2);
            pipe(context, id + ("nBt" ~ i), [baseTray[i][0], baseTray[i][1], -94.4], [baseTray[i][0], baseTray[i][1], -92], 6.2, 3);
            m3b = append(m3b, bodies(id + ("bBt" ~ i)));
            nuts = append(nuts, bodies(id + ("nBt" ~ i)));
        }
        for (var i = 0; i < 2; i += 1)
        {
            pipe(context, id + ("nFt" ~ i), [baseUp[4 + i][0], baseUp[4 + i][1], -78], [baseUp[4 + i][0], baseUp[4 + i][1], -75.6], 6.2, 3);
            nuts = append(nuts, bodies(id + ("nFt" ~ i)));
        }
        var csq = [];
        for (var i = 0; i < 4; i += 1)
        {
            bolt(context, id + ("bCs" ~ i), [carrierScr[i][0], carrierScr[i][1], -8], [carrierScr[i][0], carrierScr[i][1], -17], 3, 5.5, 2);
            pipe(context, id + ("nCs" ~ i), [carrierScr[i][0], carrierScr[i][1], -16.4], [carrierScr[i][0], carrierScr[i][1], -14], 6.2, 3);
            csq = append(csq, bodies(id + ("bCs" ~ i)));
            csq = append(csq, bodies(id + ("nCs" ~ i)));
        }
        tagQ(context, qUnion(csq), "BUY | C Car carrier screws M3 x 10 + nuts (4)", SCREW);
        tagQ(context, qUnion(m3), "BUY | C Load-cell and lug screws M3 (2 x 10 bracket, 2 x 10 foot, 2 x 8 lug)", SCREW);
        tagQ(context, qUnion(m3b), "BUY | C Base and tray screws M3 (6 x 10 into the base plate, 4 x 16 base to tray)", SCREW);
        tagQ(context, qUnion(nuts), "BUY | C M3 nuts: base-to-tray under the tray (hot-glue over them: airtight box), 2 on the steel foot", SCREW);
        tagQ(context, qUnion(ins), "BUY | C M3 heat-set inserts (in printed parts)", BRASS);

        // transport lock: one thumb screw per side through the box wall, clamping the frame plate
        const sides = [1, -1];
        var lockQ = [];
        var shaftQ = [];
        for (var i = 0; i < 2; i += 1)
        {
            const s = sides[i];
            const lockId = id + ("lock" ~ i);
            cyl(context, lockId + "k", [200, s * 87, -11], [200, s * 95, -11], 14);
            cyl(context, lockId + "s", [200, s * 91, -11], [200, s * 37, -11], 4);
            shaftQ = append(shaftQ, bodies(lockId + "s"));
            lockQ = append(lockQ, bodies(lockId));
        }
        cut(context, id + "lockc", qUnion([bodies(id + "tsL"), bodies(id + "tsR")]), qUnion(shaftQ), true);
        for (var i = 0; i < 2; i += 1)
        {
            fuse(context, id + ("locku" ~ i), bodies(id + ("lock" ~ i)));
        }
        tagQ(context, qUnion(lockQ), "BUY | H3 Transport lock M4 thumb screws (shown locked; back out before measuring)", BRASS);

        // module 2 feet: the tray is higher than the other foot mounts, so it stands on four risers, each a stack of
        // 3 mm plywood squares (24 x 24) glued on 2 dowels. Layer 1 has the hex pocket for the M6 nut, the layers above a
        // 6.6 mm bore for the stud, the top layer is closed, and a 12 mm square key on top sits in a hole in tray layer 1
        // (glued; layer 2 stays closed, so the box stays airtight). The stack is a whole number of layers, so its foot
        // mount ends up to 3 mm above the others; the foot's adjustment takes that up.
        var tnQ = [];
        var feet2 = [];
        var keyH = [];
        const pf = [[100, -60], [100, 60], [260, -60], [260, 60]];   // clear of the end walls and the tray wedges
        const nRis = floor((-92 - BASE0) / 3);
        const rBot = -92 - 3 * nRis;
        for (var i = 0; i < 4; i += 1)
        {
            const rid = id + ("ris" ~ i);
            for (var k = 0; k < nRis; k += 1)
            {
                blk(context, rid + ("l" ~ k), [pf[i][0] - 12, pf[i][1] - 12, rBot + 3 * k], [pf[i][0] + 12, pf[i][1] + 12, rBot + 3 * k + 3]);
            }
            blk(context, rid + "key", [pf[i][0] - 6, pf[i][1] - 6, -92], [pf[i][0] + 6, pf[i][1] + 6, -89]);
            keyH = append(keyH, bodies(rid + "key"));
        }
        for (var i = 0; i < 4; i += 1)
        {
            const rid = id + ("ris" ~ i);
            var lay = [];
            for (var k = 0; k < nRis; k += 1)
            {
                lay = append(lay, bodies(rid + ("l" ~ k)));
            }
            tnQ = append(tnQ, hexNutMount(context, id + ("tn2" ~ i), pf[i][0], pf[i][1], rBot, qUnion(lay), clr));
            drill(context, id + ("rbo" ~ i), qUnion(lay), [[[pf[i][0], pf[i][1], rBot + 6], [pf[i][0], pf[i][1], rBot + 3 * nRis - 3], 6.6],
                        [[pf[i][0] - 8, pf[i][1] + 8, rBot - 1], [pf[i][0] - 8, pf[i][1] + 8, -91], DOWEL], [[pf[i][0] + 8, pf[i][1] - 8, rBot - 1], [pf[i][0] + 8, pf[i][1] - 8, -91], DOWEL]]);
            levelFoot(context, id + ("pft" ~ i), pf[i][0], pf[i][1], rBot + 12);
            feet2 = append(feet2, bodies(id + ("pft" ~ i)));
            for (var k = 0; k < nRis; k += 1)
            {
                L = append(L, lc(context, bodies(rid + ("l" ~ k)), "PLY", "H2 Module 2 riser " ~ (i + 1) ~ " layer " ~ (k + 1) ~ " of " ~ nRis ~
                            (k == 0 ? " (hex pocket)" : (k == nRis - 1 ? " (closed)" : " (stud bore)")), WOOD));
            }
            L = append(L, lc(context, bodies(rid + "key"), "PLY", "H2 Module 2 riser " ~ (i + 1) ~ " key (glued into tray layer 1)", WOOD));
        }
        var khT = [];
        for (var i = 0; i < 4; i += 1)
        {
            blk(context, id + ("khT" ~ i), [pf[i][0] - 6 - clr / 2, pf[i][1] - 6 - clr / 2, -92.5], [pf[i][0] + 6 + clr / 2, pf[i][1] + 6 + clr / 2, -88.9]);
            khT = append(khT, bodies(id + ("khT" ~ i)));
        }
        cut(context, id + "khTc", bodies(id + "bxF" + "a"), qUnion(khT), false);
        tagQ(context, qUnion(feet2), "BUY | H2 Module 2 levelling feet M6 x4 (in the risers)", DARK);

        // module 2 laser parts
        L = append(L, lc(context, bodies(id + "tsF"), "ACR", "A3 Test-section floor (post and tap holes)", PC));
        L = append(L, lch(context, bodies(id + "tsL"), "ACR", "A3 Test-section side left + balance box wall (one piece)", PC,
                    [[[0, 87, -89], [87, 87, -3]], [[273, 87, -89], [336, 87, -3]]]));
        L = append(L, lch(context, bodies(id + "tsR"), "ACR", "A3 Test-section side right + balance box wall (one piece, side taps)", PC,
                    [[[0, -87, -89], [87, -87, -3]], [[273, -87, -89], [336, -87, -3]]]));
        L = append(L, lch(context, bodies(id + "tsT"), "ACR", "A3 Test-section roof with hatch opening (finger-jointed to the walls)", PC, [[[120, -75, 126], [300, 75, 126]]]));
        L = append(L, lc(context, bodies(id + "bxE1"), "ACR", "C Balance box end wall upstream (finger-jointed to the side walls, 2 tabs into the floor)", PC));
        L = append(L, lc(context, bodies(id + "bxE2"), "ACR", "C Balance box end wall downstream (finger-jointed to the side walls, 2 tabs into the floor)", PC));
        L = append(L, lc(context, bodies(id + "bxF" + "a"), "PLY", "C Balance tray layer 1 of 2 (box floor; 4 wall-tab slots, 4 riser key holes)", WOOD));
        L = append(L, lc(context, bodies(id + "bxF" + "b"), "PLY", "C Balance tray layer 2 of 2 (lip that fits inside the box walls)", WOOD));
        for (var i = 0; i < size(wdgQ); i += 1)
        {
            L = append(L, lc(context, wdgQ[i], "PLY", "C Tray wedge " ~ (i + 1) ~ " (through a wall tab, under the tray)", WOOD));
        }
        L = append(L, lc(context, bodies(id + "frm" + "a"), "PLY", "C Frame plate (lower layer; windows for the post nuts, cell and lug screws)", WOOD));
        L = append(L, lc(context, bodies(id + "frm" + "b"), "PLY", "C Car carrier (upper frame layer, one per car: 4 post holes at the car's wheels)", WOOD));
        L = append(L, lc(context, bodies(id + "bbase" + "a"), "PLY", "C Balance base plate layer 1 of 2 (counterbores for the screw heads)", WOOD));
        L = append(L, lc(context, bodies(id + "bbase" + "b"), "PLY", "C Balance base plate layer 2 of 2 (bolted to tray)", WOOD));

        // ---------- A4 diffuser: four flat plywood panels, finger-jointed along the long corners ----------
        // Top and bottom run the full outside width and the sides the full outside height; along each long corner
        // they share alternating fingers (33 of about 20 mm, the sides own the end ones), cut exactly along the
        // sloping edge. Each panel is longer than a 600 mm bed, so each is cut in two parts joined by three
        // dovetails; the sides split at x = 626 and the top and bottom at x = 701, so the joints are staggered.
        const DX0 = 336;
        const DX1 = 986;
        const XSs = 626;    // side panels split here
        const XSc = 701;    // top and bottom panels split here
        for (var pc = 0; pc < 2; pc += 1)
        {
            for (var j = 0; j < 4; j += 1)
            {
                var secs = [];
                for (var x in [DX0, DX1])
                {
                    const W = difW(x);
                    const H = difH(x);
                    var r = [W, W + T, ZC - H - T, ZC + H + T];
                    if (j == 0)
                    {
                        r = [-W - T, W + T, ZC + H, ZC + H + T];
                    }
                    else if (j == 1)
                    {
                        r = [-W - T, W + T, ZC - H - T, ZC - H];
                    }
                    else if (j == 3)
                    {
                        r = [-W - T, -W, ZC - H - T, ZC + H + T];
                    }
                    secs = append(secs, r);
                }
                loftWall(context, id + ("dif" ~ pc) + wallNames[j], [DX0, DX1], secs);
            }
        }
        var difSides = [];
        var difCaps = [];
        for (var pc = 0; pc < 2; pc += 1)
        {
            difSides = append(difSides, bodies(id + ("dif" ~ pc) + "l"));
            difSides = append(difSides, bodies(id + ("dif" ~ pc) + "r"));
            difCaps = append(difCaps, bodies(id + ("dif" ~ pc) + "t"));
            difCaps = append(difCaps, bodies(id + ("dif" ~ pc) + "b"));
        }
        const nDf = 33;
        const LDf = (DX1 - DX0) / nDf;
        var sideCut = [];   // odd fingers belong to the top/bottom: notch the sides above/below the cap's inner face
        var capCut = [];    // even fingers belong to the sides: notch the caps outside the side's inner face
        for (var k = 0; k < nDf; k += 1)
        {
            const xa = k == 0 ? DX0 - 0.5 : DX0 + k * LDf - clr / 4;
            const xb = k == nDf - 1 ? DX1 + 0.5 : DX0 + (k + 1) * LDf + clr / 4;
            if (k % 2 == 1)
            {
                sideCut = append(sideCut, [[xa, ZC + difH(xa)], [xb, ZC + difH(xb)], [xb, ZC + difH(xb) + 10], [xa, ZC + difH(xa) + 10]]);
                sideCut = append(sideCut, [[xa, ZC - difH(xa) - 10], [xb, ZC - difH(xb) - 10], [xb, ZC - difH(xb)], [xa, ZC - difH(xa)]]);
            }
            else
            {
                capCut = append(capCut, [[xa, difW(xa)], [xb, difW(xb)], [xb, difW(xb) + 10], [xa, difW(xa) + 10]]);
                capCut = append(capCut, [[xa, -difW(xa) - 10], [xb, -difW(xb) - 10], [xb, -difW(xb)], [xa, -difW(xa)]]);
            }
        }
        polysExtrude(context, id + "difFs", xzPlane(200), sideCut, 400);
        polysExtrude(context, id + "difFc", xyPlane(ZC - 200), capCut, 400);
        cut(context, id + "difFsc", qUnion(difSides), bodies(id + "difFs"), false);
        cut(context, id + "difFcc", qUnion(difCaps), bodies(id + "difFc"), false);
        // dovetail split: part 1 (upstream) keeps three tails that fit into sockets in part 2 (clr/2 play all round)
        const e3 = clr / 2;
        var splitB = [];    // remove from part 1: everything downstream of the joint except the tails
        var splitA = [];    // remove from part 2: everything upstream of the joint plus the (grown) tails
        for (var m = 0; m < 2; m += 1)
        {
            const xs = m == 0 ? XSs : XSc;
            const v0 = m == 0 ? ZC : 0;
            var pb = [[1100, v0 - 150], [xs, v0 - 150]];
            var pa = [[200, v0 - 150], [xs, v0 - 150]];
            for (var tl in [-55, 0, 55])
            {
                const v = v0 + tl;
                pb = concatenateArrays([pb, [[xs, v - 6], [xs + 10, v - 9], [xs + 10, v + 9], [xs, v + 6]]]);
                pa = concatenateArrays([pa, [[xs, v - 6 - e3], [xs + 10 + e3, v - 9 - e3], [xs + 10 + e3, v + 9 + e3], [xs, v + 6 + e3]]]);
            }
            pb = concatenateArrays([pb, [[xs, v0 + 150], [1100, v0 + 150]]]);
            pa = concatenateArrays([pa, [[xs, v0 + 150], [200, v0 + 150]]]);
            splitB = append(splitB, pb);
            splitA = append(splitA, pa);
        }
        polysExtrude(context, id + "difSB0", xzPlane(200), [splitB[0]], 400);
        polysExtrude(context, id + "difSA0", xzPlane(200), [splitA[0]], 400);
        polysExtrude(context, id + "difSB1", xyPlane(ZC - 200), [splitB[1]], 400);
        polysExtrude(context, id + "difSA1", xyPlane(ZC - 200), [splitA[1]], 400);
        cut(context, id + "difSc0", qUnion([bodies(id + "dif0" + "l"), bodies(id + "dif0" + "r")]), bodies(id + "difSB0"), false);
        cut(context, id + "difSc1", qUnion([bodies(id + "dif1" + "l"), bodies(id + "dif1" + "r")]), bodies(id + "difSA0"), false);
        cut(context, id + "difSc2", qUnion([bodies(id + "dif0" + "t"), bodies(id + "dif0" + "b")]), bodies(id + "difSB1"), false);
        cut(context, id + "difSc3", qUnion([bodies(id + "dif1" + "t"), bodies(id + "dif1" + "b")]), bodies(id + "difSA1"), false);
        for (var pc = 0; pc < 2; pc += 1)
        {
            for (var j = 0; j < 4; j += 1)
            {
                const xr = j < 2 ? (pc == 0 ? "x 336-711" : "x 701-986") : (pc == 0 ? "x 336-636" : "x 626-986");
                L = append(L, lc(context, bodies(id + ("dif" ~ pc) + wallNames[j]), "PLY", "A4 Diffuser panel " ~ wallLabels[j] ~ " part " ~ (pc + 1) ~ " of 2 (" ~ xr ~ ", dovetailed" ~ (pc == 0 && j == 1 ? ", 2 cradle-tab slots)" : ")"), WOOD));
            }
        }
        // Inlet frame: two 3 mm plywood layers (x 336-342) with a 15 mm border outside sleeve 2, glued around the diffuser
        // inlet (the panels pass through it; each layer's opening is sized at its downstream face, 0.2 mm clear of the
        // flaring panels). Sleeve 2's eight tabs go into slots in layer 1. The upstream face is flush with the panel
        // ends, which are the test section's stop.
        const DFW = 90.3 + 15;
        const DFH = 69.3 + 15;
        var dflH = [];
        for (var ly = 0; ly < 2; ly += 1)
        {
            const xa = 336 + 3 * ly;
            const hw = difW(xa + 3) + T + 0.2;
            const hh = difH(xa + 3) + T + 0.2;
            shellBox(context, id + "dfl" + (ly == 0 ? "a" : "b"), [xa, -DFW, ZC - DFH], [xa + 3, DFW, ZC + DFH], [xa - 1, -hw, ZC - hh], [xa + 4, hw, ZC + hh]);
            dflH = append(dflH, [[[xa, -hw, ZC - hh], [xa, hw, ZC + hh]]]);
        }
        var s2Sl = [];
        const s2T = sleeveTabs(336, clr / 2);
        for (var j = 0; j < 4; j += 1)
        {
            for (var m = 0; m < 2; m += 1)
            {
                blk(context, id + ("s2sl" ~ j ~ m), s2T[j][m][0], s2T[j][m][1]);
                s2Sl = append(s2Sl, bodies(id + ("s2sl" ~ j ~ m)));
            }
        }
        cut(context, id + "s2slc", bodies(id + "dfl" + "a"), qUnion(s2Sl), false);
        drill(context, id + "dflDw", bodies(id + "dfl"), [[[335, 98, ZC + 77], [343, 98, ZC + 77], DOWEL], [[335, -98, ZC - 77], [343, -98, ZC - 77], DOWEL]]);
        L = append(L, lch(context, bodies(id + "dfl" + "a"), "PLY", "A4 Diffuser inlet frame layer 1 of 2 (8 slots for sleeve 2's tabs)", WOOD, dflH[0]));
        L = append(L, lch(context, bodies(id + "dfl" + "b"), "PLY", "A4 Diffuser inlet frame layer 2 of 2", WOOD, dflH[1]));
        // four printed L-shaped corner blocks behind the frame, glued to its face and to both panels at each corner
        // (their inner faces follow the panels' slope exactly), so the frame is not held by its glue edge alone
        var dcbQ = [];
        const crn = [[1, 1], [-1, 1], [1, -1], [-1, -1]];
        for (var i = 0; i < 4; i += 1)
        {
            const ya = crn[i][0] > 0 ? 72 : -99;
            const za = crn[i][1] > 0 ? ZC + 50 : ZC - 78;
            blk(context, id + ("dcb" ~ i), [342, ya, za], [362, ya + 27, za + 28]);
            dcbQ = append(dcbQ, bodies(id + ("dcb" ~ i)));
        }
        loftWall(context, id + "dcbE", [341, 363], [[-difW(341) - T, difW(341) + T, ZC - difH(341) - T, ZC + difH(341) + T],
                    [-difW(363) - T, difW(363) + T, ZC - difH(363) - T, ZC + difH(363) + T]]);
        cut(context, id + "dcbC", qUnion(dcbQ), bodies(id + "dcbE"), false);
        tagQ(context, qUnion(dcbQ), "3DP | A4 Diffuser inlet-frame corner block (glued to the frame and both panels)", PRINT);

        // ---------- A5 fan plate, fan box (finger-jointed plywood): one 2 x 2 layer of fans (x 989.8-1027.8) ----------
        // The fan plate (246 x 246, x 986..989) closes the upstream end of the fan box: four 116 mm holes and
        // 4 x M4 holes per fan at 105 mm spacing. Each fan is bolted through it with M4 x 45, clamping the safety mesh
        // between plate and fans, so the fans' thrust (upstream) goes into the plate, not into glue.
        // The plate butts the diffuser outlet on one face and the fan box on the other; a finger-jointed collar
        // (x 966..1009) wraps all three, and the plate's eight edge tabs lock into slots in the collar.
        const fp = [[-60, ZC - 60], [60, ZC - 60], [-60, ZC + 60], [60, ZC + 60]];
        blk(context, id + "fpl" + "p", [986, -123, ZC - 123], [989, 123, ZC + 123]);
        var tabs = [];
        var tabSl = [];
        for (var u in [-55, 55])
        {
            tabs = append(tabs, [[986, u - 15, ZC + 123], [989, u + 15, ZC + 126]]);
            tabs = append(tabs, [[986, u - 15, ZC - 126], [989, u + 15, ZC - 123]]);
            tabs = append(tabs, [[986, 123, ZC + u - 15], [989, 126, ZC + u + 15]]);
            tabs = append(tabs, [[986, -126, ZC + u - 15], [989, -123, ZC + u + 15]]);
            tabSl = append(tabSl, [[986 - e3, u - 15 - e3, ZC + 122.5], [989 + e3, u + 15 + e3, ZC + 126.5]]);
            tabSl = append(tabSl, [[986 - e3, u - 15 - e3, ZC - 126.5], [989 + e3, u + 15 + e3, ZC - 122.5]]);
            tabSl = append(tabSl, [[986 - e3, 122.5, ZC + u - 15 - e3], [989 + e3, 126.5, ZC + u + 15 + e3]]);
            tabSl = append(tabSl, [[986 - e3, -126.5, ZC + u - 15 - e3], [989 + e3, -122.5, ZC + u + 15 + e3]]);
        }
        for (var i = 0; i < size(tabs); i += 1)
        {
            blk(context, id + "fpl" + ("t" ~ i), tabs[i][0], tabs[i][1]);
        }
        fuse(context, id + "fpl" + "u", bodies(id + "fpl"));
        var fplH = [];
        for (var i = 0; i < 4; i += 1)
        {
            fplH = append(fplH, [[985, fp[i][0], fp[i][1]], [990, fp[i][0], fp[i][1]], 116]);
            for (var cy in [-52.5, 52.5])
            {
                for (var cz in [-52.5, 52.5])
                {
                    fplH = append(fplH, [[985, fp[i][0] + cy, fp[i][1] + cz], [990, fp[i][0] + cy, fp[i][1] + cz], 4.3]);
                }
            }
        }
        drill(context, id + "fplH", bodies(id + "fpl"), fplH);
        L = append(L, lc(context, bodies(id + "fpl"), "PLY", "A5 Fan plate (4 fan holes, 16 M4 holes, 8 tabs into the collar)", WOOD));
        // safety mesh clamped between the fan plate and the fans
        var mesh = [];
        for (var j = 0; j < 30; j += 1)
        {
            const v = -116 + 8 * j;
            blk(context, id + ("mh" ~ j), [989, -119.5, ZC + v - 0.4], [989.8, 119.5, ZC + v + 0.4]);
            blk(context, id + ("mv" ~ j), [989, v - 0.4, ZC - 119.5], [989.8, v + 0.4, ZC + 119.5]);
            mesh = append(mesh, bodies(id + ("mh" ~ j)));
            mesh = append(mesh, bodies(id + ("mv" ~ j)));
        }
        fuse(context, id + "meshf", qUnion(mesh));
        tagQ(context, qUnion(mesh), "BUY | A4 Safety mesh (7 mm opening), clamped between fan plate and fans", STEEL);
        boxPanels(context, id + "fm", 989, 1048, 240, 240, ZC, clr);
        for (var j = 0; j < 4; j += 1)
        {
            L = append(L, lc(context, bodies(id + "fm" + wallNames[j]), "PLY", "A5 Fan box panel " ~ wallLabels[j] ~ (j == 1 ? " (4 cradle-tab slots)" : ""), WOOD));
        }
        // diffuser-to-fan-box collar: sized to the fan box (246 x 246 outside); the diffuser's outside is 2 mm smaller
        // at the collar's upstream end (x 966), so that side has a glue gap tapering from about 2 mm to 0: fill it
        boxPanels(context, id + "dfc", 966, 1009, 246, 246, ZC, clr);
        var tsQ = [];
        for (var i = 0; i < size(tabSl); i += 1)
        {
            blk(context, id + ("dfcS" ~ i), tabSl[i][0], tabSl[i][1]);
            tsQ = append(tsQ, bodies(id + ("dfcS" ~ i)));
        }
        cut(context, id + "dfcSc", bodies(id + "dfc"), qUnion(tsQ), false);
        for (var j = 0; j < 4; j += 1)
        {
            L = append(L, lc(context, bodies(id + "dfc" + wallNames[j]), "PLY", "A5 Diffuser-to-fan-box collar strip " ~ wallLabels[j] ~ " (2 slots for fan-plate tabs)", WOOD));
        }
        for (var i = 0; i < 4; i += 1)
        {
            fan(context, id + ("fan" ~ i), 989.8, fp[i][0], fp[i][1], "#" ~ (i + 1), BLACK, DARK);
        }
        var fbolts = [];
        for (var i = 0; i < 4; i += 1)
        {
            var k = 0;
            for (var cy in [-52.5, 52.5])
            {
                for (var cz in [-52.5, 52.5])
                {
                    const bid = id + ("fbt" ~ i ~ "k" ~ k);
                    const yy = fp[i][0] + cy;
                    const zz = fp[i][1] + cz;
                    bolt(context, bid, [1027.8, yy, zz], [982.8, yy, zz], 4, 7, 2.8);
                    pipe(context, id + ("fbn" ~ i ~ "k" ~ k), [982.8, yy, zz], [986, yy, zz], 7, 4);
                    fbolts = append(fbolts, bodies(bid));
                    fbolts = append(fbolts, bodies(id + ("fbn" ~ i ~ "k" ~ k)));
                    k += 1;
                }
            }
        }
        tagQ(context, qUnion(fbolts), "BUY | A5 Fan bolts M4 x 45 + nuts (4 per fan, through fan, mesh and fan plate)", SCREW);

        // ---------- H2 cradles: base plate + upright web, each two 3 mm plywood layers; M6 levelling feet ----------
        // [base corner a, base corner b, [web x0 ...], top z of webs (undefined: follows the diffuser floor), label, web half-width, dowels]
        // Each web layer has two tabs that go through slots in base layer 2 (glued in), not just an edge glued on,
        // and two tabs on top that go through slots in the duct floor above (glued in, flush with the inside).
        const cradles = [
                [[-600, -180], [-562, 180], [-588], ZC - 157.5, "H2 Module 1 cradle (settling chamber, inlet end)", 180, [[-594, -174], [-568, 174]]],
                [[-486, -180], [-450, 180], [-468], ZC - 157.5, "H2 Module 1 cradle (settling chamber, outlet end)", 180, [[-480, -174], [-456, 174]]],
                [[594, -100], [630, 100], [612], undefined, "H2 Module 3 cradle under the diffuser (web top cut to the floor slope)", 95, [[600, -94], [624, 94]]],
                [[1004, -126], [1048, 126], [1010, 1036], ZC - 123, "H2 Module 3 cradle under the fan box", 126, [[1007, -120], [1045, 120]]]
            ];
        for (var i = 0; i < size(cradles); i += 1)
        {
            const cr = cradles[i];
            const cid = id + ("cr" ~ i);
            const hw = cr[5];
            // top of the web = outer face of the duct floor it carries; the web's two top tabs go through slots in that floor
            const floorQ = i < 2 ? bodies(id + "set" + "b") : (i == 2 ? bodies(id + "dif0" + "b") : bodies(id + "fm" + "b"));
            var floorSlots = [];
            lam(context, cid + "base", [cr[0][0], cr[0][1], BASE0], [cr[1][0], cr[1][1], BASE0 + 6], 2);
            var webQ = [];
            var slots = [];
            var webDw = [];
            for (var m = 0; m < size(cr[2]); m += 1)
            {
                const wx = cr[2][m];
                for (var ly = 0; ly < 2; ly += 1)
                {
                    const wid = cid + ("w" ~ m ~ "l" ~ ly);
                    const xa = wx + 3 * ly;
                    if (cr[3] == undefined)
                    {
                        sideExtrude(context, wid + "w", [[xa, BASE0 + 6], [xa + 3, BASE0 + 6], [xa + 3, ZC - difH(xa + 3) - T], [xa, ZC - difH(xa) - T]], -hw, hw);
                    }
                    else
                    {
                        blk(context, wid + "w", [xa, -hw, BASE0 + 6], [xa + 3, hw, cr[3]]);
                    }
                    for (var sd in [-1, 1])
                    {
                        const yt = sd * hw * 0.55;
                        blk(context, wid + (sd > 0 ? "tp" : "tn"), [xa, yt - 10, BASE0 + 3], [xa + 3, yt + 10, BASE0 + 6]);
                        // top tab: up through the duct floor, its top flush with the floor's inner surface
                        sideExtrude(context, wid + (sd > 0 ? "up" : "un"), [[xa, cradleTop(cr[3], xa)], [xa + 3, cradleTop(cr[3], xa + 3)], [xa + 3, cradleTop(cr[3], xa + 3) + T], [xa, cradleTop(cr[3], xa) + T]],
                                yt - 10, yt + 10);
                    }
                    fuse(context, wid + "u", bodies(wid));
                    webQ = append(webQ, bodies(wid));
                }
                for (var sd in [-1, 1])
                {
                    const yt = sd * hw * 0.55;
                    slots = append(slots, [[wx - clr / 2, yt - 10 - clr / 2, BASE0 + 3], [wx + 6 + clr / 2, yt + 10 + clr / 2, BASE0 + 7]]);
                    const fid = cid + ("fs" ~ m ~ (sd > 0 ? "p" : "n"));
                    sideExtrude(context, fid, [[wx - clr / 2, cradleTop(cr[3], wx) - 1], [wx + 6 + clr / 2, cradleTop(cr[3], wx + 6) - 1], [wx + 6 + clr / 2, cradleTop(cr[3], wx + 6) + T + 1], [wx - clr / 2, cradleTop(cr[3], wx) + T + 1]],
                            yt - 10 - clr / 2, yt + 10 + clr / 2);
                    floorSlots = append(floorSlots, bodies(fid));
                }
                const zt = cr[3] == undefined ? ZC - difH(wx) - T : cr[3];
                const zm = (BASE0 + 6 + zt) / 2;
                webDw = append(webDw, [[wx - 1, hw - 15, zm], [wx + 7, hw - 15, zm], DOWEL]);
                webDw = append(webDw, [[wx - 1, -hw + 15, zm], [wx + 7, -hw + 15, zm], DOWEL]);
            }
            var slQ = [];
            for (var k = 0; k < size(slots); k += 1)
            {
                blk(context, cid + ("sl" ~ k), slots[k][0], slots[k][1]);
                slQ = append(slQ, bodies(cid + ("sl" ~ k)));
            }
            cut(context, cid + "slc", bodies(cid + "base" + "b"), qUnion(slQ), false);
            cut(context, cid + "fsc", floorQ, qUnion(floorSlots), false);
            drill(context, cid + "dwb", bodies(cid + "base"), [[[cr[6][0][0], cr[6][0][1], BASE0 - 1], [cr[6][0][0], cr[6][0][1], BASE0 + 7], DOWEL],
                        [[cr[6][1][0], cr[6][1][1], BASE0 - 1], [cr[6][1][0], cr[6][1][1], BASE0 + 7], DOWEL]]);
            drill(context, cid + "dww", qUnion(webQ), webDw);
            L = append(L, lc(context, bodies(cid + "base" + "a"), "PLY", cr[4] ~ " base layer 1 of 2 (hex nut pockets for feet)", WOOD));
            L = append(L, lc(context, bodies(cid + "base" + "b"), "PLY", cr[4] ~ " base layer 2 of 2 (slots for web tabs)", WOOD));
            for (var m = 0; m < size(cr[2]); m += 1)
            {
                for (var ly = 0; ly < 2; ly += 1)
                {
                    L = append(L, lc(context, bodies(cid + ("w" ~ m ~ "l" ~ ly)), "PLY", cr[4] ~ " web " ~ (m + 1) ~ " layer " ~ (ly + 1) ~ " of 2 (2 tabs into the base, 2 into the duct floor)", WOOD));
                }
            }
        }
        var feet1 = [];
        var feet3 = [];
        // feet sit beside the webs (not under them) so each stud clears the web as it comes up through the base
        const feet1Pos = [[-573, -165], [-573, 165], [-477, -165], [-477, 165]];
        const feet3Pos = [[603, -85], [603, 85], [1023, -110], [1023, 110]];
        const feet1Cr = [0, 0, 1, 1];
        const feet3Cr = [2, 2, 3, 3];
        for (var i = 0; i < 4; i += 1)
        {
            levelFoot(context, id + ("f1t" ~ i), feet1Pos[i][0], feet1Pos[i][1], BASE0 + 6);
            feet1 = append(feet1, bodies(id + ("f1t" ~ i)));
            levelFoot(context, id + ("f3t" ~ i), feet3Pos[i][0], feet3Pos[i][1], BASE0 + 6);
            feet3 = append(feet3, bodies(id + ("f3t" ~ i)));
            tnQ = append(tnQ, hexNutMount(context, id + ("tn1" ~ i), feet1Pos[i][0], feet1Pos[i][1], BASE0, bodies(id + ("cr" ~ feet1Cr[i]) + "base"), clr));
            tnQ = append(tnQ, hexNutMount(context, id + ("tn3" ~ i), feet3Pos[i][0], feet3Pos[i][1], BASE0, bodies(id + ("cr" ~ feet3Cr[i]) + "base"), clr));
        }
        tagQ(context, qUnion(feet1), "BUY | H2 Module 1 levelling feet M6 x4", DARK);
        // Contraction prop: both module 1 cradles are under the settling chamber, so without this the contraction and
        // sleeve 1 hang off the chamber joint. Pad (two layers, hex nut pocket in layer 1) with two cheeks glued to the sides of
        // the bottom spine; its M6 foot is screwed down to just touch the desk after module 1 is levelled on its 4 feet.
        // The cheeks are glued to the spine AND bolted through it (M3), and each has a tab through a slot in pad layer 2.
        // The foot sits 12 mm off the spine so its stud clears the spine edge.
        lam(context, id + "prop" + "pad", [-60, -24, ZC - 186.5], [-30, 24, ZC - 180.5], 2);
        blk(context, id + "prop" + "cl" + "b", [-60, 3, ZC - 180.5], [-30, 6, ZC - 160.5]);
        blk(context, id + "prop" + "cl" + "t", [-52, 3, ZC - 183.5], [-38, 6, ZC - 180.5]);
        fuse(context, id + "prop" + "cl" + "u", bodies(id + "prop" + "cl"));
        blk(context, id + "prop" + "cr" + "b", [-60, -6, ZC - 180.5], [-30, -3, ZC - 160.5]);
        blk(context, id + "prop" + "cr" + "t", [-52, -6, ZC - 183.5], [-38, -3, ZC - 180.5]);
        fuse(context, id + "prop" + "cr" + "u", bodies(id + "prop" + "cr"));
        blk(context, id + "propSl0", [-52 - clr / 2, 3 - clr / 2, ZC - 184], [-38 + clr / 2, 6 + clr / 2, ZC - 180]);
        blk(context, id + "propSl1", [-52 - clr / 2, -6 - clr / 2, ZC - 184], [-38 + clr / 2, -3 + clr / 2, ZC - 180]);
        cut(context, id + "propSlc", bodies(id + "prop" + "pad" + "b"), qUnion([bodies(id + "propSl0"), bodies(id + "propSl1")]), false);
        drill(context, id + "propDw", bodies(id + "prop" + "pad"), [[[-56, -20, ZC - 187.5], [-56, -20, ZC - 179.5], DOWEL], [[-34, 20, ZC - 187.5], [-34, 20, ZC - 179.5], DOWEL]]);
        cyl(context, id + "propH", [-45, -7, ZC - 170.5], [-45, 7, ZC - 170.5], 3.2);
        cut(context, id + "propHc", qUnion([bodies(id + "prop" + "cl"), bodies(id + "prop" + "cr"), bodies(id + "spB")]), bodies(id + "propH"), false);
        cyl(context, id + "propS" + "s", [-45, -9, ZC - 170.5], [-45, 8.5, ZC - 170.5], 3);
        cyl(context, id + "propS" + "h", [-45, 6, ZC - 170.5], [-45, 8.5, ZC - 170.5], 5.5);
        cyl(context, id + "propS" + "n", [-45, -8.4, ZC - 170.5], [-45, -6, ZC - 170.5], 6.2);
        fuse(context, id + "propSu", bodies(id + "propS"));
        tag(context, id + "propS", "BUY | H2 Prop bolt M3 x 20 + nut (through both cheeks and the bottom spine)", STEEL);
        L = append(L, lc(context, bodies(id + "prop" + "pad" + "a"), "PLY", "H2 Module 1 contraction prop pad layer 1 of 2 (hex nut pocket for foot)", WOOD));
        L = append(L, lc(context, bodies(id + "prop" + "pad" + "b"), "PLY", "H2 Module 1 contraction prop pad layer 2 of 2 (cheek slots)", WOOD));
        L = append(L, lc(context, bodies(id + "prop" + "cl"), "PLY", "H2 Module 1 contraction prop cheek left (tab into pad; glued and bolted to bottom spine)", WOOD));
        L = append(L, lc(context, bodies(id + "prop" + "cr"), "PLY", "H2 Module 1 contraction prop cheek right (tab into pad; glued and bolted to bottom spine)", WOOD));
        levelFoot(context, id + "f1p", -45, 12, ZC - 180.5);
        tag(context, id + "f1p", "BUY | H2 Module 1 prop foot M6 (set after levelling)", DARK);
        tnQ = append(tnQ, hexNutMount(context, id + "tnP", -45, 12, BASE0, bodies(id + "prop" + "pad"), clr));
        tagQ(context, qUnion(tnQ), "BUY | H2 M6 hex nuts for the levelling feet (one glued in each hex pocket, one locking the foot below it)", STEEL);
        tagQ(context, qUnion(feet3), "BUY | H2 Module 3 levelling feet M6 x4", DARK);

        const desks = [[-715, 185], [185, 1085]];
        for (var i = 0; i < 2; i += 1)
        {
            const dx0 = desks[i][0];
            const dx1 = desks[i][1];
            const did = id + ("desk" ~ i);
            blk(context, did + "top", [dx0, -300, DESK - 20], [dx1, 300, DESK]);
            blk(context, did + "l0", [dx0 + 20, -280, -900], [dx0 + 60, -240, DESK - 20]);
            blk(context, did + "l1", [dx0 + 20, 240, -900], [dx0 + 60, 280, DESK - 20]);
            blk(context, did + "l2", [dx1 - 60, -280, -900], [dx1 - 20, -240, DESK - 20]);
            blk(context, did + "l3", [dx1 - 60, 240, -900], [dx1 - 20, 280, DESK - 20]);
            tag(context, did, "REF | Desk " ~ (i + 1), DESKC);
        }

        // ---------- D electronics and speed sensor (two barometers, on desk 2) ----------
        // electronics board: everything that plugs together lives on one plywood board, carried as one piece
        const BZ = DESK + 3;
        blk(context, id + "eboard", [190, -295, DESK], [390, -155, BZ]);
        L = append(L, lc(context, bodies(id + "eboard"), "PLY", "H5 Electronics board (Uno, 2 HX711, barometer pair, connectors)", WOOD));
        blk(context, id + "uno", [215, -209, BZ + 6], [283.6, -155.6, BZ + 7.6]);
        tag(context, id + "uno", "BUY | D Arduino Uno", color(0.0, 0.45, 0.65));
        var standoffs = [];
        const sop = [[218, -206], [280.6, -206], [218, -158.6], [280.6, -158.6]];
        for (var i = 0; i < 4; i += 1)
        {
            cyl(context, id + ("so" ~ i), [sop[i][0], sop[i][1], BZ], [sop[i][0], sop[i][1], BZ + 6], 4);
            standoffs = append(standoffs, bodies(id + ("so" ~ i)));
        }
        tagQ(context, qUnion(standoffs), "BUY | H5 Uno standoffs", BRASS);
        for (var i = 0; i < 2; i += 1)
        {
            blk(context, id + ("hx" ~ i), [200 + 24 * i, -292, BZ], [221 + 24 * i, -258, BZ + 3]);
            tag(context, id + ("hx" ~ i), "BUY | D HX711 #" ~ (i + 1), color(0.1, 0.5, 0.2));
        }
        blk(context, id + "conn", [350, -172, BZ], [388, -160, BZ + 10]);
        tag(context, id + "conn", "BUY | H5 Connector strip (2 load cells, fan PWM, hatch switch, USB)", BLACK);
        cyl(context, id + "qcH", [192, -215, BZ + 3.5], [206, -215, BZ + 3.5], 7);
        cyl(context, id + "qcL", [192, -245, BZ + 3.5], [206, -245, BZ + 3.5], 7);
        tagQ(context, qUnion([bodies(id + "qcH"), bodies(id + "qcL")]), "BUY | H5 Pressure quick-connects (unplug to carry)", BRASS);
        blk(context, id + "psu", [700, 170, DESK], [850, 290, DESK + 86]);
        tag(context, id + "psu", "BUY | G 12 V 10 A+ power supply (old ATX)", DARK);

        // speed sensor: two BMP280s, each sealed in a film canister with one barb on top; the canisters touch and are
        // wrapped together in foam so they stay at the same temperature. Red line -> high (0x77), blue -> low (0x76).
        cyl(context, id + "bmp1", [330, -207, BZ], [330, -207, BZ + 50], 35);
        cyl(context, id + "bmp2", [330, -243, BZ], [330, -243, BZ + 50], 35);
        tag(context, id + "bmp1", "BUY | D2 High-side canister, BMP280 0x77 (red line)", BLACK);
        tag(context, id + "bmp2", "BUY | D2 Low-side canister, BMP280 0x76 (blue line)", BLACK);
        cyl(context, id + "bnub1", [330, -207, BZ + 50], [330, -207, BZ + 56], 4);
        cyl(context, id + "bnub2", [330, -243, BZ + 50], [330, -243, BZ + 56], 4);
        tagQ(context, qUnion([bodies(id + "bnub1"), bodies(id + "bnub2")]), "BUY | D2 Canister barbs", BRASS);
        shellBox(context, id + "bfoam", [302, -271, BZ], [358, -179, BZ + 46], [312, -261, BZ - 1], [348, -189, BZ + 47]);
        tag(context, id + "bfoam", "BUY | D2 Foam wrap around both canisters (same temperature)", color(0.85, 0.85, 0.6, 0.5));

        // ---------- D pressure lines: wall static rings -> quick-connects -> barometer canisters (no tees) ----------
        // high side: settling-chamber ring (4 taps at x = -420, joined by a loop)
        tubePath(context, id + "H" + "ring", [[-420, 215, ZC], [-420, 215, ZC + 163.5], [-420, -215, ZC + 163.5],
                    [-420, -215, ZC - 163.5], [-420, 215, ZC - 163.5], [-420, 215, ZC]], 4);
        tubePath(context, id + "H" + "lead", [[-420, -215, ZC - 163.5], [-420, -215, DESK + 3], [186, -215, DESK + 3], [186, -215, BZ + 3], [300, -215, BZ + 3]], 4);
        tubePath(context, id + "H" + "toB", [[300, -215, BZ + 3], [300, -215, DESK + 70], [330, -207, DESK + 70], [330, -207, BZ + 56]], 4);
        fuse(context, id + "Hu", bodies(id + "H"));
        tag(context, id + "H", "BUY | D High-side line (red): settling ring > high canister", HIGHP);
        // low side: test-section entrance ring (4 taps at x = 30, clear of sleeve 1)
        tubePath(context, id + "L" + "ring", [[30, 93, ZC], [30, 93, ZC + 72], [30, -93, ZC + 72],
                    [30, -93, ZC - 72], [30, 93, ZC - 72], [30, 93, ZC]], 4);
        tubePath(context, id + "L" + "lead", [[30, -93, ZC - 72], [30, -245, ZC - 72], [30, -245, DESK + 3], [186, -245, DESK + 3], [186, -245, BZ + 3], [300, -245, BZ + 3]], 4);
        tubePath(context, id + "L" + "toB", [[300, -245, BZ + 3], [300, -245, DESK + 75], [330, -243, DESK + 75], [330, -243, BZ + 56]], 4);
        fuse(context, id + "Lu", bodies(id + "L"));
        tag(context, id + "L", "BUY | D Low-side line (blue): entrance ring > low canister", LOWP);

        // ---------- E smoke: removable wand through a roof grommet, jar source sucked by the tunnel ----------
        tubePath(context, id + "wand", [[100, 0, 215], [100, 0, 47], [114, 0, 47]], 4);
        cut(context, id + "wandc", bodies(id + "tsT"), bodies(id + "wand"), true);
        tag(context, id + "wand", "BUY | E Smoke wand D4 brass (tip downstream ahead of car; remove for force runs)", BRASS);
        pipe(context, id + "grom", [100, 0, 129], [100, 0, 133], 12, 4);
        tag(context, id + "grom", "BUY | E Wand grommet (roof x = 100)", DARK);
        pipe(context, id + "jar", [40, 210, DESK], [40, 210, DESK + 130], 90, 86);
        cyl(context, id + "jarb", [40, 210, DESK], [40, 210, DESK + 2], 90);
        const jar = qUnion([bodies(id + "jar"), bodies(id + "jarb")]);
        fuse(context, id + "jaru", jar);
        tagQ(context, jar, "BUY | E Smoke source jar", color(0.85, 0.95, 0.9, 0.3));
        cyl(context, id + "lid", [40, 210, DESK + 130], [40, 210, DESK + 136], 92);
        tag(context, id + "lid", "BUY | E Jar lid (smoke barb + small air inlet)", ALU);
        cyl(context, id + "incense", [40, 210, DESK + 2], [40, 210, DESK + 95], 2);
        tag(context, id + "incense", "BUY | E Incense stick (or ultrasonic mister)", color(0.45, 0.28, 0.15));
        tubePath(context, id + "hose", [[40, 210, DESK + 136], [40, 210, 215], [100, 0, 215]], 6);
        tag(context, id + "hose", "BUY | E Smoke hose (fed by tunnel suction, no blower)", SILICONE);
        blk(context, id + "clamp", [34, 204, 60], [46, 216, 72]);
        tag(context, id + "clamp", "BUY | E Pinch clamp (sets smoke flow)", BLACK);

        // ---------- Laser view: flat patterns of the PET sheets, then every laser part laid flat on beds ----------
        if (definition.view == TunnelView.LASER)
        {
            const fid = id + "flat";
            var px = [];
            var pr = [];
            var pq = [];
            for (var k = 0; k <= 40; k += 1)
            {
                const t = k / 40;
                const f = 6 * t ^ 5 - 15 * t ^ 4 + 10 * t ^ 3;
                px = append(px, -378 + 378 * t);
                pr = append(pr, (309 - 183 * f) / 2);   // half-height: bend curve of top/bottom, half-width of sides (- SH)
                pq = append(pq, (412 - 244 * f) / 2);   // half-width: half-width of top/bottom, bend curve of sides
            }
            var qx = [];
            var qr = [];
            var qq = [];
            for (var k = 0; k <= 30; k += 1)
            {
                const phi = (90 - 3 * k) * degree;
                const d = 42 * (1 - cos(phi));
                qx = append(qx, -633 - 63 * sin(phi));
                qr = append(qr, 309 / 2 + d);
                qq = append(qq, 412 / 2 + d);
            }
            var prS = [];
            var qrS = [];
            for (var k = 0; k < size(pr); k += 1)
            {
                prS = append(prS, pr[k] + SH);
            }
            for (var k = 0; k < size(qr); k += 1)
            {
                qrS = append(qrS, qr[k] + SH);
            }
            const pats = [
                    [unroll(px, pr, pq), "A2 Contraction sheet top (flat pattern; score lines = rib glue bands and spine)"],
                    [unroll(px, pr, pq), "A2 Contraction sheet bottom (flat pattern; score lines = rib glue bands and spine)"],
                    [unroll(px, pq, prS), "A2 Contraction sheet left (flat pattern; score lines = rib glue bands and spine)"],
                    [unroll(px, pq, prS), "A2 Contraction sheet right (flat pattern; score lines = rib glue bands and spine)"],
                    [unroll(qx, qr, qq), "A1 Bell sheet top (flat pattern)"],
                    [unroll(qx, qr, qq), "A1 Bell sheet bottom (flat pattern)"],
                    [unroll(qx, qq, qrS), "A1 Bell sheet left (flat pattern)"],
                    [unroll(qx, qq, qrS), "A1 Bell sheet right (flat pattern)"]
                ];
            for (var i = 0; i < size(pats); i += 1)
            {
                flatPoly(context, fid + ("p" ~ i), pats[i][0], SH);
                if (i < 4)
                {
                    // contraction sheets: score where each rib's glue groove sits (two lines across per rib)
                    // and the spine's centreline, so the glue and sanding bands are marked on the sheet
                    const tb = i < 2;
                    var segs = [];
                    for (var k = 0; k < size(ribS); k += 1)
                    {
                        const xa = min(max(-378 + ribS[k] - 3, -378), -6);
                        const band = k == size(ribS) - 1 ? [xa, xa + 3] : [xa + 3, xa + 6];
                        for (var xb in band)
                        {
                            const u = sheetLen(xb, tb);
                            const hw = tb ? contrR(xb, false) : contrR(xb, true) + SH;
                            segs = append(segs, [[u, -hw - 5], [u, hw + 5]]);
                        }
                    }
                    segs = append(segs, [[-5, 0], [sheetLen(0, tb) + 5, 0]]);
                    scoreLines(context, fid + ("m" ~ i), bodies(fid + ("p" ~ i)), segs, SH);
                }
                L = append(L, lc(context, bodies(fid + ("p" ~ i)), "PET", pats[i][1], PET));
            }
            var keep = [];
            for (var e in L)
            {
                keep = append(keep, e.q);
            }
            opDeleteBodies(context, fid + "del", { "entities" : qSubtraction(qCreatedBy(id, EntityType.BODY), qUnion(keep)) });
            reportFeatureInfo(context, id, layFlat(context, fid + "lay", L, definition.bedX / millimeter, definition.bedY / millimeter));
        }
    }, { "view" : TunnelView.ASSEMBLED, "bedX" : 600 * millimeter, "bedY" : 400 * millimeter, "clr" : 0.15 * millimeter });
