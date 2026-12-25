using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.UI.Default;
using PrimeTween;
using PunkGame.Data;
using TMPro;
using UnityEngine;

namespace PunkGame.UI
{
    public class UI_CombatWarningView : BootstrapSystemBehaviour
    {
        [SerializeField] private UIContainer _warningCanvas;

        [SerializeField] private int _countdownTime = 5;

        [SerializeField] private TextMeshProUGUI _countDownText;

        private Tween countdownTween;

        private IEncounterAreaService _encounterAreaService;

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            _encounterAreaService = await Context.WaitForAsync<IEncounterAreaService>(cancellationToken);

            _encounterAreaService.PlayerEnteredCombatArea += OnPlayerEnterCombatArea;
            _encounterAreaService.PlayerExitedCombatArea += OnPlayerExitedCombatArea;
            ResetCountdown();
        }

        protected override void OnShutdown()
        {
            countdownTween.Stop();

            if (_encounterAreaService == null) return;

            _encounterAreaService.PlayerEnteredCombatArea -= OnPlayerEnterCombatArea;
            _encounterAreaService.PlayerExitedCombatArea -= OnPlayerExitedCombatArea;
            _encounterAreaService = null;
        }

        private void OnPlayerExitedCombatArea(GameObject arg1, EncounterAreaData arg2)
        {
            ResetCountdown();
        }

        void OnPlayerEnterCombatArea(GameObject player, EncounterAreaData encounterArea)
        {
            _countDownText.text = _countdownTime.ToString("F0");
            _warningCanvas.Show(false, true, StartCountDownTween);
        }

        private void StartCountDownTween()
        {
            countdownTween.Stop(); // safe even if the tween isn't alive

            countdownTween = Tween.Custom(
                    _countdownTime,
                    0f,
                    _countdownTime,
                    value => _countDownText.text = value.ToString("F0"),
                    Ease.Linear)
                .OnComplete(() =>
                {
                    _countDownText.text = "0";
                    _warningCanvas.Hide(false, true);
                });
        }

        private void ResetCountdown()
        {
            countdownTween.Stop();
            _warningCanvas.Hide();
        }
    }
}