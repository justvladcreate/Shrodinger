Unity integration notes
=======================
This folder is laid out as a Unity Assets folder:
Engine/Unity/Assets/BunkerSurvivalUI/

Included:
- Sprites/FullScreens: flattened 1920x1080 UI screens.
- Sprites/Backgrounds and Sprites/Overlays: layered screen construction assets.
- Sprites/Icons: master icons.
- Sprites/NineSlice: scalable 9-slice UI components with spriteBorder values in .meta files.
- Prefabs/UI_Screens: simple full-screen UI Image prefabs.
- Spritesheets: packed sheets + JSON atlases.

Usage:
1. Copy Engine/Unity/Assets/BunkerSurvivalUI into your Unity project's Assets folder.
2. Unity will import PNG files as Sprite (2D and UI).
3. Use prefabs as quick full-screen mockups, or build your own Canvas with Background + Overlay layers.
4. For scalable buttons/panels, set Image Type = Sliced and use assets from Sprites/NineSlice.

Note: these are prototype/mockup prefabs, not a coded UI framework.
