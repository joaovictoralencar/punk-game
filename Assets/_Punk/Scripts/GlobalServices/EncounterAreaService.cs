using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Data;
using UnityEngine;

namespace PunkGame
{
    public class EncounterAreaService : BootstrapServiceBehaviour<IEncounterAreaService>, IEncounterAreaService
    {
        protected override IEncounterAreaService Service => this;

        public event Action<GameObject, EncounterAreaData> PlayerEnteredCombatArea;
        public event Action<GameObject, EncounterAreaData> PlayerExitedCombatArea;

        public event Action<float> CountdownTicked;
        public event Action<EncounterAreaData> CountdownCompleted;

        private GameObject _activePlayer;
        private EncounterAreaData _activeEncounter;
        private bool _hasActiveEncounter;

        private CancellationTokenSource _countdownCancellation;

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            return UniTask.CompletedTask;
        }

        protected override void ShutdownService()
        {
            CancelCountdown();

            _activePlayer = null;
            _hasActiveEncounter = false;
        }

        public void RaisePlayerEnteredCombatArea(GameObject player, EncounterAreaData data)
        {
            if (player == null || _hasActiveEncounter)
                return;

            _activePlayer = player;
            _activeEncounter = data;
            _hasActiveEncounter = true;

            PlayerEnteredCombatArea?.Invoke(player, data);

            StartCountdown(data);
        }

        public void RaisePlayerExitedCombatArea(GameObject player, EncounterAreaData data)
        {
            PlayerExitedCombatArea?.Invoke(player, data);

            if (!IsActiveEncounter(player, data))
                return;

            AbortEncounter(player, data);
        }

        public void CompleteEncounter(GameObject player, EncounterAreaData data)
        {
            if (!IsActiveEncounter(player, data))
                return;

            CancelCountdown();

            _activePlayer = null;
            _hasActiveEncounter = false;
        }

        public void AbortEncounter(GameObject player, EncounterAreaData data)
        {
            if (!IsActiveEncounter(player, data))
                return;

            CancelCountdown();

            _activePlayer = null;
            _hasActiveEncounter = false;
        }

        private bool IsActiveEncounter(GameObject player, EncounterAreaData data)
        {
            return _hasActiveEncounter && _activePlayer == player && _activeEncounter.id == data.id;
        }

        private void StartCountdown(EncounterAreaData data)
        {
            CancelCountdown();

            _countdownCancellation = new CancellationTokenSource();

            RunCountdownAsync(data, _countdownCancellation.Token).Forget();
        }

        private async UniTaskVoid RunCountdownAsync(EncounterAreaData data, CancellationToken cancellationToken)
        {
            float remaining = Mathf.Max(0f, data.countdownDuration);

            try
            {
                CountdownTicked?.Invoke(remaining);

                while (remaining > 0f)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);

                    remaining -= Time.deltaTime;
                    remaining = Mathf.Max(0f, remaining);

                    CountdownTicked?.Invoke(remaining);
                }

                if (cancellationToken.IsCancellationRequested)
                    return;

                if (!_hasActiveEncounter ||
                    _activeEncounter.id != data.id)
                    return;

                CountdownCompleted?.Invoke(data);
            }
            catch (OperationCanceledException)
            {
                // The player left or the encounter was cancelled.
            }
        }

        private void CancelCountdown()
        {
            if (_countdownCancellation == null)
                return;

            if (!_countdownCancellation.IsCancellationRequested)
                _countdownCancellation.Cancel();

            _countdownCancellation.Dispose();
            _countdownCancellation = null;
        }
    }

    public interface IEncounterAreaService
    {
        event Action<GameObject, EncounterAreaData> PlayerEnteredCombatArea;
        event Action<GameObject, EncounterAreaData> PlayerExitedCombatArea;

        event Action<float> CountdownTicked;
        event Action<EncounterAreaData> CountdownCompleted;

        void RaisePlayerEnteredCombatArea(GameObject player, EncounterAreaData data);

        void RaisePlayerExitedCombatArea(GameObject player, EncounterAreaData data);

        void CompleteEncounter(GameObject player, EncounterAreaData data);

        void AbortEncounter(GameObject player, EncounterAreaData data);
    }
}