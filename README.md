# IronGuts Avatar Shelving
**Prefab by Kitto Dev and IronGut**

A dynamic, remotely updated avatar pedestal grid system for VRChat worlds built with UdonSharp. Update your world's avatar lineup anytime via Pastebin/Github (or any raw text host) without needing to re-upload your world.

![Preomo thumbnail showing a screenshot of the demo world](https://img.itch.zone/aW1nLzMzMzYzMTc5LnBuZw==/original/5QeMXU.png)

[Itch.io Page to help support me with donations while buying the prefab](https://irongut1.itch.io/vrc-remote-simplicity)

[**Demo world**](https://vrchat.com/home/world/wrld_ed0857e9-6c19-452c-9325-d896297b07e6)

---

## Key Features

* **Multi-URL Remote List Loading:** Combine multiple raw text URLs into a single unified avatar list, with automatic fallback to a backup URL if a primary link fails to load.
* **Automatic Duplicate Filtering:** Scans combined lists on load and removes duplicate Avatar IDs so every entry remains unique.
* **Optional List Title Header:** Automatically detects if the first line of your remote list is a title (rather than an `avtr_` ID) and displays it across assigned `TextMeshPro` labels.
* **Dynamic Rows & Columns Grid:** Automatically arranges pedestals with controls for row count, column count, horizontal/vertical spacing, layout direction reversal, diagonal row staggering, and a 1-slot offset option for control panels.
* **Auto-Scaling Background & Dynamic Shelves:** Automatically resizes and centers the background wall to match your grid dimensions, enables shelves matching your row count, and positions them at the base of each row.
* **Smart Single-Page Centering:** Optionally centers pedestals inside the grid when a list fits on a single page and hides unnecessary pagination buttons.
* **Page Navigation & Per-Pedestal Shuffle:** Includes Next Page, Previous Page, Random Page, and a Shuffle mode that pulls unique random avatars on every refresh.
* **Auto-Scroll & Auto-Randomize:** Toggleable automatic page cycling (sequential or randomized) with customizable timer intervals.
* **Automatic Eye-Height Tracking:** Adjusts the shelf's vertical height to match each player's in-game eye level, complete with height offset and minimum floor height clamping.
* **Creator Highlighting & Label Controls:** Highlights avatars made by a specified creator in a custom hex color, or hides all pedestal labels with a single toggle.
* **Plug-and-Play Setup:** Automatically collects all `VRC_AvatarPedestal` components and child `TextMeshPro` labels from a single parent GameObject.

---

## Requirements

* **VRChat SDK3 - Worlds** (with `VRCStringDownloader` support)
* **UdonSharp**
* **TextMeshPro** (standard Unity package)

---

## Formatting Your Remote Text List

Your hosted text file must contain **one avatar per line**, formatted with comma-separated values:

```text
Optional Shelf Title Here
avtr_00000000-0000-0000-0000-000000000000,Avatar Name,Creator Name
avtr_11111111-1111-1111-1111-111111111111,Second Avatar,Creator Name
```

### Formatting Rules & Tips
* **Raw URLs Only:** You must paste the **Raw** link (e.g., `https://pastebin.com`). Standard webpage links will return HTML and fail to parse.
* **Optional Header Line:** If line 1 does **not** start with `avtr` (case-insensitive), it is treated as the shelf's title and applied to all `TextMeshPro` components in **List Name Labels**. If line 1 starts with `avtr`, all lines are loaded as avatars.
* **Avoid Extra Commas:** Because lines are split by commas (`,`), avoid using commas inside avatar names or creator names.
* **Duplicate Protection:** Combining multiple URLs that share identical Avatar IDs is safe—duplicates are automatically skipped during list processing.

---

## Unity Setup Guide

### 1. Import & Place Prefab
1. Import the prefab package (including `AvatarShelf3.cs`) into your Unity project.
2. Drag the **Avatars Shelves (ULTIMATE)** prefab into your scene.

### 2. Configure Remote URLs
1. Select the **Avatars Shelves (ULTIMATE)** root object in your Hierarchy.
2. Under **Main Config**, expand **Avatar List Urls** and click `+` to add slots.
3. Paste your Raw Pastebin (or raw text) URLs into the fields.
4. *(Optional)* Add a fallback link to **Avatar List Url Backup** in case one of your primary URLs fails to load.

### 3. Pedestals & Labels
* All `AvatarSlot (x)` objects must be children of the assigned **Avatar Pedestals Parent** GameObject.
* Each pedestal should contain a child `TextMeshPro` component for its name display.
* At runtime, the script automatically gathers all pedestals and labels and disables any pedestals exceeding `Number Of Rows × Number Of Columns`.

### 4. Unlimited Avatar Slots Per Page
* The prefab comes pre-configured with **100** `AvatarSlot` objects, allowing up to 100 avatars per page out of the box.
* There is no hard cap on page size—if you want to display more than 100 avatars per page, simply duplicate the `AvatarSlot` objects inside **Avatar Pedestals Parent** until you have enough to match your desired grid capacity.

### 5. Customize Grid 
* **Number Of Rows / Columns:** Sets the grid dimensions per page.
* **Space Between Columns / Rows:** Controls horizontal (`X`) and vertical (`Y`) spacing in meters.
* **Offset Grid By One Slot:** Leaves the first grid slot empty so your page control panel can sit cleanly inside the grid corner.
* **Reverse Layout Direction:** Reverses column expansion from right (`+X`) to left (`-X`).
* **Row Padding Offset:** Adds an incremental vertical step per column to create a diagonal/staircase layout.

### 6. Control Panel Styles & Customization
Choose your preferred control layout in the Hierarchy and disable the unused control objects:
* **Style A:** Features larger navigation buttons with no shelf title label.
* **Style B:** Includes a dedicated space for the shelf's title label alongside standard page controls.
* **Style C:** Includes a shelf title label space plus additional buttons for randomization functions.
* **Full Customization:** You can also build your own control panel from scratch or customize any existing buttons by adjusting their positions, sprites, colors, or child objects.
* You can move any of the control panels to anywhere in your world that you like, and duplicate them as many times as you like (if you duplicate them, however, you will need to add the duplicated buttons to the appropriate slots in the root object's inspector panel).

### 7. Customize Decorations
* **Decorations Container:** When **Decoration Background Enabled** or **Decoration Shelves Enabled** is checked, the background wall scales to match the grid and activates one `"shelf"` child per row, positioned at the base of each row.
* The included prefabs parented under **Cabinet Border** can be customizeded via blendshapes.
* The background border, **Back**, can be made thicker horizontally, vertically, given a smooth bevel.
* The shelf objects, **SHelf#**, can be made thicker, made to be deep or shallow, and match the smooth bevel of the back object.
* The materials slots on the shelves and background can be given whatever texture or color you want.

### 8. Pedestal Loading & Distance Culling
* **Immediate Load on Join:** Leave the **Avatar Pedestals Parent** GameObject **enabled** in the Hierarchy if you want avatars to load as soon as a player enters the world.
* **Proximity Load Only:** Disable the **Avatar Pedestals Parent** GameObject if you want avatars to stay unloaded until a player walks in front of the shelf.
* **Automatic Unload When Leaving:** Enable the **Distance Toggle** GameObject to automatically turn off the pedestals when a player moves away from the shelf in-game.

### 9. Eye-Height Tracking
* **Eye Height Matching Enabled:** Moves the shelf vertically to align with the local player's eye level whenever their avatar height changes.
* **Height Offset:** Fine-tunes the vertical alignment in meters (`+` moves up, `-` moves down).
* **Min Height:** Sets the lowest world `Y` position the shelf can reach (set this to your floor's `Y` coordinate to prevent clipping).

### 10. Optional Creator Highlighting
* **Creator Name:** Enter your exact creator name as it appears in your CSV list.
* **Creator Hex Color:** Enter a hex color code (e.g., `#FF9900`) to highlight matching entries.
* **Hide Labels:** Check this box to hide all pedestal name tags.

### 11. Cleanup After Setup
* **Instructions Text:** you can safely disable or delete the **INTRUCTIONS** GameObject (and its child **Instruction Text (Decoration)**) in the Hierarchy for the sake of your own projects cleanliness.  It will not show up in your world regardless, as it's marked as being 'Editor Only' in unity, meaning it only displays in the unity project and nowhere else.
