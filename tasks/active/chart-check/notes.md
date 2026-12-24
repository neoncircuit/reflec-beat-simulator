# Notes: Check of a chart in Chart Preview

- The owner asked for work during the night of 2026-12-25 that does not need a person
  to play. This is the M9 item "Polish the Chart Preview workflow".
- The speed limit of a hand (3 screen widths in a second) is an estimate. Change
  `ChartCheck.MaxHandSpeed` when people have played the charts.
- The guide said that a `top` note cannot be at the same tick as another note. This was
  not correct after the game started to use the layer of a touch.
- The window read all charts each time that it was drawn. Now it reads them when it
  opens, when it gets the focus, and on **Refresh**.
- If the author canceled the dialog to save a scene, the preview started in the wrong
  scene. Now it stops.
