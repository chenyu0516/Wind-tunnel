# Mini Wind Tunnel

A desk-sized suction wind tunnel for measuring drag and downforce on 1:43 model cars with an Arduino Uno. The [mini build plan](build_plan_mini.md) covers construction, wiring, calibration, budget, and acceptance tests.

![Side and top view of the mini tunnel](figures/M1-airpath.svg)

| Path | Contents |
| --- | --- |
| [spec/mini.json](spec/mini.json) | Dimensions, electrical settings, and budget estimates |
| [cad/mini_tunnel.fs](cad/mini_tunnel.fs) | Onshape FeatureScript and laser-cut sheet layout |
| [arduino/](arduino/) | Fan control and bench-test sketches |
| [figures/](figures/) | Generated diagrams used in the build plan |
| [tools/](tools/) | Design calculations, consistency checks, and figure generation |
| [presentation/](presentation/) | Class presentation and its source files |

## Design checks

Run these commands from the repository root after editing the design spec. The Python tools use the standard library.

```sh
python3 tools/test_mini.py
python3 tools/mini_calc.py
python3 tools/make_mini_figures.py
```

The spec uses millimetres unless the key names another unit. The coordinate origin is at the contraction exit, on the duct centreline at the inner test-section floor. Positive x points downstream, y points left looking downstream, and z points up. Update the `car` section once the model has been measured.

## Presentation

Open [the HTML deck](presentation/index.html) in a browser, or use the [PDF](presentation/mini-wind-tunnel.pdf) or [PowerPoint](presentation/mini-wind-tunnel.pptx). To rebuild the PowerPoint, run `npm ci` and `node presentation/generate-pptx.js` from the repository root.
