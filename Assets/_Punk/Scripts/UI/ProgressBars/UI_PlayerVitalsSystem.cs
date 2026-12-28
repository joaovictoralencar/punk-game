using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.GlobalServices;
using UnityEngine;

namespace PunkGame.UI
{
    public class UI_PlayerVitalsSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private UI_HealthBar _playerHealthBar;
        private IPlayer player;

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            player = await Context.WaitForAsync<IPlayer>(cancellationToken);
            _playerHealthBar.Bind(player.Health);
        }
    }
}