# Manipulators (core)

`ManipulatorWindowBase<T>` is the base of the Vertex, Segment, Region, Way and Map object popups. It
edits a copy of the target (`Open`, `Cancel`, `Apply`) and calls `WriteBack` on apply. The shared scaffold
is `ManipulatorBase.uxml` / `.uss`; reusable controls are `NumberStepperField`, `Vector2StepperField`,
`AngleDial` and `NameTextureSlot`.

Engine extensions derive from the object-type manipulators and are registered through the
`I*ManipulatorProvider` interfaces. See `SegmentManipulator.md` for wiring a property and adding a tab, and
the [Acknex guide](../../uWED.Acknex/Docs/CustomManipulatorsAndInspectors.md) for the full contract.
