using System.Diagnostics;
using System.Globalization;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Kit;
using Meitou.Localisation;
using Meitou.Simulation;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The phone layout's alert for the viewer's characters attacked out of sight: a red-rimmed banner under the top strip that names the character
/// (or counts them), with one sound. A press selects the character and takes the camera to it. The original only flashes the portrait's name and
/// the squad's tab (<see cref="PortraitBar.InDangerAway"/>). It runs on real time and changes nothing in the game.
/// </summary>
sealed class AttackAlert
{
    #region Fights

    /// <summary>
    /// The seconds the banner holds, and those it takes to fade in and out.
    /// </summary>
    const float HoldSeconds = 6f, FadeInSeconds = 0.25f, FadeOutSeconds = 1f;

    /// <summary>
    /// The seconds without a threat after which a character's fight is over: the next attack on it is a new one.
    /// </summary>
    const float CalmSeconds = 15f;

    /// <summary>
    /// The characters in a fight already told or seen, each with the seconds since it was last threatened.
    /// </summary>
    readonly Dictionary<CharacterId, float> _fights = [];

    /// <summary>
    /// The characters the banner tells of, in the order they were attacked.
    /// </summary>
    readonly List<CharacterId> _shown = [];

    /// <summary>
    /// The world followed; the fights under way when another one is first seen are taken as known.
    /// </summary>
    long _world = -1;

    /// <summary>
    /// The timestamp of the last frame; 0 before the first.
    /// </summary>
    long _at;

    /// <summary>
    /// The seconds since the banner appeared.
    /// </summary>
    float _age;

    /// <summary>
    /// Once a frame: the banner's time, the fights that ended and the new ones, told when they start out of sight.
    /// </summary>
    void Follow(PlayerInterface player)
    {
        long now = Stopwatch.GetTimestamp();
        float dt = _at == 0 ? 0f : MathF.Min((float)Stopwatch.GetElapsedTime(_at, now).TotalSeconds, 0.25f);
        _at = now;

        bool entered = _world != player.Session.Epoch;
        if (entered)
        {
            _world = player.Session.Epoch;
            _fights.Clear();
            _shown.Clear();
        }

        _age += dt;
        if (_age >= HoldSeconds + FadeOutSeconds) _shown.Clear();
        EndFights(dt);

        bool told = false;
        foreach (var c in player.Session.CurrentSnapshot.Characters)
        {
            if (!player.IsViewers(c) || !PortraitBar.InDanger(c)) continue;

            bool known = _fights.ContainsKey(c.Id);
            _fights[c.Id] = 0f;
            if (known || entered || InSight(player, c)) continue;

            Tell(c.Id);
            told = true;
        }

        if (told) player.InterfaceSounds.Sound("Notifications", "Notifications", "Under_Attack");
    }

    /// <summary>
    /// Ages the fights by <paramref name="dt"/> and drops those calm for <see cref="CalmSeconds"/>.
    /// </summary>
    void EndFights(float dt)
    {
        if (_fights.Count == 0) return;

        foreach (var id in _fights.Keys.ToArray())
        {
            float calm = _fights[id] + dt;
            if (calm >= CalmSeconds) _fights.Remove(id);
            else _fights[id] = calm;
        }
    }

    /// <summary>
    /// Shows the banner for <paramref name="id"/>, with those it already tells of; its time starts again, without another fade in while it shows.
    /// </summary>
    void Tell(CharacterId id)
    {
        _age = _shown.Count == 0 ? 0f : MathF.Min(_age, FadeInSeconds);
        if (!_shown.Contains(id)) _shown.Add(id);
    }

    /// <summary>
    /// Whether the player can see <paramref name="c"/> fight: inside the picture and not too far off.
    /// </summary>
    static bool InSight(PlayerInterface player, CharacterSnapshot c)
    {
        var camera = player.Session.Camera.Current;
        if (PortraitBar.InDangerAway(c, camera.Eye, camera.Target)) return false;

        return player.Project(c.Position) is { } p && p.X >= 0f && p.X <= player.Width && p.Y >= 0f && p.Y <= player.Height;
    }

    #endregion

    #region Banner

    /// <summary>
    /// The banner's height and the size of its text, at the phone layout's scale.
    /// </summary>
    const float Height = 30f, FontSize = 13f;

    /// <summary>
    /// The space left and right of the text, and the banner's gap to what is under it.
    /// </summary>
    const float PadX = 20f, Gap = 8f;

    /// <summary>
    /// Follows the fights and draws the banner while it shows, from <paramref name="cursorY"/> down and clear of the top strip; returns where the
    /// next banner begins.
    /// </summary>
    public float Draw(KitCanvas canvas, PlayerInterface player, float centerX, float cursorY, float viewportW, float baseScale)
    {
        if (player.TitleOpen) return cursorY;

        Follow(player);
        if (_shown.Count == 0) return cursorY;

        float prevScale = canvas.Scale;
        float s = baseScale * MobileHud.Enlarge;
        canvas.Scale = s;

        string text = Text(player);
        float fontPx = FontSize * s;
        float width = MathF.Min(canvas.Renderer.MeasureText(text, fontPx, 1f * s, uppercase: true) + PadX * 2f * s, viewportW * 0.6f);
        float top = MathF.Max(cursorY, MobileHud.UnderStrip(player, s));
        var r = new UiRect(centerX - width * 0.5f, top, width, Height * s);

        canvas.Renderer.PushOpacity(Alpha());
        bool pressed = DrawPlate(canvas, r, text, fontPx, s);
        canvas.Renderer.PopOpacity();
        canvas.Scale = prevScale;

        if (pressed)
        {
            player.FocusMember(_shown[0], false);
            _shown.Clear();
        }

        return r.Y + r.Height + Gap * s;
    }

    /// <summary>
    /// The plate with its pulsing red rim and the text; true when it is pressed.
    /// </summary>
    static bool DrawPlate(KitCanvas canvas, UiRect r, string text, float fontPx, float s)
    {
        canvas.Input.RegisterHitArea(r);
        var (hovered, _, clicked, _, _) = canvas.Input.Interact(KitMotion.Id(0x3F6u), r);
        float pulse = canvas.Motion.Pulse(2.2f);

        canvas.Plate(r);
        var rim = UiTokens.Rgba(239, 90, 66, hovered ? 1f : 0.55f + 0.45f * pulse);
        canvas.Renderer.Rect(r, UiTokens.Rgba(120, 24, 16, 0.18f + 0.14f * pulse), canvas.Tokens.RadiusCard * s, rim, 2f * s);

        string fitted = canvas.Renderer.FitText(text, r.Width - PadX * s, fontPx, 1f * s, uppercase: true);
        canvas.DrawCenteredText(fitted, r, fontPx, UiTokens.Hex(0xffd9cc), 1f * s, uppercase: true);
        return clicked;
    }

    /// <summary>
    /// The character under attack by name, or how many there are.
    /// </summary>
    string Text(PlayerInterface player)
    {
        if (_shown.Count > 1) return Loc.Tr("Characters under attack: {1}", _shown.Count.ToString(CultureInfo.InvariantCulture));

        var c = player.Session.CurrentSnapshot.Characters.FirstOrDefault(o => o.Id == _shown[0]);
        return Loc.Tr("Under attack: {1}", c is null ? "" : player.ShownName(c, ShownPlace.Squad));
    }

    /// <summary>
    /// The banner's opacity at its age.
    /// </summary>
    float Alpha() => _age < HoldSeconds
        ? Math.Clamp(_age / FadeInSeconds, 0f, 1f)
        : Math.Clamp(1f - (_age - HoldSeconds) / FadeOutSeconds, 0f, 1f);

    #endregion
}
