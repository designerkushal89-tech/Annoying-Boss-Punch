# Annoying Boss Punch — Boss 3D Starter

## What this is
A Blender Python generator for a first-pass stylized Boss character:
- Yellow cartoon skin, grey side hair, angry eyebrows
- White office shirt, red tie, black trousers, belt and shoes
- Humanoid armature in a T-pose
- Separate body-part meshes parented to corresponding bones
- Studio camera and lights for inspection

## How to generate
1. Install Blender 3.6 or newer (Blender 4.x recommended).
2. Open Blender and switch to the **Scripting** workspace.
3. Click **Open**, select `Generate_Boss_Character.py`.
4. Click **Run Script**.
5. The script saves `AnnoyingBossPunch_Boss.blend` and `AnnoyingBossPunch_Boss.fbx`
   in your home directory (or beside the current .blend file if one is already open).

## Unity import
1. Copy the generated FBX into `Assets/Art/Characters/Boss/`.
2. Select the FBX in Unity > Rig tab > Animation Type: **Humanoid**.
3. Click **Apply**. Check Avatar > Configure for bone mapping.
4. Add colliders and Rigidbody components to the ragdoll bones in Unity.
5. Assign idle/walk/run/attack animations separately.

## Important limitations
This is a first-pass procedural blockout, not a polished production character:
- Mesh pieces are separate and bone-parented; they are not one continuous skinned mesh.
- The armature is humanoid-inspired and should be validated in Blender and Unity.
- It does not include animation clips, facial blendshapes, or a production ragdoll setup.
- Review scale, orientation, bone mapping, and FBX export before production use.
