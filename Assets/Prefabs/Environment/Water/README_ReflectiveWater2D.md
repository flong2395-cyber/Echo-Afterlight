# ReflectiveWater2D

`ReflectiveWater2D.prefab` is decorative water for URP's 2D Renderer. It has no
collider and does not change player physics.

## Placement

1. Add the prefab to a world scene, not to `GameplayPersistent`.
2. Keep the root rotation at zero. The root transform's Y coordinate is the
   reflection plane and visible waterline.
3. Set `Width` and `Visible Height` on `ReflectiveWater2D`; do not stretch the
   source sprite manually. The component sizes the display quad without
   stretching a painted texture because the look is generated in screen/world
   UVs by the shader.
4. Keep the prefab and all custom children on the `Water` Unity layer. The
   shared reflection camera excludes that layer to prevent recursion.
5. Choose a normal sorting order for `ReflectionDisplay`. The prefab uses order
   5: above the Prologue architecture at order 0 and below Echo at order 10.

For the Prologue, place the water visually beneath the main bridge only after
confirming the waterline in the Game view. The scene artwork and collision floor
do not define a unique water height, so no coordinate is baked into this prefab.

## Shared renderer

The first enabled surface creates one hidden reflection camera. Every visible
surface shares its RenderTexture. Additional prefab instances do not create
additional cameras. When the final surface unloads, the RenderTexture is
released; the lightweight service remains ready for additive scene changes.

The reflection camera copies the main camera's transform and projection. It
captures the scene after `CameraFollow` and `ParallaxLayer` update, with URP 2D
lighting but without post-processing. The water shader mirrors world positions
around the real top edge of each surface and projects those positions into the
shared capture. Gothic Dark is then applied once by the main camera.

## Diagnostics

The `Diagnostics > Debug View` field is disabled by default. Use
`Raw Render Texture` to draw the complete camera capture over the water quad;
transparent pixels are shown over a checkerboard. Use `Projected Region` to
show the exact portion sampled by that surface: a red line marks the texture
edge and magenta means the projected coordinate is invalid. Restore `Off`
after checking the scene. These modes do not add or compensate UV offsets.

## Quality

- `Low`: 25% of camera resolution, maximum dimension 512, updates every third
  frame, ARGB32.
- `Medium`: 50%, maximum 1024, updates every second frame, ARGBHalf.
- `High`: 75%, maximum 2048, updates every frame, ARGBHalf.

If multiple visible surfaces request different settings, the shared renderer
uses the highest requested quality for that frame.

## Known limits

- Screen-space UI, camera-only command buffers, and effects rendered after the
  camera color pass are not part of the reflection.
- The shader reflects the final apparent positions of parallax layers; it does
  not reconstruct geometric depth or perspective behind them.
- Post-processing is intentionally not baked into the RenderTexture. Bloom,
  color grading, contrast, and vignette affect the displayed water once through
  the main camera.
- Exact artistic placement, transparency, and sorting must be approved in Game
  view for each scene.
