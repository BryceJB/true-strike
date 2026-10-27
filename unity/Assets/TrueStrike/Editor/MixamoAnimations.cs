using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrueStrike.Core;
using TrueStrike.Game;
using UnityEditor;
using UnityEngine;

namespace TrueStrike.EditorTools
{
    /// <summary>
    /// Sets up Mixamo files dropped into Assets/TrueStrike/Animations/Mixamo and turns them into
    /// one animation set per form. Each file is named after its role (Idle.fbx, Light_Right.fbx, ...);
    /// see docs/animation-setup.md for the list.
    /// </summary>
    public sealed class MixamoAnimations : AssetPostprocessor
    {
        const string MixamoFolder = "Assets/TrueStrike/Animations/Mixamo";
        const string SharedFolder = MixamoFolder + "/Shared";
        const string OutputFolder = "Assets/TrueStrike/Animations/Resources/" + FighterAnimSet.ResourceFolder;
        const string CharacterName = "Character";

        static readonly string[] LoopingRoles =
        {
            "Idle", "WalkForward", "WalkBack", "StrafeLeft", "StrafeRight",
            "GuardHigh", "GuardLow", "GuardLeft", "GuardRight", "BackBlockLeft", "BackBlockRight",
        };

        static bool IsMixamoFile(string path)
        {
            return path.Replace('\\', '/').StartsWith(MixamoFolder + "/") && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);
        }

        static bool IsLooping(string role)
        {
            return LoopingRoles.Contains(role, System.StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>A role ending in Right gets a mirrored Left copy, used when there is no Left file.</summary>
        static string MirroredRole(string role)
        {
            int at = role.LastIndexOf("Right", System.StringComparison.Ordinal);
            return at >= 0 && at + 5 == role.Length ? role.Substring(0, at) + "Left" : null;
        }

        void OnPreprocessModel()
        {
            if (!IsMixamoFile(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = Path.GetFileNameWithoutExtension(assetPath) != CharacterName;
        }

        void OnPreprocessAnimation()
        {
            if (!IsMixamoFile(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            var takes = importer.defaultClipAnimations;
            if (takes == null || takes.Length == 0) return;

            // Keep a trim made in the Inspector (for example one hit cut out of a combo), but
            // only while the file is the same one: a replaced file starts untrimmed.
            var take = takes[0];
            var existing = importer.clipAnimations;
            string fingerprint = FileFingerprint(assetPath);
            bool sameFile = importer.userData == fingerprint;
            importer.userData = fingerprint;
            if (sameFile && existing != null && existing.Length > 0
                && existing[0].firstFrame >= take.firstFrame && existing[0].lastFrame <= take.lastFrame)
            {
                take.firstFrame = existing[0].firstFrame;
                take.lastFrame = existing[0].lastFrame;
            }

            string role = Path.GetFileNameWithoutExtension(assetPath);
            var clips = new List<ModelImporterClipAnimation> { Setup(take, role, false) };
            string mirrored = MirroredRole(role);
            if (mirrored != null) clips.Add(Setup(take, mirrored + " (mirrored)", true));
            importer.clipAnimations = clips.ToArray();
        }

        static string FileFingerprint(string path)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            using (var stream = File.OpenRead(path))
                return "mixamo:" + System.BitConverter.ToString(md5.ComputeHash(stream)).Replace("-", "");
        }

        static ModelImporterClipAnimation Setup(ModelImporterClipAnimation take, string name, bool mirror)
        {
            string role = name.Replace(" (mirrored)", "");
            return new ModelImporterClipAnimation
            {
                name = name,
                takeName = take.takeName,
                firstFrame = take.firstFrame,
                lastFrame = take.lastFrame,
                loopTime = IsLooping(role),
                mirror = mirror,
                // The simulation moves the fighters, so clips stay in place.
                lockRootRotation = true,
                lockRootHeightY = true,
                lockRootPositionXZ = true,
                keepOriginalOrientation = true,
                keepOriginalPositionY = true,
                keepOriginalPositionXZ = true,
            };
        }

        [MenuItem("True Strike/Build Animation Sets")]
        public static void BuildAnimationSets()
        {
            var character = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoFolder + "/" + CharacterName + ".fbx");
            if (character == null)
            {
                EditorUtility.DisplayDialog("True Strike", "Put the Mixamo character at " + MixamoFolder + "/" + CharacterName + ".fbx first.", "OK");
                return;
            }

            Directory.CreateDirectory(OutputFolder);
            var shared = LoadClips(SharedFolder);
            var report = new List<string>();
            foreach (FormId form in System.Enum.GetValues(typeof(FormId)))
            {
                var clips = new Dictionary<string, AnimationClip>(shared, System.StringComparer.OrdinalIgnoreCase);
                foreach (var pair in LoadClips(MixamoFolder + "/" + form)) clips[pair.Key] = pair.Value;
                AddMirrors(clips);
                report.Add(form + ": " + clips.Count + " clips");
                SaveSet(form, character, clips);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("True Strike: built animation sets (" + string.Join(", ", report) + "). Press Play to see them.");
        }

        /// <summary>Clips by role from every FBX directly in a folder. Mirrored copies keep their suffix for now.</summary>
        static Dictionary<string, AnimationClip> LoadClips(string folder)
        {
            var clips = new Dictionary<string, AnimationClip>(System.StringComparer.OrdinalIgnoreCase);
            if (!AssetDatabase.IsValidFolder(folder)) return clips;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path).Replace('\\', '/') != folder) continue;
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                {
                    if (clip.name.StartsWith("__preview__")) continue;
                    clips[clip.name] = clip;
                }
            }
            return clips;
        }

        static void AddMirrors(Dictionary<string, AnimationClip> clips)
        {
            foreach (var pair in clips.ToList())
            {
                if (!pair.Key.EndsWith(" (mirrored)")) continue;
                clips.Remove(pair.Key);
                string role = pair.Key.Replace(" (mirrored)", "");
                if (!clips.ContainsKey(role)) clips[role] = pair.Value;
            }
        }

        static void SaveSet(FormId form, GameObject character, Dictionary<string, AnimationClip> clips)
        {
            string path = OutputFolder + "/" + form + ".asset";
            var set = AssetDatabase.LoadAssetAtPath<FighterAnimSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<FighterAnimSet>();
                AssetDatabase.CreateAsset(set, path);
            }

            // Keep impact times that were tuned by hand for clips that haven't changed. A replaced
            // file can keep the same clip object, so the clip's length has to match too.
            var oldImpacts = new Dictionary<AnimationClip, float>();
            foreach (var old in set.Clips)
            {
                if (old == null || old.Animation == null) continue;
                bool unchanged = Mathf.Abs(old.ClipLength - old.Animation.length) < 0.001f;
                if (unchanged && old.ImpactTime > 0f && old.ImpactTime < old.Animation.length) oldImpacts[old.Animation] = old.ImpactTime;
            }

            set.Character = character;
            set.Clips = new List<FighterAnimSet.Clip>();
            foreach (var pair in clips.OrderBy(p => p.Key))
            {
                float impact;
                if (!oldImpacts.TryGetValue(pair.Value, out impact)) impact = IsAttack(pair.Key) ? FindImpact(character, pair.Value) : 0f;
                set.Clips.Add(new FighterAnimSet.Clip { Role = pair.Key, Animation = pair.Value, ImpactTime = impact, ClipLength = pair.Value.length });
            }
            EditorUtility.SetDirty(set);
        }

        static bool IsAttack(string role)
        {
            string move = role.Split('_')[0];
            return System.Enum.GetNames(typeof(MoveId)).Contains(move) && move != "None" && move != "Count";
        }

        /// <summary>Guesses where the blow lands: the moment the sword hand moves fastest.</summary>
        static float FindImpact(GameObject characterAsset, AnimationClip clip)
        {
            var go = Object.Instantiate(characterAsset);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var animator = go.GetComponent<Animator>();
                var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                if (hand == null) return clip.length * 0.45f;

                const float step = 1f / 60f;
                float best = 0f, bestTime = clip.length * 0.45f;
                Vector3 last = Vector3.zero;
                AnimationMode.StartAnimationMode();
                try
                {
                    for (float t = 0f; t <= clip.length * 0.85f; t += step)
                    {
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(go, clip, t);
                        AnimationMode.EndSampling();
                        var pos = hand.position;
                        if (t > 0f)
                        {
                            float speed = (pos - last).magnitude / step;
                            if (speed > best && t > clip.length * 0.15f)
                            {
                                best = speed;
                                bestTime = t;
                            }
                        }
                        last = pos;
                    }
                }
                finally
                {
                    AnimationMode.StopAnimationMode();
                }
                return bestTime;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
