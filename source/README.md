# Unity source components

Selected C# components from the Retail Digital Twin Platform, organized by responsibility for technical review. These files complement the [live Unity WebGL application](https://diaziturbe.github.io/retail-digital-twin-platform/) and [project documentation](../README.md).

## Component overview

| Layer | Component | Responsibility |
| --- | --- | --- |
| Data | [RetailDataManager.cs](unity/Data/RetailDataManager.cs) | Scene indexing, CSV metadata import, filter options, product lookup and navigation requests |
| Navigation | [PlayerMovement.cs](unity/Navigation/PlayerMovement.cs) | NavMesh movement, camera orientation, mouse look and manual movement |
| Visualization | [RetailZoneHighlighter.cs](unity/Visualization/RetailZoneHighlighter.cs) | Product-location metadata, zone highlighting, display visibility and material property blocks |
| Visualization | [ProductImageAssigner.cs](unity/Visualization/ProductImageAssigner.cs) | Image-key normalization, texture lookup, caching and binding |
| UI | [RetailUIController.cs](unity/UI/RetailUIController.cs) | Combined filters, product-code search, navigation controls, target buttons and interface state |
| UI | [TooltipManager.cs](unity/UI/TooltipManager.cs) | Product metadata presentation and tooltip positioning |
| UI | [TooltipTarget.cs](unity/UI/TooltipTarget.cs) | Hover interaction and connection between zone metadata and tooltip UI |
| Legacy | [ProductLoader.cs](unity/Legacy/ProductLoader.cs) | Earlier CSV-driven product lookup and image display approach |

## How the components relate

- **Data preparation and import:** external CSV data can be mapped to Unity scene zones by zone ID; the data manager normalizes column names, builds lookup indexes and reports missing or duplicate mappings.
- **Interactive search:** the UI controller indexes product and style codes, combines operational filters and determines which display zones to highlight.
- **Visualization:** each zone stores product metadata and renderer references. The image assigner resolves normalized resource keys and caches textures.
- **Navigation:** Unity NavMesh agents support movement toward target positions. Manual controls and camera orientation support store exploration.
- **Contextual information:** tooltip targets forward product metadata to a central tooltip manager so users can inspect merchandise within the 3D environment.

## Dependencies and scope

The original project uses Unity 6, C#, Unity UI, TextMesh Pro, Unity's AI navigation APIs, scene objects, colliders, material/rendering resources, and the classic Unity input axes or compatible input configuration. Components require appropriate scene and Inspector configuration.

This is a curated source snapshot, not the complete editable Unity project or a standalone build. Scene files, prefabs, Unity package configuration, product datasets, image resources, and the Python preparation pipeline are not included in this source collection. The two controller implementations and the legacy loader reflect different development stages; the exact component configuration of the published build is not asserted here.

The C# files are preserved as supplied and have not been independently rebuilt or tested in Unity. The compiled application remains separate in the repository's WebGL deployment files.
