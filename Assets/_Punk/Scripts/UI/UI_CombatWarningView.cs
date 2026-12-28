using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.UI.Default;
using TMPro;
using UnityEngine;

namespace PunkGame.UI
{
    public class UI_CombatWarningView : BootstrapSystemBehaviour
    {
        [SerializeField] private UIContainer _warningCanvas;
        [SerializeField] private TextMeshProUGUI _countDownText;

        private IEncounterAreaService _encounterAreaService;

        protected override async UniTask OnInitializeAsync(
            CancellationToken cancellationToken)
        {
            _encounterAreaService = await Context.WaitForAsync<IEncounterAreaService>(cancellationToken);

            _encounterAreaService.PlayerEnteredCombatArea += OnPlayerEnteredCombatArea;
            _encounterAreaService.PlayerExitedCombatArea += OnPlayerExitedCombatArea;
            _encounterAreaService.CountdownTicked += OnCountdownTicked;
            _encounterAreaService.CountdownCompleted += OnCountdownCompleted;

            _warningCanvas.Hide();
        }

        protected override void OnShutdown()
        {
            if (_encounterAreaService == null)
                return;

            _encounterAreaService.PlayerEnteredCombatArea -= OnPlayerEnteredCombatArea;
            _encounterAreaService.PlayerExitedCombatArea -= OnPlayerExitedCombatArea;
            _encounterAreaService.CountdownTicked -= OnCountdownTicked;
            _encounterAreaService.CountdownCompleted -= OnCountdownCompleted;

            _encounterAreaService = null;
        }

        private void OnPlayerEnteredCombatArea(GameObject player, Data.EncounterAreaData data)
        {
            _warningCanvas.Show();
        }

        private void OnPlayerExitedCombatArea(GameObject player, Data.EncounterAreaData data)
        {
            _warningCanvas.Hide();
        }

        private void OnCountdownTicked(float remaining)
        {
            _countDownText.text = Mathf.CeilToInt(remaining).ToString();
        }

        private void OnCountdownCompleted(Data.EncounterAreaData data)
        {
            _countDownText.text = "0";
            _warningCanvas.Hide();
        }
    }
}