Figma import notes
==================
Figma native .fig files are not documented for direct offline generation, so this package includes import-ready SVG boards instead.

Recommended workflow:
1. Open Figma.
2. Drag Design_Sources/Figma/Figma_Import_Product_Board.svg into a blank file.
3. Import PNG folders from Assets/, UI_Screens/, Spritesheets/ as production assets.
4. Use figma_tokens.json for colors, spacing and naming.

The board is intended as an editable visual reference. The actual production screens remain in PNG + transparent overlay format.
