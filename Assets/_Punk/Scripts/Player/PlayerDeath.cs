using UnityEngine;
using UnityEngine.InputSystem;
using PunkGame.Characters;

namespace PunkGame.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInput), typeof(PlayerInputHandler), typeof(PlayerController))]
    public sealed class PlayerDeath : CharacterDeath
    {
        [Tooltip("Optional respawn location. When empty, the player's initial position and rotation are used.")]
        [SerializeField]
        private Transform _respawnPoint;

        private Vector3 _initialPosition;
        private Quaternion _initialRotation;

        protected override void Awake()
        {
            base.Awake();
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
        }

        protected override void ConfigureDeathBehaviours()
        {
            base.ConfigureDeathBehaviours();
            AddBehaviourToDisable(GetComponent<PlayerInput>());
            AddBehaviourToDisable(GetComponent<PlayerInputHandler>());
            AddBehaviourToDisable(GetComponent<PlayerController>());
            AddBehaviourToDisable(GetComponent<CharacterFootsteps>());
        }

        protected override void OnDeathRoutineCompleted()
        {
            Vector3 position = _respawnPoint != null ? _respawnPoint.position : _initialPosition;
            Quaternion rotation = _respawnPoint != null ? _respawnPoint.rotation : _initialRotation;
            transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
            Revive();
        }
        
        public void SetRespawnPose(Vector3 position, Quaternion rotation)
        {
            _initialPosition = position;
            _initialRotation = rotation;
        }
    }
}
