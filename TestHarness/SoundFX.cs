using Audio;

namespace TestHarness;

public static class SoundFX
{
    private static readonly BerzerkEffect[] Effects =
    [
        BerzerkEffect.PlayerShot,
        BerzerkEffect.RobotShot,
        BerzerkEffect.RobotExplosion,
        BerzerkEffect.PlayerDeath,
        BerzerkEffect.ExtraLife,
    ];

    private static readonly Dictionary<int, bool> UsedEffects = [];

    static SoundFX()
    {
        for(int i = 0; i < Effects.Length; i++)
        {
            UsedEffects[i] = false;
        }
    }

    public static BerzerkEffect GetRandomEffect()
    {
        var isFull = UsedEffects.Values.All(v => v);
        
        if (isFull)
        {
            ResetUsedEffects();
        }

        int effectIndex;

        do
        {
            effectIndex = Random.Shared.Next(0, Effects.Length);
        } while (UsedEffects[effectIndex]);

        UsedEffects[effectIndex] = true;

        return Effects[effectIndex];
    }

    private static void ResetUsedEffects()
    {
        for(int i = 0; i < Effects.Length; i++)
        {
            UsedEffects[i] = false;
        }
    }
}
