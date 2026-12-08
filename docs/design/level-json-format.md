# Level JSON format (version 1)

The level editor saves each level as one `.json` file. The game reads it with `LevelFileReader` (`Assets/Scripts/Runtime/Levels/LevelFileReader.cs`).

## Where files go

Put level files in `Assets/Scenes/Application/Resources/LevelFiles/`. The game finds every `.json` file in that folder automatically; there is no list to update. Levels are listed in file-name order, so prefix names to control the order, for example `01-gap.json`, `02-ramp.json`.

`ExampleLevel.json` in that folder is a format sample. Replace or delete it once the level editor saves real levels.

Save in the level editor (`LevelEditor.unity`) to create or update a file here. A new level's file name comes from its name, for example `Ramp Launch` becomes `Ramp-Launch.json` (`Ramp-Launch-2.json` if that is taken); later saves keep the same file even if you rename the level. The editor writes `created` on the first save and `updated` on every save. Saving works in the Unity Editor only. In the Unity Editor the menu and the editor read this folder directly, so a saved level is listed straight away; a built game contains the files that were in the folder when it was built.

## Example

```json
{
  "formatVersion": 1,
  "name": "Ramp Launch",
  "description": "Launch the orb over the gap.",
  "creator": "Jonathan",
  "created": "2026-12-06",
  "updated": "2026-12-07",
  "notes": "",
  "preview": "ramp_preview",
  "objects": [
    { "id": 0, "coords": [[0, 0]], "scale": [4, 1], "colour": [120, 120, 120], "art": null },
    { "id": 1, "coords": [[8, 0]], "scale": [2, 1], "colour": "#FF0073", "art": "crate_wood" }
  ]
}
```

## Level fields

| Field | Required | Type | Meaning |
| --- | --- | --- | --- |
| `formatVersion` | yes | whole number | Must be `1`. A higher number means the file came from a newer level editor and is rejected with a message saying so. |
| `name` | yes | text | Name shown in the level list. Cannot be blank; surrounding spaces are trimmed. |
| `description` | no | text | Shown in the description panel. |
| `creator` | no | text | Creator name. |
| `created`, `updated` | no | text | Dates, kept exactly as written. Use `YYYY-MM-DD`. |
| `notes` | no | text | Creator notes. |
| `preview` | no | text or `null` | Art Library key for the menu preview picture. |
| `objects` | yes | list | The level's objects. Use `[]` for none. |

Missing optional text, or `null`, reads as empty. Unknown fields are ignored, so later versions can add fields.

## Object fields

| Field | Required | Type | Meaning |
| --- | --- | --- | --- |
| `id` | yes | whole number | Unique within the level. |
| `coords` | yes | `[[x, y]]` | Exactly one position, nested in an outer list. |
| `scale` | yes | `[x, y]` | Two numbers greater than 0. |
| `colour` | yes | see below | Object colour. |
| `art` | no | text or `null` | Art Library key. Missing, `null` or blank means no art. |

`colour` accepts any of:

- `[r, g, b]` or `[r, g, b, a]`: whole numbers from 0 to 255. Alpha defaults to 255 (opaque).
- `"#RRGGBB"` or `"#RRGGBBAA"`: hex, with the leading `#`.
- `["#RRGGBB"]`: the same hex string inside a one-item list.

Numbers must be finite; `NaN` and `Infinity` are rejected.

## Errors

An invalid file is not loaded. The reader reports every problem it finds at once, and each object problem names the object, for example `objects[2]: "scale" must be two numbers greater than 0, for example [1, 1].` The EditMode test `EveryShippedLevelFileIsValid` fails if any file in the folder is invalid.

## Art (hook only)

`Assets/Data/Art/ArtLibrary.asset` holds the sprites level files can use. Drag sprites onto its **Sprites** list; a level file refers to a sprite by its name through `art` or `preview`. Keys are case-sensitive. If two sprites share a name, Unity warns and the first one is used.

The level editor has an art key field for each object and a preview key for the level. It saves any key you type and says so when the Art Library has no sprite by that name. Only the lookup (`ArtLibrary.TryGet`) exists so far: drawing art in levels and in the editor, and drag-and-drop placement of art, are not implemented yet.

## How the editor writes files

`LevelFileWriter` writes the header fields in the order above, then one line per object: `{ "id": 0, "coords": [[0, -0.5]], "scale": [4, 1], "colour": "#4A4F54", "art": null }`. Colours are written as `"#RRGGBB"`, or `"#RRGGBBAA"` when not fully opaque. Numbers use the shortest text that reads back as exactly the same value, so `0.1` stays `0.1`. Before writing, the editor reads its own output back with `LevelFileReader` and refuses to save anything the game could not load.

## Reading library

Parsing uses Unity's official Newtonsoft Json package (`com.unity.nuget.newtonsoft-json`), listed in `Packages/manifest.json`. Unity's built-in `JsonUtility` cannot read nested lists such as `coords` or a `colour` that may be numbers or text. The reader walks the parsed JSON directly instead of using reflection, so it is unaffected by code stripping in the WebGL build.
