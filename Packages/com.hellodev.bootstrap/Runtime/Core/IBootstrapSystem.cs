using System.Threading;
using System.Threading.Tasks;

namespace HelloDev.Bootstrap
{
    /// <summary>A unit initialized in the explicit order chosen by its owner.</summary>
    public interface IBootstrapSystem
    {
        Task InitializeAsync(BootstrapContext context, CancellationToken cancellationToken);
        void Shutdown();
    }
}
