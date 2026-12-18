using Audio;

namespace TestHarness;

public class Phrase(BerzerkWord[] phrase, int divisorSelect)
{
    private readonly (BerzerkWord Word, int DivisorSelect)[] _phrase = [.. phrase.Select(x => (x, divisorSelect))];
    
    private int _wordIndex = 0;

    public bool HasNextWord()
    {
        return _wordIndex < _phrase.Length;
    }

    public (BerzerkWord Word, int DivisorSelect) NextWord()
    {
        return _phrase[_wordIndex++];
    }

    override public string ToString()
    {
        var text = string.Join(" ", _phrase.Select(w => w.Word.ToString().ToUpper()));
        return $"PITCH: {divisorSelect}: {text}";
    }
}

public static class Phrases
{
    public static BerzerkWord[] KillTheHumanoid =
    [
        BerzerkWord.Kill,
        BerzerkWord.The,
        BerzerkWord.Humanoid,
    ];

    public static BerzerkWord[] IntruderAlert =
    [
        BerzerkWord.Intruder,
        BerzerkWord.Alert,
        BerzerkWord.Intruder,
        BerzerkWord.Alert,
    ];

    public static BerzerkWord[] FightLikeRobot =
    [
        BerzerkWord.Chicken,
        BerzerkWord.Fight,
        BerzerkWord.Like,
        BerzerkWord.A,
        BerzerkWord.Robot,
    ];

    public static BerzerkWord[] DestroyIntruder =
    [
        BerzerkWord.Destroy,
        BerzerkWord.The,
        BerzerkWord.Intruder,
    ];

    public static BerzerkWord[] MustNotEscape =
    [
        BerzerkWord.The,
        BerzerkWord.Humanoid,
        BerzerkWord.Must,
        BerzerkWord.Not,
        BerzerkWord.Escape,
    ];

    public static BerzerkWord[] ThereIsNoEscape =
    [
        BerzerkWord.There,
        BerzerkWord.Is,
        BerzerkWord.No,
        BerzerkWord.Escape,
    ];

    public static BerzerkWord[] ShootIntruder =
    [
        BerzerkWord.Shoot,
        BerzerkWord.The,
        BerzerkWord.Intruder,
    ];

    public static BerzerkWord[] GotTheIntruder =
    [
        BerzerkWord.Got,
        BerzerkWord.The,
        BerzerkWord.Humanoid,
    ];

    public static BerzerkWord[] CoinDetected =
    [
        BerzerkWord.Coins,
        BerzerkWord.Detected,
        BerzerkWord.In,
        BerzerkWord.Pocket,
    ];

    private static readonly BerzerkWord[][] _phrases;
    private static int _lastPitch = -1;
    private static int _lastPhraseIndex = -1;
    private static readonly Dictionary<int, bool> _usedPhrases = [];

    static Phrases()
    {
        // Ensure that the phrases are loaded at startup, so that any errors are caught early.
        _phrases = [
            KillTheHumanoid,
            IntruderAlert,
            FightLikeRobot,
            DestroyIntruder,
            MustNotEscape,
            ThereIsNoEscape,
            ShootIntruder,
            GotTheIntruder,
            CoinDetected,
        ];

        for (int i = 0; i < _phrases.Length; i++)
        {
            _usedPhrases[i] = false;
        }
    }

    private static void ResetUsedPhrases()
    {
        for (int i = 0; i < _phrases.Length; i++)
        {
            _usedPhrases[i] = false;
        }
    }

    public static Phrase GetRandomPhrase()
    {
        if (_phrases is null)
        {
            throw new InvalidOperationException("Phrases have not been loaded.");
        }

        var isFull = _usedPhrases.Values.All(v => v);

        if (isFull)
        {
            ResetUsedPhrases();
        }

        int index = Random.Shared.Next(_phrases.Length);

        while (index == _lastPhraseIndex || _usedPhrases[index])
        {
            index = Random.Shared.Next(_phrases.Length);
        }

        var phrase = _phrases[index];

        _lastPhraseIndex = index;

        _usedPhrases[index] = true;

        int pitch = Random.Shared.Next(1, 5);

        while(pitch == _lastPitch)
        {
            pitch = Random.Shared.Next(1, 5);
        }

        _lastPitch = pitch;

        return new Phrase(_phrases[index], pitch);
    }
}
