--[[ PYRO DRAKE - Roblox Studio Command Bar script
  Generated from the Pyro Drake spec (Google Doc, 24/11/2026) by Tools/roblox_models/pyro_drake/build_pyro_drake.py.
  Coordinates: +X right, +Y up, -Z front (LookVector), studs. Paws stand on Y = 0; Torso_Root / HumanoidRootPart at (0, 4.5, 0).
  Structure: Model PyroDrake > folders Torso, Head, FrontLegs{FrontLeftLeg,FrontRightLeg}, BackLegs{BackLeftLeg,BackRightLeg},
             Wings{LeftWing,RightWing}, Tail. Sub-parts are WeldConstraint'ed to their module's main part; 9 Motor6D from
             HumanoidRootPart / Torso_Main to the module main parts at the spec pivots (section 5).
  Small deviations from the spec (only to avoid floating / invisible parts or the model falling):
    - Forearm_Front: size Y 2.0 -> 2.4, centre Y 2.0 -> 1.8 (spec leaves a 0.2 stud gap between forearm bottom Y 1.0 and paw top Y 0.8)
    - Forehead_Horn base: centre Y 9.3 -> 9.15 (spec base starts 0.1 stud ABOVE the cranium top Y 8.8 = floating)
    - Fangs: Z -5.4 -> -6.05 and Y 6.8 -> 6.55 (at the spec position they are completely inside the snout / jaw = invisible)
    - Claws: centre Y 0.22 -> 0.225 so their bottom sits exactly on Y = 0 (spec 0.22 dips 0.005 below the ground)
    - HumanoidRootPart stays Anchored: with every part unanchored AND CanCollide = false (spec) the model falls through the baseplate; set ANCHOR_ROOT = false in the script if a Humanoid / controller holds it
    - Wing bone 2 direction and feather fan angles are not numeric in the spec: chosen so the wing tips reach about X +-7 and the wing top about Y 11 (spec bbox 14 x 11.5) like the front / back views
    - Chest armour gold rim: a 0.1 stud wider gold backing plate behind each orange plate (spec: 'viền mỏng 0.1 stud')
    - Shoulder / thigh top: thin SECONDARY_ORANGE plate on the top face (spec: 'mặt trên dán mảng SECONDARY_ORANGE', 'khớp vai/đùi' orange)
]]

local ANCHOR_ROOT = true   -- keep HumanoidRootPart anchored (all parts are CanCollide = false, an unanchored model would fall through the floor)

local old = workspace:FindFirstChild("PyroDrake")
if old then old:Destroy() end

local model = Instance.new("Model")
model.Name = "PyroDrake"

local folders = {}
local function folder(name, parentName)
	local key = (parentName and (parentName .. '/') or '') .. name
	if folders[key] then return folders[key] end
	local f
	if parentName then
		f = Instance.new("Model")   -- left / right sub-module (a Model so it can have its own pivot)
		f.Parent = folder(parentName)
	else
		f = Instance.new("Folder")
		f.Parent = model
	end
	f.Name = name
	folders[key] = f
	return f
end

local made = {}
local function mk(name, folderName, subName, size, cframe, color, material)
	local p = Instance.new("Part")
	p.Name = name
	p.Size = size
	p.CFrame = cframe
	p.Color = color
	p.Material = material
	p.TopSurface = Enum.SurfaceType.Smooth
	p.BottomSurface = Enum.SurfaceType.Smooth
	p.Anchored = true          -- anchored while building, released at the end
	p.CanCollide = false
	p.CastShadow = material ~= Enum.Material.Neon
	p.Parent = folder(subName or folderName, subName and folderName or nil)
	made[name] = p
	return p
end

local SP, NEON = Enum.Material.SmoothPlastic, Enum.Material.Neon

-- HumanoidRootPart (invisible, PrimaryPart)
local root = Instance.new("Part")
root.Name = "HumanoidRootPart"
root.Size = Vector3.new(2, 2, 2)
root.CFrame = CFrame.new(0, 4.5, 0)
root.Transparency = 1
root.CanCollide = false
root.Anchored = true
root.Parent = model
model.PrimaryPart = root

-- ===== Torso
mk("Torso_Main", "Torso", nil, Vector3.new(3.4, 3.2, 5.2), CFrame.new(0, 4.5, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Neck_Base", "Torso", nil, Vector3.new(2.6, 2.4, 2.2), CFrame.new(0, 5.8, -2.2, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#B83227"), SP)
mk("Chest_Armor_Rim_1", "Torso", nil, Vector3.new(2.6, 0.9, 0.3), CFrame.new(0, 3.8, -2.62, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#F7B538"), SP)
mk("Chest_Armor_1", "Torso", nil, Vector3.new(2.4, 0.7, 0.4), CFrame.new(0, 3.8, -2.7, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Chest_Armor_Rim_2", "Torso", nil, Vector3.new(2.6, 0.9, 0.3), CFrame.new(0, 4.4, -2.62, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#F7B538"), SP)
mk("Chest_Armor_2", "Torso", nil, Vector3.new(2.4, 0.7, 0.4), CFrame.new(0, 4.4, -2.7, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Chest_Armor_Rim_3", "Torso", nil, Vector3.new(2.6, 0.9, 0.3), CFrame.new(0, 5, -2.62, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#F7B538"), SP)
mk("Chest_Armor_3", "Torso", nil, Vector3.new(2.4, 0.7, 0.4), CFrame.new(0, 5, -2.7, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Chest_Core", "Torso", nil, Vector3.new(1.4, 1.5, 0.35), CFrame.new(0, 4.8, -2.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#FFE64D"), NEON)
mk("Spine_Plate_1", "Torso", nil, Vector3.new(0.8, 0.6, 1), CFrame.new(0, 6.3, -1.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Spine_Plate_2", "Torso", nil, Vector3.new(0.8, 0.6, 1), CFrame.new(0, 6.3, 0.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Spine_Plate_3", "Torso", nil, Vector3.new(0.8, 0.6, 1), CFrame.new(0, 6.1, 1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)

-- ===== Head
mk("Cranium", "Head", nil, Vector3.new(3.4, 2.4, 3), CFrame.new(0, 7.6, -3.4, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Snout_Upper", "Head", nil, Vector3.new(2.6, 1.3, 2), CFrame.new(0, 7.2, -5.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Nostril_L", "Head", nil, Vector3.new(0.3, 0.3, 0.1), CFrame.new(-0.6, 7.2, -6.22, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Nostril_R", "Head", nil, Vector3.new(0.3, 0.3, 0.1), CFrame.new(0.6, 7.2, -6.22, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Jaw_Lower", "Head", nil, Vector3.new(2.4, 0.8, 3.6), CFrame.new(0, 6.3, -4.3, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Fang_L", "Head", nil, Vector3.new(0.25, 0.4, 0.25), CFrame.new(-1, 6.55, -6.05, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#FFFFFF"), SP)
mk("Fang_R", "Head", nil, Vector3.new(0.25, 0.4, 0.25), CFrame.new(1, 6.55, -6.05, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#FFFFFF"), SP)
mk("Eye_L", "Head", nil, Vector3.new(0.7, 0.65, 0.3), CFrame.new(-1.35, 7.6, -4.85, 0.97443, 0.08525, 0.20791, -0.08716, 0.99619, 0, -0.20712, -0.01812, 0.97815), Color3.fromHex("#FFE64D"), NEON)
mk("Eye_R", "Head", nil, Vector3.new(0.7, 0.65, 0.3), CFrame.new(1.35, 7.6, -4.85, 0.97443, -0.08525, -0.20791, 0.08716, 0.99619, 0, 0.20712, -0.01812, 0.97815), Color3.fromHex("#FFE64D"), NEON)
mk("Forehead_Horn_Base", "Head", nil, Vector3.new(0.8, 0.8, 0.8), CFrame.new(0, 9.15, -4.2, 1, 0, 0, 0, 0.96593, 0.25882, 0, -0.25882, 0.96593), Color3.fromHex("#F7B538"), SP)
mk("Forehead_Horn_Tip", "Head", nil, Vector3.new(0.55, 1, 0.55), CFrame.new(0, 9.97104, -4.42, 1, 0, 0, 0, 0.96593, 0.25882, 0, -0.25882, 0.96593), Color3.fromHex("#FFE64D"), NEON)
mk("Back_Horn_Root_L", "Head", nil, Vector3.new(0.6, 0.85, 0.6), CFrame.new(-1.25938, 8.77234, -2.62161, 0.96593, 0.14845, 0.21201, 0, 0.81915, -0.57358, -0.25882, 0.55403, 0.79124), Color3.fromHex("#B83227"), SP)
mk("Back_Horn_Root_R", "Head", nil, Vector3.new(0.6, 0.85, 0.6), CFrame.new(1.25938, 8.77234, -2.62161, 0.96593, -0.14845, -0.21201, 0, 0.81915, -0.57358, 0.25882, 0.55403, 0.79124), Color3.fromHex("#B83227"), SP)
mk("Back_Horn_Tip_L", "Head", nil, Vector3.new(0.6, 0.8, 0.6), CFrame.new(-1.14062, 9.42766, -2.17839, 0.96593, 0.14845, 0.21201, 0, 0.81915, -0.57358, -0.25882, 0.55403, 0.79124), Color3.fromHex("#F7B538"), SP)
mk("Back_Horn_Tip_R", "Head", nil, Vector3.new(0.6, 0.8, 0.6), CFrame.new(1.14062, 9.42766, -2.17839, 0.96593, -0.14845, -0.21201, 0, 0.81915, -0.57358, 0.25882, 0.55403, 0.79124), Color3.fromHex("#F7B538"), SP)
mk("Cheek_Fin_1_L", "Head", nil, Vector3.new(0.6, 0.4, 1.1), CFrame.new(-1.9, 7.2, -2.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Cheek_Fin_1_R", "Head", nil, Vector3.new(0.6, 0.4, 1.1), CFrame.new(1.9, 7.2, -2.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Cheek_Fin_2_L", "Head", nil, Vector3.new(0.6, 0.4, 1.1), CFrame.new(-1.9, 7.7, -2.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Cheek_Fin_2_R", "Head", nil, Vector3.new(0.6, 0.4, 1.1), CFrame.new(1.9, 7.7, -2.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Cheek_Fin_3_L", "Head", nil, Vector3.new(0.6, 0.4, 1.1), CFrame.new(-1.9, 8.2, -2.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Cheek_Fin_3_R", "Head", nil, Vector3.new(0.6, 0.4, 1.1), CFrame.new(1.9, 8.2, -2.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)

-- ===== FrontLeftLeg
mk("Shoulder_Block_L", "FrontLegs", "FrontLeftLeg", Vector3.new(1.4, 1.8, 1.6), CFrame.new(-2.1, 3.8, -1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Shoulder_Top_L", "FrontLegs", "FrontLeftLeg", Vector3.new(1.42, 0.12, 1.62), CFrame.new(-2.1, 4.71, -1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Forearm_Front_L", "FrontLegs", "FrontLeftLeg", Vector3.new(1.2, 2.4, 1.3), CFrame.new(-2.1, 1.8, -1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Paw_Front_L", "FrontLegs", "FrontLeftLeg", Vector3.new(1.5, 0.8, 1.8), CFrame.new(-2.1, 0.4, -1.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Claw_Front_1_L", "FrontLegs", "FrontLeftLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(-2.55, 0.225, -2.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Front_2_L", "FrontLegs", "FrontLeftLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(-2.1, 0.225, -2.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Front_3_L", "FrontLegs", "FrontLeftLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(-1.65, 0.225, -2.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)

-- ===== FrontRightLeg
mk("Shoulder_Block_R", "FrontLegs", "FrontRightLeg", Vector3.new(1.4, 1.8, 1.6), CFrame.new(2.1, 3.8, -1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Shoulder_Top_R", "FrontLegs", "FrontRightLeg", Vector3.new(1.42, 0.12, 1.62), CFrame.new(2.1, 4.71, -1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Forearm_Front_R", "FrontLegs", "FrontRightLeg", Vector3.new(1.2, 2.4, 1.3), CFrame.new(2.1, 1.8, -1.6, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Paw_Front_R", "FrontLegs", "FrontRightLeg", Vector3.new(1.5, 0.8, 1.8), CFrame.new(2.1, 0.4, -1.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Claw_Front_1_R", "FrontLegs", "FrontRightLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(2.55, 0.225, -2.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Front_2_R", "FrontLegs", "FrontRightLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(2.1, 0.225, -2.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Front_3_R", "FrontLegs", "FrontRightLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(1.65, 0.225, -2.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)

-- ===== BackLeftLeg
mk("Thigh_Block_L", "BackLegs", "BackLeftLeg", Vector3.new(1.5, 2.2, 2), CFrame.new(-2.1, 3.5, 1.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Thigh_Top_L", "BackLegs", "BackLeftLeg", Vector3.new(1.52, 0.12, 2.02), CFrame.new(-2.1, 4.61, 1.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Shin_L", "BackLegs", "BackLeftLeg", Vector3.new(1.2, 1.8, 1.3), CFrame.new(-2.1, 1.6, 2.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Paw_Back_L", "BackLegs", "BackLeftLeg", Vector3.new(1.5, 0.8, 1.8), CFrame.new(-2.1, 0.4, 1.9, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Claw_Back_1_L", "BackLegs", "BackLeftLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(-2.55, 0.225, 0.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Back_2_L", "BackLegs", "BackLeftLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(-2.1, 0.225, 0.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Back_3_L", "BackLegs", "BackLeftLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(-1.65, 0.225, 0.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)

-- ===== BackRightLeg
mk("Thigh_Block_R", "BackLegs", "BackRightLeg", Vector3.new(1.5, 2.2, 2), CFrame.new(2.1, 3.5, 1.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Thigh_Top_R", "BackLegs", "BackRightLeg", Vector3.new(1.52, 0.12, 2.02), CFrame.new(2.1, 4.61, 1.8, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Shin_R", "BackLegs", "BackRightLeg", Vector3.new(1.2, 1.8, 1.3), CFrame.new(2.1, 1.6, 2.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Paw_Back_R", "BackLegs", "BackRightLeg", Vector3.new(1.5, 0.8, 1.8), CFrame.new(2.1, 0.4, 1.9, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Claw_Back_1_R", "BackLegs", "BackRightLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(2.55, 0.225, 0.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Back_2_R", "BackLegs", "BackRightLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(2.1, 0.225, 0.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)
mk("Claw_Back_3_R", "BackLegs", "BackRightLeg", Vector3.new(0.35, 0.45, 0.5), CFrame.new(1.65, 0.225, 0.85, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#6E1D17"), SP)

-- ===== LeftWing
mk("Wing_Arm1_L", "Wings", "LeftWing", Vector3.new(0.7, 0.7, 2.4), CFrame.new(-2.51925, 6.57135, -0.5, 0, 0.64279, -0.76604, 0, 0.76604, 0.64279, 1, 0, 0), Color3.fromHex("#B83227"), SP)
mk("Wing_Arm2_L", "Wings", "LeftWing", Vector3.new(0.6, 0.6, 4.8), CFrame.new(-4.39208, 9.16507, -0.07619, 0.09357, 0.88603, -0.45408, -0.17881, 0.46362, 0.8678, 0.97942, 0, 0.20181), Color3.fromHex("#B83227"), SP)
mk("Feather_1_Base_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.94), CFrame.new(-5.74, 10.58816, 0.53722, -0.83168, -0.42401, -0.3585, 0.40065, -0.01126, -0.91616, 0.38442, -0.90559, 0.17925), Color3.fromHex("#B83227"), SP)
mk("Feather_1_Mid_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.7), CFrame.new(-6.38529, 8.93908, 0.85987, -0.83168, -0.42401, -0.3585, 0.40065, -0.01126, -0.91616, 0.38442, -0.90559, 0.17925), Color3.fromHex("#EA6A20"), SP)
mk("Feather_1_Tip_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.2), CFrame.new(-6.89794, 7.62897, 1.1162, -0.83168, -0.42401, -0.3585, 0.40065, -0.01126, -0.91616, 0.38442, -0.90559, 0.17925), Color3.fromHex("#F7B538"), SP)
mk("Feather_2_Base_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.78), CFrame.new(-5.35895, 10.06216, 0.39864, -0.83397, -0.4714, -0.28685, 0.34601, -0.04179, -0.9373, 0.42985, -0.88093, 0.19796), Color3.fromHex("#B83227"), SP)
mk("Feather_2_Mid_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.56), CFrame.new(-5.83225, 8.51562, 0.72528, -0.83397, -0.4714, -0.28685, 0.34601, -0.04179, -0.9373, 0.42985, -0.88093, 0.19796), Color3.fromHex("#EA6A20"), SP)
mk("Feather_2_Tip_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.1), CFrame.new(-6.20802, 7.28776, 0.98461, -0.83397, -0.4714, -0.28685, 0.34601, -0.04179, -0.9373, 0.42985, -0.88093, 0.19796), Color3.fromHex("#F7B538"), SP)
mk("Feather_3_Base_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.58), CFrame.new(-4.98325, 9.56156, 0.25229, -0.82571, -0.52282, -0.21181, 0.29271, -0.07612, -0.95317, 0.48221, -0.84904, 0.21589), Color3.fromHex("#B83227"), SP)
mk("Feather_3_Mid_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.385), CFrame.new(-5.29303, 8.16755, 0.56803, -0.82571, -0.52282, -0.21181, 0.29271, -0.07612, -0.95317, 0.48221, -0.84904, 0.21589), Color3.fromHex("#EA6A20"), SP)
mk("Feather_3_Tip_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 0.975), CFrame.new(-5.53873, 7.06188, 0.81846, -0.82571, -0.52282, -0.21181, 0.29271, -0.07612, -0.95317, 0.48221, -0.84904, 0.21589), Color3.fromHex("#F7B538"), SP)
mk("Feather_4_Base_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.38), CFrame.new(-4.62162, 9.06669, 0.10185, -0.805, -0.57779, -0.13468, 0.24326, -0.11439, -0.96319, 0.54111, -0.80813, 0.23264), Color3.fromHex("#B83227"), SP)
mk("Feather_4_Mid_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.21), CFrame.new(-4.79334, 7.83862, 0.39846, -0.805, -0.57779, -0.13468, 0.24326, -0.11439, -0.96319, 0.54111, -0.80813, 0.23264), Color3.fromHex("#EA6A20"), SP)
mk("Feather_4_Tip_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 0.85), CFrame.new(-4.92937, 6.8658, 0.63342, -0.805, -0.57779, -0.13468, 0.24326, -0.11439, -0.96319, 0.54111, -0.80813, 0.23264), Color3.fromHex("#F7B538"), SP)
mk("Feather_5_Base_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1.14), CFrame.new(-4.27406, 8.59526, -0.05741, -0.77025, -0.6352, -0.05689, 0.20048, -0.15648, -0.96712, 0.60542, -0.75633, 0.24788), Color3.fromHex("#B83227"), SP)
mk("Feather_5_Mid_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 1), CFrame.new(-4.33379, 7.57978, 0.20286, -0.77025, -0.6352, -0.05689, 0.20048, -0.15648, -0.96712, 0.60542, -0.75633, 0.24788), Color3.fromHex("#EA6A20"), SP)
mk("Feather_5_Tip_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 0.7), CFrame.new(-4.38101, 6.77707, 0.40859, -0.77025, -0.6352, -0.05689, 0.20048, -0.15648, -0.96712, 0.60542, -0.75633, 0.24788), Color3.fromHex("#F7B538"), SP)
mk("Feather_6_Base_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 0.9), CFrame.new(-3.94533, 8.12596, -0.22069, -0.72044, -0.69322, 0.0201, 0.16727, -0.20183, -0.96503, 0.67304, -0.69189, 0.26136), Color3.fromHex("#B83227"), SP)
mk("Feather_6_Mid_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 0.79), CFrame.new(-3.92874, 7.32981, -0.00506, -0.72044, -0.69322, 0.0201, 0.16727, -0.20183, -0.96503, 0.67304, -0.69189, 0.26136), Color3.fromHex("#EA6A20"), SP)
mk("Feather_6_Tip_L", "Wings", "LeftWing", Vector3.new(0.6, 0.35, 0.55), CFrame.new(-3.91567, 6.70254, 0.16482, -0.72044, -0.69322, 0.0201, 0.16727, -0.20183, -0.96503, 0.67304, -0.69189, 0.26136), Color3.fromHex("#F7B538"), SP)

-- ===== RightWing
mk("Wing_Arm1_R", "Wings", "RightWing", Vector3.new(0.7, 0.7, 2.4), CFrame.new(2.51925, 6.57135, -0.5, 0, -0.64279, 0.76604, 0, 0.76604, 0.64279, -1, 0, 0), Color3.fromHex("#B83227"), SP)
mk("Wing_Arm2_R", "Wings", "RightWing", Vector3.new(0.6, 0.6, 4.8), CFrame.new(4.39208, 9.16507, -0.07619, 0.09357, -0.88603, 0.45408, 0.17881, 0.46362, 0.8678, -0.97942, 0, 0.20181), Color3.fromHex("#B83227"), SP)
mk("Feather_1_Base_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.94), CFrame.new(5.74, 10.58816, 0.53722, -0.83168, 0.42401, 0.3585, -0.40065, -0.01126, -0.91616, -0.38442, -0.90559, 0.17925), Color3.fromHex("#B83227"), SP)
mk("Feather_1_Mid_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.7), CFrame.new(6.38529, 8.93908, 0.85987, -0.83168, 0.42401, 0.3585, -0.40065, -0.01126, -0.91616, -0.38442, -0.90559, 0.17925), Color3.fromHex("#EA6A20"), SP)
mk("Feather_1_Tip_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.2), CFrame.new(6.89794, 7.62897, 1.1162, -0.83168, 0.42401, 0.3585, -0.40065, -0.01126, -0.91616, -0.38442, -0.90559, 0.17925), Color3.fromHex("#F7B538"), SP)
mk("Feather_2_Base_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.78), CFrame.new(5.35895, 10.06216, 0.39864, -0.83397, 0.4714, 0.28685, -0.34601, -0.04179, -0.9373, -0.42985, -0.88093, 0.19796), Color3.fromHex("#B83227"), SP)
mk("Feather_2_Mid_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.56), CFrame.new(5.83225, 8.51562, 0.72528, -0.83397, 0.4714, 0.28685, -0.34601, -0.04179, -0.9373, -0.42985, -0.88093, 0.19796), Color3.fromHex("#EA6A20"), SP)
mk("Feather_2_Tip_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.1), CFrame.new(6.20802, 7.28776, 0.98461, -0.83397, 0.4714, 0.28685, -0.34601, -0.04179, -0.9373, -0.42985, -0.88093, 0.19796), Color3.fromHex("#F7B538"), SP)
mk("Feather_3_Base_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.58), CFrame.new(4.98325, 9.56156, 0.25229, -0.82571, 0.52282, 0.21181, -0.29271, -0.07612, -0.95317, -0.48221, -0.84904, 0.21589), Color3.fromHex("#B83227"), SP)
mk("Feather_3_Mid_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.385), CFrame.new(5.29303, 8.16755, 0.56803, -0.82571, 0.52282, 0.21181, -0.29271, -0.07612, -0.95317, -0.48221, -0.84904, 0.21589), Color3.fromHex("#EA6A20"), SP)
mk("Feather_3_Tip_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 0.975), CFrame.new(5.53873, 7.06188, 0.81846, -0.82571, 0.52282, 0.21181, -0.29271, -0.07612, -0.95317, -0.48221, -0.84904, 0.21589), Color3.fromHex("#F7B538"), SP)
mk("Feather_4_Base_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.38), CFrame.new(4.62162, 9.06669, 0.10185, -0.805, 0.57779, 0.13468, -0.24326, -0.11439, -0.96319, -0.54111, -0.80813, 0.23264), Color3.fromHex("#B83227"), SP)
mk("Feather_4_Mid_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.21), CFrame.new(4.79334, 7.83862, 0.39846, -0.805, 0.57779, 0.13468, -0.24326, -0.11439, -0.96319, -0.54111, -0.80813, 0.23264), Color3.fromHex("#EA6A20"), SP)
mk("Feather_4_Tip_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 0.85), CFrame.new(4.92937, 6.8658, 0.63342, -0.805, 0.57779, 0.13468, -0.24326, -0.11439, -0.96319, -0.54111, -0.80813, 0.23264), Color3.fromHex("#F7B538"), SP)
mk("Feather_5_Base_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1.14), CFrame.new(4.27406, 8.59526, -0.05741, -0.77025, 0.6352, 0.05689, -0.20048, -0.15648, -0.96712, -0.60542, -0.75633, 0.24788), Color3.fromHex("#B83227"), SP)
mk("Feather_5_Mid_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 1), CFrame.new(4.33379, 7.57978, 0.20286, -0.77025, 0.6352, 0.05689, -0.20048, -0.15648, -0.96712, -0.60542, -0.75633, 0.24788), Color3.fromHex("#EA6A20"), SP)
mk("Feather_5_Tip_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 0.7), CFrame.new(4.38101, 6.77707, 0.40859, -0.77025, 0.6352, 0.05689, -0.20048, -0.15648, -0.96712, -0.60542, -0.75633, 0.24788), Color3.fromHex("#F7B538"), SP)
mk("Feather_6_Base_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 0.9), CFrame.new(3.94533, 8.12596, -0.22069, -0.72044, 0.69322, -0.0201, -0.16727, -0.20183, -0.96503, -0.67304, -0.69189, 0.26136), Color3.fromHex("#B83227"), SP)
mk("Feather_6_Mid_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 0.79), CFrame.new(3.92874, 7.32981, -0.00506, -0.72044, 0.69322, -0.0201, -0.16727, -0.20183, -0.96503, -0.67304, -0.69189, 0.26136), Color3.fromHex("#EA6A20"), SP)
mk("Feather_6_Tip_R", "Wings", "RightWing", Vector3.new(0.6, 0.35, 0.55), CFrame.new(3.91567, 6.70254, 0.16482, -0.72044, 0.69322, -0.0201, -0.16727, -0.20183, -0.96503, -0.67304, -0.69189, 0.26136), Color3.fromHex("#F7B538"), SP)

-- ===== Tail
mk("Tail_Seg_1", "Tail", nil, Vector3.new(2, 1.8, 1.4), CFrame.new(0, 4.2, 3.1, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Tail_Belly_1", "Tail", nil, Vector3.new(1.7, 0.2, 1.26), CFrame.new(0, 3.35, 3.1, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Tail_Seg_2", "Tail", nil, Vector3.new(1.6, 1.4, 1.3), CFrame.new(0, 4.3, 4.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Tail_Belly_2", "Tail", nil, Vector3.new(1.36, 0.2, 1.17), CFrame.new(0, 3.65, 4.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#EA6A20"), SP)
mk("Tail_Seg_3", "Tail", nil, Vector3.new(1.2, 1.1, 1.2), CFrame.new(0, 4.6, 5.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Tail_Belly_3", "Tail", nil, Vector3.new(1.02, 0.2, 1.08), CFrame.new(0, 4.1, 5.2, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#F7B538"), SP)
mk("Tail_Seg_4", "Tail", nil, Vector3.new(0.9, 0.9, 1.1), CFrame.new(0, 5, 6.1, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#B83227"), SP)
mk("Tail_Belly_4", "Tail", nil, Vector3.new(0.765, 0.2, 0.99), CFrame.new(0, 4.6, 6.1, 1, 0, 0, 0, 1, 0, 0, 0, 1), Color3.fromHex("#F7B538"), SP)
mk("Tail_Flame_Core", "Tail", nil, Vector3.new(1.1, 1.6, 1.1), CFrame.new(0, 5.4, 6.8, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#FFE64D"), NEON)
mk("Tail_Spark_1", "Tail", nil, Vector3.new(0.4, 0.4, 0.4), CFrame.new(0.6, 5.68978, 6.87765, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#F7B538"), NEON)
mk("Tail_Spark_2", "Tail", nil, Vector3.new(0.4, 0.4, 0.4), CFrame.new(-0.6, 5.68978, 6.87765, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#F7B538"), NEON)
mk("Tail_Spark_3", "Tail", nil, Vector3.new(0.4, 0.4, 0.4), CFrame.new(0, 6.16927, 7.21318, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#FFE64D"), NEON)
mk("Tail_Spark_4", "Tail", nil, Vector3.new(0.4, 0.4, 0.4), CFrame.new(0.45, 4.92304, 7.03455, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#EA6A20"), NEON)
mk("Tail_Spark_5", "Tail", nil, Vector3.new(0.4, 0.4, 0.4), CFrame.new(-0.45, 4.92304, 7.03455, 1, 0, 0, 0, 0.96593, -0.25882, 0, 0.25882, 0.96593), Color3.fromHex("#EA6A20"), NEON)

-- ===== internal welds: every sub-part -> its module's main part
local function weld(a, b)
	local w = Instance.new("WeldConstraint")
	w.Part0 = a
	w.Part1 = b
	w.Parent = b
end
for _, n in ipairs({"Neck_Base", "Chest_Armor_Rim_1", "Chest_Armor_1", "Chest_Armor_Rim_2", "Chest_Armor_2", "Chest_Armor_Rim_3", "Chest_Armor_3", "Chest_Core", "Spine_Plate_1", "Spine_Plate_2", "Spine_Plate_3"}) do weld(made["Torso_Main"], made[n]) end
for _, n in ipairs({"Snout_Upper", "Nostril_L", "Nostril_R", "Jaw_Lower", "Fang_L", "Fang_R", "Eye_L", "Eye_R", "Forehead_Horn_Base", "Forehead_Horn_Tip", "Back_Horn_Root_L", "Back_Horn_Root_R", "Back_Horn_Tip_L", "Back_Horn_Tip_R", "Cheek_Fin_1_L", "Cheek_Fin_1_R", "Cheek_Fin_2_L", "Cheek_Fin_2_R", "Cheek_Fin_3_L", "Cheek_Fin_3_R"}) do weld(made["Cranium"], made[n]) end
for _, n in ipairs({"Shoulder_Top_L", "Forearm_Front_L", "Paw_Front_L", "Claw_Front_1_L", "Claw_Front_2_L", "Claw_Front_3_L"}) do weld(made["Shoulder_Block_L"], made[n]) end
for _, n in ipairs({"Shoulder_Top_R", "Forearm_Front_R", "Paw_Front_R", "Claw_Front_1_R", "Claw_Front_2_R", "Claw_Front_3_R"}) do weld(made["Shoulder_Block_R"], made[n]) end
for _, n in ipairs({"Thigh_Top_L", "Shin_L", "Paw_Back_L", "Claw_Back_1_L", "Claw_Back_2_L", "Claw_Back_3_L"}) do weld(made["Thigh_Block_L"], made[n]) end
for _, n in ipairs({"Thigh_Top_R", "Shin_R", "Paw_Back_R", "Claw_Back_1_R", "Claw_Back_2_R", "Claw_Back_3_R"}) do weld(made["Thigh_Block_R"], made[n]) end
for _, n in ipairs({"Wing_Arm2_L", "Feather_1_Base_L", "Feather_1_Mid_L", "Feather_1_Tip_L", "Feather_2_Base_L", "Feather_2_Mid_L", "Feather_2_Tip_L", "Feather_3_Base_L", "Feather_3_Mid_L", "Feather_3_Tip_L", "Feather_4_Base_L", "Feather_4_Mid_L", "Feather_4_Tip_L", "Feather_5_Base_L", "Feather_5_Mid_L", "Feather_5_Tip_L", "Feather_6_Base_L", "Feather_6_Mid_L", "Feather_6_Tip_L"}) do weld(made["Wing_Arm1_L"], made[n]) end
for _, n in ipairs({"Wing_Arm2_R", "Feather_1_Base_R", "Feather_1_Mid_R", "Feather_1_Tip_R", "Feather_2_Base_R", "Feather_2_Mid_R", "Feather_2_Tip_R", "Feather_3_Base_R", "Feather_3_Mid_R", "Feather_3_Tip_R", "Feather_4_Base_R", "Feather_4_Mid_R", "Feather_4_Tip_R", "Feather_5_Base_R", "Feather_5_Mid_R", "Feather_5_Tip_R", "Feather_6_Base_R", "Feather_6_Mid_R", "Feather_6_Tip_R"}) do weld(made["Wing_Arm1_R"], made[n]) end
for _, n in ipairs({"Tail_Belly_1", "Tail_Seg_2", "Tail_Belly_2", "Tail_Seg_3", "Tail_Belly_3", "Tail_Seg_4", "Tail_Belly_4", "Tail_Flame_Core", "Tail_Spark_1", "Tail_Spark_2", "Tail_Spark_3", "Tail_Spark_4", "Tail_Spark_5"}) do weld(made["Tail_Seg_1"], made[n]) end

-- ===== Motor6D joints at the spec pivots (section 5)
local function motor(name, part0, part1, pivot)
	local m = Instance.new("Motor6D")
	m.Name = name
	m.Part0 = part0
	m.Part1 = part1
	m.C0 = part0.CFrame:Inverse() * pivot
	m.C1 = part1.CFrame:Inverse() * pivot
	m.Parent = part0
end
motor("RootJoint", root, made["Torso_Main"], CFrame.new(0, 4.5, 0))
motor("Neck", made["Torso_Main"], made["Cranium"], CFrame.new(0, 6.8, -2.8))
motor("LeftShoulder", made["Torso_Main"], made["Shoulder_Block_L"], CFrame.new(-2.1, 3.8, -1.6))
motor("RightShoulder", made["Torso_Main"], made["Shoulder_Block_R"], CFrame.new(2.1, 3.8, -1.6))
motor("LeftHip", made["Torso_Main"], made["Thigh_Block_L"], CFrame.new(-2.1, 3.5, 1.8))
motor("RightHip", made["Torso_Main"], made["Thigh_Block_R"], CFrame.new(2.1, 3.5, 1.8))
motor("LeftWingJoint", made["Torso_Main"], made["Wing_Arm1_L"], CFrame.new(-1.6, 5.8, -0.5))
motor("RightWingJoint", made["Torso_Main"], made["Wing_Arm1_R"], CFrame.new(1.6, 5.8, -0.5))
motor("TailJoint", made["Torso_Main"], made["Tail_Seg_1"], CFrame.new(0, 4.2, 2.6))

-- ===== release (spec: parts unanchored, CanCollide = false)
for _, p in pairs(made) do p.Anchored = false end
root.Anchored = ANCHOR_ROOT
model.Parent = workspace
print("PyroDrake built: 115 parts + HumanoidRootPart, 9 Motor6D")
