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
    private static readonly BerzerkWord[][] _phrases;
    private static int _lastPitch = -1;
    private static int _lastPhraseIndex = -1;
    private static readonly Dictionary<int, bool> _usedPhrases = [];

    static Phrases()
    {
        // Ensure that the phrases are loaded at startup, so that any errors are caught early.
        _phrases = Load();
        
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

    private static BerzerkWord[][] Load()
    {
        BerzerkWord[] killTheHumanoid =
        [
            BerzerkWord.Kill,
            BerzerkWord.The,
            BerzerkWord.Humanoid,
        ];

        BerzerkWord[] intruderAlert =
        [
            BerzerkWord.Intruder,
            BerzerkWord.Alert,
            BerzerkWord.Intruder,
            BerzerkWord.Alert,
        ];

        BerzerkWord[] fightLikeRobot =
        [
            BerzerkWord.Chicken,
            BerzerkWord.Fight,
            BerzerkWord.Like,
            BerzerkWord.A,
            BerzerkWord.Robot,
        ];

        BerzerkWord[] destroyIntruder =
        [
            BerzerkWord.Destroy,
            BerzerkWord.The,
            BerzerkWord.Intruder,
        ];

        BerzerkWord[] mustNotEscape =
        [
            BerzerkWord.The,
            BerzerkWord.Humanoid,
            BerzerkWord.Must,
            BerzerkWord.Not,
            BerzerkWord.Escape,
        ];

        BerzerkWord[] thereIsNoEscape =
        [
            BerzerkWord.There,
            BerzerkWord.Is,
            BerzerkWord.No,
            BerzerkWord.Escape,
        ];

        BerzerkWord[] shootIntruder =
        [
            BerzerkWord.Shoot,
            BerzerkWord.The,
            BerzerkWord.Intruder,
        ];

        BerzerkWord[] gotIntruder =
        [
            BerzerkWord.Got,
            BerzerkWord.The,
            BerzerkWord.Humanoid,
            BerzerkWord.Got,
            BerzerkWord.The,
            BerzerkWord.Intruder,
        ];

        BerzerkWord[] coinDetected =
        [
            BerzerkWord.Coins,
            BerzerkWord.Detected,
            BerzerkWord.In,
            BerzerkWord.Pocket,
        ];

        return
        [
            killTheHumanoid,
            intruderAlert,
            fightLikeRobot,
            destroyIntruder,
            mustNotEscape,
            thereIsNoEscape,
            shootIntruder,
            gotIntruder,
            coinDetected,
        ];

    }
}
