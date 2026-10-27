using TrueStrike.Core;
using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>
    /// Over-the-shoulder lock-on camera, like For Honor. It sits over the shoulder of the
    /// fighter's current stance and slides across when the stance switches.
    /// </summary>
    public sealed class DuelCamera : MonoBehaviour
    {
        public MatchRunner Runner;
        public FighterView Self;
        public FighterView Opponent;
        public int Index;

        public float Distance = 3.0f;
        public float Height = 2.0f;
        public float ShoulderOffset = 0.85f;
        public float FollowSharpness = 10f;
        public float ShoulderSwapSpeed = 4f;

        float _shoulder = 1f;

        void Start()
        {
            Snap();
        }

        public void Snap()
        {
            transform.position = DesiredPosition(out var lookAt);
            transform.rotation = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
        }

        void LateUpdate()
        {
            float target = Runner.State.Fighters[Index].Stance == Stance.Right ? 1f : -1f;
            _shoulder = Mathf.MoveTowards(_shoulder, target, ShoulderSwapSpeed * Time.deltaTime);

            var desired = DesiredPosition(out var lookAt);
            float t = 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
            var wanted = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted, t);
        }

        Vector3 DesiredPosition(out Vector3 lookAt)
        {
            var self = Self.Position;
            var opponent = Opponent.Position;
            self.y = 0f;
            opponent.y = 0f;
            var forward = opponent - self;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);

            lookAt = Vector3.Lerp(self, opponent, 0.6f) + Vector3.up * 1.1f;
            return self - forward * Distance + right * (ShoulderOffset * _shoulder) + Vector3.up * Height;
        }
    }
}
