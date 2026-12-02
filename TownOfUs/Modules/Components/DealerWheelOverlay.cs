using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.Extensions;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules.Components;

/// <summary>
/// The Dealer's wheel, shown to everyone in the meeting. Purely visual: the pocket is known before it starts, and the
/// host ends the bet after <see cref="TotalSeconds"/>.
/// </summary>
[RegisterInIl2Cpp]
public sealed class DealerWheelOverlay(IntPtr cppPtr) : MonoBehaviour(cppPtr)
{
    /// <summary>
    /// How long a bet takes once a colour was chosen.
    /// </summary>
    public const float TotalSeconds = IntroSeconds + SpinSeconds + ResultSeconds;

    private const float IntroSeconds = 0.4f;
    private const float SpinSeconds = 4.6f;
    private const float ResultSeconds = 2f;

    // The pockets fill the opening of the rim, with a small overlap. The same goes for the centre inside the pockets.
    private const float WheelSize = 3.1f;
    private const float CenterSize = WheelSize * 0.6f;
    private const float RimRadius = DealerAssets.RimSize * 0.445f;
    private const float PocketRadius = WheelSize * 0.343f;
    private const float NumberRadius = WheelSize * 0.43f;

    private static DealerWheelOverlay _active;

    private Transform _board;
    private Transform _wheel;
    private Transform _ball;
    private SpriteRenderer _dim;
    private SpriteRenderer _glow;
    private SpriteRenderer _flash;
    private TextMeshPro _result;

    private float _elapsed;
    private float _wheelTurn;
    private bool _stopped;
    private Color _resultColor;
    private DealerBetOutcome _outcome;

    private readonly List<(Transform Transform, Vector2 Velocity, float Spin)> _chips = [];

    [HideFromIl2Cpp]
    public static void Open(MeetingHud meeting, string playerName, DealerBet bet)
    {
        CloseActive();

        var root = new GameObject("DealerWheelOverlay") { layer = DealerUi.UiLayer };
        root.transform.SetParent(meeting.transform, false);
        root.transform.localPosition = new Vector3(0f, 0f, -65f);

        _active = root.AddComponent<DealerWheelOverlay>();
        _active.Build(meeting, playerName, bet);
        TouAudio.PlaySound(TouAudio.QuestionSound);
    }

    [HideFromIl2Cpp]
    public static void CloseActive()
    {
        if (_active)
        {
            _active.gameObject.Destroy();
        }

        _active = null!;
    }

    public void Update()
    {
        if (!_board)
        {
            return;
        }

        _elapsed += Time.deltaTime;
        AnimateIntro();
        AnimateSpin(Mathf.Clamp01((_elapsed - IntroSeconds) / SpinSeconds));

        var sinceStop = _elapsed - IntroSeconds - SpinSeconds;
        if (sinceStop < 0f)
        {
            return;
        }

        if (!_stopped)
        {
            _stopped = true;
            ShowResult();
        }

        AnimateResult(sinceStop);
    }

    [HideFromIl2Cpp]
    private void Build(MeetingHud meeting, string playerName, DealerBet bet)
    {
        var pocketColor = DealerWheel.GetColor(bet.Pocket);
        _outcome = bet.Outcome;
        _resultColor = DealerUi.GetTextColor(pocketColor);

        // Three full turns, then as far as it takes for the pocket to stop at 12 o'clock.
        _wheelTurn = 360f * 3f + bet.Pocket * 360f / DealerWheel.PocketCount;

        // Covers the whole screen and takes every click, so nobody votes while the wheel spins.
        var dim = DealerUi.CreateButton(meeting, transform, "Dim", new Vector3(0f, 0f, 1f), Vector2.one, DealerUi.GetWhite(), Color.clear);
        dim.transform.localScale = new Vector3(30f, 20f, 1f);
        _dim = dim.GetComponent<SpriteRenderer>();

        var board = new GameObject("Board") { layer = DealerUi.UiLayer };
        board.transform.SetParent(transform, false);
        _board = board.transform;

        DealerUi.CreateRenderer(_board, "Tablet", Vector3.zero, DealerAssets.Board.LoadAsset(), Color.white);

        var center = Vector3.zero;
        _glow = DealerUi.CreateRenderer(_board, "Glow", center + Vector3.back * 0.5f, DealerUi.GetGlow(), Color.clear);

        var wheel = DealerUi.CreateRenderer(_board, "Wheel", center + Vector3.back, DealerUi.GetWheel(), Color.white);
        _wheel = wheel.transform;
        _wheel.localScale = new Vector3(WheelSize, WheelSize, 1f);

        var middle = DealerUi.CreateRenderer(_wheel, "Center", Vector3.back * 0.2f, DealerAssets.Center.LoadAsset(), Color.white);
        middle.transform.localScale = new Vector3(CenterSize / WheelSize, CenterSize / WheelSize, 1f);

        // The rim stands still: the ball runs along it.
        DealerUi.CreateRenderer(_board, "Rim", center + Vector3.back * 1.3f, DealerAssets.Rim.LoadAsset(), Color.white);

        // Parented to the board first, so that the numbers are not scaled with the wheel's sprite.
        for (var i = 0; i < DealerWheel.PocketCount; i++)
        {
            var angle = i * 360f / DealerWheel.PocketCount;
            var number = DealerUi.CreateText(_board, $"Number{i}", center + GetPoint(angle, NumberRadius) + Vector3.back * 1.1f,
                new Vector2(0.23f, 0.17f), 1.2f, DealerWheel.GetNumber(i).ToString(TownOfUsPlugin.Culture));
            number.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            number.transform.SetParent(_wheel, true);
        }

        var ball = DealerUi.CreateRenderer(_board, "Ball", center, DealerAssets.Ball.LoadAsset(), Color.white);
        _ball = ball.transform;

        var betText = MiraLocaleManager.Get("TownOfUsMira.Role.DealerWheelBet")
            .Replace("<player>", playerName)
            .Replace("<choice>", $"{DealerUi.GetTextColor(bet.Choice).ToTextColor()}{MiraLocaleManager.Get($"TownOfUsMira.Role.DealerColor{bet.Choice}")}</color>");
        DealerUi.CreateText(_board, "Bet", new Vector3(0f, 2.15f, -2f), new Vector2(4.2f, 0.36f), 2.4f, $"<b>{betText}</b>");

        _result = DealerUi.CreateText(_board, "Result", new Vector3(0f, -2.15f, -2f), new Vector2(4.2f, 0.4f), 2.8f,
            $"<b>{_resultColor.ToTextColor()}{DealerWheel.GetNumber(bet.Pocket)}</color>  {MiraLocaleManager.Get($"TownOfUsMira.Role.DealerWheel{bet.Outcome}")}</b>");
        _result.gameObject.SetActive(false);

        _flash = DealerUi.CreateRenderer(transform, "Flash", new Vector3(0f, 0f, -4f), DealerUi.GetWhite(), Color.clear);
        _flash.transform.localScale = new Vector3(30f, 20f, 1f);

        // Only now: the numbers above cannot change their parent correctly inside a board without a size.
        _board.localScale = Vector3.zero;
    }

    [HideFromIl2Cpp]
    private void AnimateIntro()
    {
        var t = Mathf.Clamp01(_elapsed / IntroSeconds);
        var scale = DealerUi.EaseOutBack(t);
        _board.localScale = new Vector3(scale, scale, 1f);
        _dim.color = new Color(0f, 0f, 0f, 0.55f * t);
    }

    [HideFromIl2Cpp]
    private void AnimateSpin(float t)
    {
        var eased = 1f - Mathf.Pow(1f - t, 3f);
        _wheel.localRotation = Quaternion.Euler(0f, 0f, _wheelTurn * eased);

        // The ball runs the other way along the rim, then drops into the pocket that stops at 12 o'clock.
        var ballAngle = 360f * 6f * (eased - 1f);
        var drop = Mathf.Clamp01((t - 0.62f) / 0.38f);
        var bounce = Mathf.Abs(Mathf.Cos(drop * Mathf.PI * 3.5f)) * (1f - drop) * (1f - drop);
        var radius = Mathf.Lerp(PocketRadius, RimRadius, drop <= 0f ? 1f : bounce);
        _ball.localPosition = GetPoint(ballAngle, radius) + new Vector3(0f, 0f, -1.5f);

        // Slightly bigger while it is in the air.
        var size = 0.21f + 0.06f * (drop > 0f ? Mathf.Sin(drop * Mathf.PI) : 0f);
        _ball.localScale = new Vector3(size, size, 1f);
    }

    [HideFromIl2Cpp]
    private void ShowResult()
    {
        _result.gameObject.SetActive(true);

        if (_outcome is DealerBetOutcome.TargetDies)
        {
            return;
        }

        if (_outcome is DealerBetOutcome.Jackpot)
        {
            TouAudio.PlaySound(TouAudio.ToppatIntroSound);
        }

        // A rain of chips.
        var count = _outcome is DealerBetOutcome.Jackpot ? 70 : 25;
        for (var i = 0; i < count; i++)
        {
            var piece = DealerUi.CreateRenderer(transform, "Chip", new Vector3(0f, 0f, -3f), DealerAssets.Chip.LoadAsset(), Color.white);
            var size = Random.Range(0.22f, 0.42f);
            piece.transform.localScale = new Vector3(size, size, 1f);

            var direction = Random.Range(20f, 160f) * Mathf.Deg2Rad;
            var velocity = new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * Random.Range(3f, 7.5f);
            _chips.Add((piece.transform, velocity, Random.Range(-540f, 540f)));
        }
    }

    [HideFromIl2Cpp]
    private void AnimateResult(float time)
    {
        var slam = Mathf.Lerp(2.2f, 1f, Mathf.Clamp01(time / 0.18f));
        var pulse = 1f + 0.04f * Mathf.Sin(time * 9f);
        _result.transform.localScale = new Vector3(slam * pulse, slam * pulse, 1f);

        var glow = 0.55f + 0.35f * Mathf.Sin(time * 9f);
        _glow.color = new Color(_resultColor.r, _resultColor.g, _resultColor.b, glow);
        _glow.transform.localScale = new Vector3(DealerAssets.RimSize + 0.2f, DealerAssets.RimSize + 0.2f, 1f);

        var flashColor = _outcome switch
        {
            DealerBetOutcome.TargetDies => Color.red,
            DealerBetOutcome.Jackpot => DealerUi.Gold,
            _ => Color.white
        };
        _flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.45f * Mathf.Clamp01(1f - time / 0.45f));

        // The house winning shakes the table.
        var shake = _outcome is DealerBetOutcome.TargetDies ? 0.12f * Mathf.Clamp01(1f - time / 0.6f) : 0f;
        _board.localPosition = new Vector3(Mathf.Sin(time * 70f) * shake, Mathf.Cos(time * 57f) * shake, 0f);

        for (var i = 0; i < _chips.Count; i++)
        {
            var (piece, velocity, spin) = _chips[i];
            velocity.y -= 9f * Time.deltaTime;
            piece.localPosition += new Vector3(velocity.x, velocity.y, 0f) * Time.deltaTime;
            piece.Rotate(0f, 0f, spin * Time.deltaTime);
            _chips[i] = (piece, velocity, spin);
        }
    }

    /// <summary>
    /// A point around the centre, with the angle clockwise from 12 o'clock.
    /// </summary>
    [HideFromIl2Cpp]
    private static Vector3 GetPoint(float angle, float radius)
    {
        var radians = angle * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(radians) * radius, Mathf.Cos(radians) * radius, 0f);
    }
}
