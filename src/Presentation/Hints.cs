using System;
using System.Collections.Generic;
using System.Linq;

namespace NovosHorizontes.Presentation;

/// <summary>O que as dicas ensinam, da mais à menos urgente quando várias cabem no mesmo momento.</summary>
public enum HintKind
{
    Walk,
    Goal,
    Time,
    DayTwo,
    Work,
    Build,
    Zoom,
    Pan,
    Home,
    Turn,
    Stock,
    Clock,
    People,
    Assignments,
    Priorities,
    Tools,
    Chronicle,
    Menu,
    Knowledge,
}

/// <summary>
/// As dicas dos controles e de onde fica cada informação. O que o jogador já fez sozinho conta como aprendido e não vira
/// dica. Vale para todas as partidas, porque quem aprende é o jogador, e não a comunidade.
/// </summary>
public sealed class Hints
{
    /// <summary>Quem abre uma partida mais adiantada já sabe jogar, a não ser que peça as dicas.</summary>
    private const int LastDay = 7;
    private const string Section = "dicas";
    private const string AskedKey = "pedidas";

    private readonly Preferences _preferences;
    private readonly HashSet<HintKind> _learned;
    private bool _wereAsked;

    public Hints(Preferences preferences)
    {
        _preferences = preferences;
        _learned = [.. Enum.GetValues<HintKind>().Where(k => preferences.Read(Section, k.ToString(), false).AsBool())];
        _wereAsked = preferences.Read(Section, AskedKey, false).AsBool();
    }

    public bool IsLearned(HintKind kind) => _learned.Contains(kind);

    /// <summary>A próxima dica, entre as que fazem sentido agora; nula quando não falta nenhuma.</summary>
    public HintKind? Next(int day, Func<HintKind, bool> isUseful) =>
        day > LastDay && !_wereAsked ? null
        : Enum.GetValues<HintKind>().Where(k => !IsLearned(k) && isUseful(k)).Cast<HintKind?>().FirstOrDefault();

    public void Learn(HintKind kind)
    {
        if (_learned.Add(kind))
        {
            _preferences.Write(Section, (kind.ToString(), true));
        }
    }

    /// <summary>O jogador não quer mais dicas.</summary>
    public void Skip() => SetAll(isLearned: true);

    /// <summary>O jogador quer ver tudo de novo, em qualquer dia da partida.</summary>
    public void Restart() => SetAll(isLearned: false);

    private void SetAll(bool isLearned)
    {
        _learned.Clear();
        _learned.UnionWith(Enum.GetValues<HintKind>().Where(_ => isLearned));
        _wereAsked = !isLearned;
        _preferences.Write(Section, [.. Enum.GetValues<HintKind>().Select(k => (k.ToString(), (Godot.Variant)isLearned)), (AskedKey, _wereAsked)]);
    }
}
