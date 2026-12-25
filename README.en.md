# Lilly Multi Storyteller

A RimWorld 1.7 mod that keeps the world storyteller and adds configurable extra storyteller instances.

## Multiple storytellers
Use the + / - controls in Mod Options to set the number of extra instances for each storyteller. Duplicates are allowed without a fixed cap. Extra instances inherit the world difficulty and are stored per save; desired counts are global mod settings.

## Storyteller editor
Press **Edit** beside a storyteller to create a separate editable StorytellerDef clone. The source definition is not modified. The clone appears as its own entry in the list and can be added with the + control.

The editor lets you rename the clone and supports scalar fields on StorytellerDef and StorytellerCompProperties: booleans, numbers, strings, enums, and Def references. Components can be added, removed, and reordered. Profiles and overrides are stored in global mod settings and the cloned definitions are registered again during mod initialization.

Lists, SimpleCurve, FloatRange, nested objects, and condition builders are not supported. Existing runtime Storyteller instances are not reconstructed automatically after an edit; changes to an active save require in-game validation.

Requires Harmony. A large number of extra storytellers can increase incident frequency and affect performance.

[Editor reference implementation](https://github.com/RimWorldLilly/Lilly-Custom-Storyteller)
[Development plan](plan.md)
