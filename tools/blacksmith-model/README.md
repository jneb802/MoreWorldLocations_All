# Blacksmith vendor model

The four blacksmith vendors use a dwarf blacksmith model with a hammer in the right hand, in one colour each:

| Vendor prefab | Name | Colour |
|---|---|---|
| `MWL_BlackForestBlacksmith1_Vendor` | Volund | Red |
| `MWL_BlackForestBlacksmith2_Vendor` | Sindri | Gray |
| `MWL_MountainsBlacksmith1_Vendor` | Thorgrim | White |
| `MWL_MistlandsBlacksmith1_Vendor` | Dvalin | Black |

The prefabs and model assets live in the Valheim rip Unity project
(`~/Develop/valheimRipCombatArms/valheimRipCombat`), which is not in Git:

- `Assets/WarpProjects/MoreWorldTraders/VendorModel/Blacksmith/Blacksmith.fbx`: the model, written by `rest_pose_export.py`.
- `.../Blacksmith/Textures/`: copies of the source textures (`Blacksmith_<Colour>_*`, `Hammer_*`).
- `.../Blacksmith/Materials/`: `MWL_Blacksmith_<Colour>_mat` and `MWL_Blacksmith_Hammer_mat`.
- `Assets/WarpProjects/MoreWorldTraders/Vendors/MWL_*Blacksmith*_Vendor.prefab`: the four vendors.

The original source files were `haldrxx.fbx` (body skinned to a Haldor-style 65-bone armature, hammer not attached,
no animations, posed with the hammer raised), the hammer textures, and four body texture sets (Red, gray, white, Black).

## How it works

- **Skeleton.** The mesh is skinned in a T-pose bind pose. The raised hammer was only the skeleton's stored pose.
  `rest_pose_export.py` parents the hammer to `Wrist_r` while the hand grips it, then clears the pose so the
  skeleton is back in the bind T-pose, and exports `Blacksmith.fbx`.
- **Animations.** Haldor's clips are Humanoid (muscle) clips. The model is imported as Humanoid with its own Avatar
  (`BlacksmithAvatar`), mapped with the same bones as Haldor's Avatar (`.` in Haldor's names is `_` here). The
  vendor keeps Haldor's Animator controller (`JVLmock_Haldor_animator`, resolved by Jotunn to the game's controller),
  so Haldor's idle, sit, stand, greet, talk and trade animations retarget onto the dwarf's own proportions. No bones
  were moved and no animations were authored. Haldor's transform curves for face, cape and pipe bones use paths that
  do not exist on this skeleton, so they are ignored.
- **Hammer.** A child of `Wrist_r`, so it follows the hand in every animation.
- **Materials.** Copies of `JVLmock_Haldor_mat` (Jotunn mock of Valheim's `Custom/Creature`) with the new textures,
  no emission and no alpha test. Textures use point filtering, no compression.
- **Vendor prefabs.** The active `HaldorTheTrader` child is replaced by a `Blacksmith` child with the same Animator
  settings, `LookAt` values and LOD cull height. `Trader`, `ZNetView`, the collider, the prefab names and the inactive
  `HaldorTheTrader` child are unchanged. `Trader` finds the Animator and `LookAt` with `GetComponentInChildren`.

## Rebuild

1. Blender (5.1 tested):
   `Blender -b -P rest_pose_export.py -- <haldrxx.fbx> <out>/Blacksmith.fbx <preview dir>`, then copy the FBX and
   textures into the folders above.
2. Unity, with the rip project open (`unity command eval_file --project-path <rip> --file <script> --json`):
   1. `unity_import.cs`: texture and model import settings, Humanoid Avatar, materials.
   2. `unity_replace_vendor_models.cs`: replaces the model on the four vendor prefabs. It skips a prefab that
      already has a `Blacksmith` child.
   3. `unity_preview.cs` (optional): contact sheets of each vendor with Haldor's clips sampled, in
      `~/Downloads/mwl-blacksmith-models/unity-preview/`.
   4. `unity_build_vendornpc.cs`: builds only the `vendornpc` bundle with the AssetBundle Browser. It leaves out
      three rip assets that are assigned to `vendornpc` but not used by MWL (`MWL_Scroll`, `Scroll.png`,
      `MWL_Cartographer_NPC1`) and restores their assignment afterwards.
3. Copy `AssetBundles/StandaloneWindows/vendornpc` to `More World Locations_AIO/assets/vendornpc`.

Check the result with UnityPy before shipping: `AssetBundle.m_Dependencies` must stay `[]` and the container list
must match the shipped bundle's 11 prefabs.
