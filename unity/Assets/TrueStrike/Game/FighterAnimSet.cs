using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>
    /// The character model and animation clips for one form. True Strike > Build Animation Sets
    /// fills these in from the Mixamo files, and you can fine-tune them in the Inspector.
    /// A fighter with no animation set falls back to the capsule mannequin.
    /// </summary>
    [CreateAssetMenu(menuName = "True Strike/Fighter Animation Set")]
    public sealed class FighterAnimSet : ScriptableObject
    {
        /// <summary>Where the prototype looks for each form's set: Resources/TrueStrikeAnims/Heron, and so on.</summary>
        public const string ResourceFolder = "TrueStrikeAnims";

        [Serializable]
        public sealed class Clip
        {
            /// <summary>The clip's role, such as Idle, GuardLeft or Light_Right. See docs/animation-setup.md.</summary>
            public string Role;
            public AnimationClip Animation;

            /// <summary>
            /// For attacks: the moment in the clip (seconds) when the blade should land. The
            /// clip is stretched so this moment falls on the move's first active frame.
            /// </summary>
            public float ImpactTime;
        }

        [Tooltip("A humanoid character model (Mixamo FBX with Animation Type set to Humanoid).")]
        public GameObject Character;

        [Tooltip("Blade grip, relative to the right hand bone.")]
        public Vector3 GripPosition = new Vector3(0f, 0.04f, 0.02f);
        public Vector3 GripRotation = new Vector3(0f, 0f, 90f);

        [Tooltip("Uniform scale for the character. Mixamo characters are already in metres.")]
        public float CharacterScale = 1f;

        public List<Clip> Clips = new List<Clip>();

        Dictionary<string, Clip> _byRole;

        public Clip Find(string role)
        {
            if (_byRole == null)
            {
                _byRole = new Dictionary<string, Clip>(StringComparer.OrdinalIgnoreCase);
                foreach (var clip in Clips)
                {
                    if (clip != null && clip.Animation != null && !string.IsNullOrEmpty(clip.Role)) _byRole[clip.Role] = clip;
                }
            }
            Clip found;
            return _byRole.TryGetValue(role, out found) ? found : null;
        }

        void OnValidate()
        {
            _byRole = null;
        }
    }
}
