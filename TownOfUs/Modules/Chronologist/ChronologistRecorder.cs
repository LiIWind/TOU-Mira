using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;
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
        p.inVent || p.HasModifier<PelicanSwallowedModifier>() || p.HasModifier<SwoopModifier>();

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
        var grey = p.GetAppearanceType() == TownOfUsAppearances.Camouflage;
        var color = grey ? 0 : outfit.ColorId;
        var hat = grey ? "hat_NoHat" : outfit.HatId;
        var skin = grey ? "skin_None" : outfit.SkinId;
        var visor = grey ? "visor_EmptyVisor" : outfit.VisorId;
        if (hat == null || skin == null || visor == null) return hidden;
        var scale = p.transform.localScale;
        var alpha = sprite.color.a;
        if (!looks.TryGetValue(id, out var look) || look.ColorId != color || look.HatId != hat ||
            look.SkinId != skin || look.VisorId != visor || look.Camouflaged != grey ||
            look.ScaleX != scale.x || look.ScaleY != scale.y || look.Alpha != alpha)
        {
            looks[id] = look = new(color, hat, skin, visor, grey, scale.x, scale.y, alpha);
        }
        var pos = p.transform.position;
        return new(id, pos.x, pos.y, true, sprite.flipX, look);
    }

    public void Death(PlayerControl victim, bool kill, float now)
    {
        var id = victim.PlayerId;
        dead.Add(id);
        pending.Remove(id);
        if (kill && !kills.ContainsKey(id) && !Concealed(victim) && Timeline.Recent(id, now) is { } last)
        {
            var pos = victim.transform ? victim.transform.position : new Vector3(last.X, last.Y);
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
