# Agos Character Controller

A Unity 6 package for capsule locomotion, third-person camera control and character presentation. Install this folder's `package.json` using **Package Manager → Install package from disk**. Import **Controller Playground** from the package's Samples tab and open `ControllerPlayground.unity`.

Use **Tools → Character Framework → Setup Character** to create a prefab, then place it at foot level on a walkable collider. The optional Input System adapter accepts action references. Other input sources submit a `CharacterInput` to `CharacterInputReader`.

See the [integration guide](Documentation~/Integration.md) for simulation ownership and the [tuning guide](Documentation~/Tuning.md) for parameter units, curves and profile behavior.
