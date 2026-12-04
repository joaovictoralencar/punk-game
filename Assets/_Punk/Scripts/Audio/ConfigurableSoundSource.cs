using Ami.BroAudio;

namespace PunkGame.Audio
{
    public sealed class ConfigurableSoundSource : SoundSource
    {
        public void SetSound(SoundID sound)
        {
            _sound = sound;
        }
    }
}
