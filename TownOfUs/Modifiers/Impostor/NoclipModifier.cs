using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers.Types;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modifiers.Impostor;

/// <summary>
/// Added on every client, otherwise the others would see the Noclip stop at the wall.
/// Cannot be transported, as that would leave someone else inside the wall.
/// </summary>
public sealed class NoclipModifier : TimedModifier, IUntransportable
{
    private Vector2 _startPosition;
    private Vector2 _startFloor;

    public override string ModifierName => "Noclip";
    public override float Duration => OptionGroupSingleton<NoclipOptions>.Instance.NoclipDuration;
    public override bool HideOnUi => true;

    public override void OnActivate()
    {
        _startPosition = Player.transform.position;
        _startFloor = Player.GetTruePosition();
    }

    public override void FixedUpdate()
    {
        // A trigger goes through walls, while a disabled collider would also make the player impossible to target.
        Player.Collider.isTrigger = true;
        base.FixedUpdate();
    }

    public override void OnDeath(DeathReason reason)
    {
        StopTimer();
    }

    public override void OnMeetingStart()
    {
        StopTimer();
    }

    public override void OnDeactivate()
    {
        Player.Collider.isTrigger = false;
        if (!Player.AmOwner)
        {
            return;
        }

        var button = CustomButtonSingleton<NoclipButton>.Instance;
        if (button.EffectActive)
        {
            button.ResetCooldownAndOrEffect();
        }

        if (ShipStatus.Instance && !Player.HasDied() && !MeetingHud.Instance && !ExileController.Instance &&
            IcenbergFrozenModifier.CanBeHeld(Player) && IsStuck())
        {
            Player.NetTransform.RpcSnapTo(_startPosition);
        }
    }

    /// <summary>
    /// Walls are only outlines, so nothing overlaps a player inside one. Instead this searches for a way out to
    /// somewhere players can stand: a vent, or the place where the ability was used.
    /// </summary>
    private bool IsStuck()
    {
        // ponytail: gives up after 600 steps of 0.5 and sends the player back, raise it if that happens on open floor.
        const float step = 0.5f;
        const int maxCells = 600;

        var floor = Object.FindObjectsOfType<Vent>().Select(x => (Vector2)x.transform.position).Append(_startFloor).ToList();
        var origin = Player.GetTruePosition();
        var seen = new HashSet<(int X, int Y)> { (0, 0) };
        var queue = new Queue<(int X, int Y)>(seen);

        while (seen.Count < maxCells && queue.TryDequeue(out var cell))
        {
            var point = ToPoint(cell);
            if (floor.Exists(x => IsClear(point, x)))
            {
                return false;
            }

            (int X, int Y)[] neighbours =
                [(cell.X + 1, cell.Y), (cell.X - 1, cell.Y), (cell.X, cell.Y + 1), (cell.X, cell.Y - 1)];
            foreach (var next in neighbours)
            {
                if (!seen.Contains(next) && IsClear(point, ToPoint(next)))
                {
                    seen.Add(next);
                    queue.Enqueue(next);
                }
            }
        }

        return true;

        Vector2 ToPoint((int X, int Y) cell) => origin + new Vector2(cell.X * step, cell.Y * step);

        static bool IsClear(Vector2 from, Vector2 to) =>
            !PhysicsHelpers.AnythingBetween(from, to, Constants.ShipAndAllObjectsMask, false);
    }
}
