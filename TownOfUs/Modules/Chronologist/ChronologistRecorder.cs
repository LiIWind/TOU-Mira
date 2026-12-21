using MiraAPI.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Impostor.Venerer;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Utilities.Appearances;
using UnityEngine;
using Pose = TownOfUs.Modules.LilWindRoles.Pose;

namespace TownOfUs.Modules.Chronologist;

internal sealed class ChronologistRecorder(float seconds)
{
    internal readonly ChronologistTimeline Timeline = new(seconds);
    private readonly Dictionary<byte, Look> looks = new();
    private readonly Dictionary<byte, int> lives = new();
    private readonly HashSet<byte> dead = new();
    private readonly HashSet<byte> seen = new();
    private readonly Dictionary<byte, DeathMark> kills = new();
    private readonly Dictionary<byte, DeathMark> pending = new();
    private float nextSample;

    public void Capture(float now, bool force = false)
    {
        if (!force && now < nextSample) return;
        nextSample = now + .1f;
        seen.Clear();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || !player.Data || player.Data.Disconnected) continue;
            var id = player.PlayerId;
            seen.Add(id);
            lives.TryAdd(id, 0);
            if (player.Data.IsDead)
            {
                // Preserve the last visible sample if Die was bypassed and the animation is still running.
                if (dead.Add(id) && !Concealed(player) && Timeline.Recent(id, now) is { } last)
                    pending[id] = new(now, id, lives[id], last.X, last.Y);
            }
            else if (dead.Remove(id))
            {
                lives[id]++;
                kills.Remove(id);
                pending.Remove(id);
            }

            var pose = Read(player);
            Timeline.Record(now, pose);
        }

        foreach (var id in lives.Keys)
            if (!seen.Contains(id)) Hide(id, now);
    }

    public void Hide(byte id, float now) => Timeline.Record(now, new(id, 0, 0, false, false, null));

    private static bool Concealed(PlayerControl p) =>
        p.inVent || p.HasModifier<PelicanSwallowedModifier>() || p.HasModifier<ConcealedModifier>(m => !m.VisibleToOthers);

    private Pose Read(PlayerControl p)
    {
        var id = p.PlayerId;
        var hidden = new Pose(id, 0, 0, false, false, null);
        if (p.HasDied() || Concealed(p) || !p.IsVisibleToOthers() || !p.cosmetics ||
            p.cosmetics.currentBodySprite == null) return hidden;
        var sprite = p.cosmetics.currentBodySprite.BodySprite;
        if (!sprite || sprite.color.a <= 0) return hidden;
        var outfit = p.CurrentOutfit;
        if (outfit == null) return hidden;
        var grey = p.GetAppearanceType() == TownOfUsAppearances.Camouflage ||
                   p.HasModifier<VenererCamouflageModifier>();
        var color = grey ? 0 : outfit.ColorId;
        var hat = grey ? "hat_NoHat" : outfit.HatId;
        var skin = grey ? "skin_None" : outfit.SkinId;
        var visor = grey ? "visor_EmptyVisor" : outfit.VisorId;
        if (hat == null || skin == null || visor == null) return hidden;
        // The intro prefab and a live player have different transform hierarchies.
        var scale = sprite.transform.lossyScale;
        if (Mathf.Abs(scale.x) < .0001f || Mathf.Abs(scale.y) < .0001f) return hidden;
        var alpha = sprite.color.a;
        if (!looks.TryGetValue(id, out var look) || look.ColorId != color || look.HatId != hat ||
            look.SkinId != skin || look.VisorId != visor || look.Camouflaged != grey ||
            look.ScaleX != scale.x || look.ScaleY != scale.y || look.Alpha != alpha)
        {
            looks[id] = look = new(color, hat, skin, visor, grey, scale.x, scale.y, alpha);
        }
        var pos = p.transform.position;
        var offset = sprite.transform.position - pos;
        var motion = ReplayMotion.Idle;
        if (p.MyPhysics && p.MyPhysics.Animations)
        {
            var animations = p.MyPhysics.Animations;
            if (p.onLadder && animations.Animator && animations.group != null)
                motion = animations.Animator.GetCurrentAnimation() == animations.group.ClimbDownAnim
                    ? ReplayMotion.ClimbDown : ReplayMotion.ClimbUp;
            else if (animations.IsPlayingRunAnimation()) motion = ReplayMotion.Run;
        }
        return new(id, pos.x, pos.y, true, sprite.flipX, look, offset.x, offset.y, motion);
    }

    private bool TryDeathPosition(PlayerControl victim, float now, out Vector3 pos)
    {
        if (victim.transform)
        {
            pos = victim.transform.position;
            if (float.IsFinite(pos.x) && float.IsFinite(pos.y)) return true;
        }
        var last = Timeline.Recent(victim.PlayerId, now);
        pos = last is { } pose ? new Vector3(pose.X, pose.Y) : default;
        return last.HasValue;
    }

    public void Death(PlayerControl victim, bool kill, float now)
    {
        var id = victim.PlayerId;
        dead.Add(id);
        pending.Remove(id);
        if (kill && !kills.ContainsKey(id) && !Concealed(victim) && TryDeathPosition(victim, now, out var pos))
        {
            lives.TryAdd(id, 0);
            var mark = new DeathMark(now, id, lives[id], pos.x, pos.y);
            kills[id] = mark;
            Timeline.MarkDeath(mark);
        }
        Hide(id, now);
    }

    public void Murder(PlayerControl victim, PlayerControl attacker, float now)
    {
        var id = victim.PlayerId;
        if (!victim.Data.IsDead) return;
        if (!kills.TryGetValue(id, out var mark))
        {
            if (!pending.Remove(id, out mark))
            {
                if (Concealed(victim) || Timeline.Recent(id, now) is not { } last) return;
                mark = new(now, id, lives[id], last.X, last.Y);
            }
            kills[id] = mark;
            dead.Add(id);
            Hide(id, now);
        }
        if (now - mark.Time <= seconds)
            Timeline.MarkDeath(mark with { ApparentAttackerId = attacker ? attacker.PlayerId : null });
    }
}
