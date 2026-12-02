using MiraAPI.GameOptions;
using MiraAPI.Roles;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class CorruptorCorruptButton : TownOfUsRoleButton<CorruptorRole, Console>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.CorruptorCorrupt", "Corrupt");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Corruptor;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<CorruptorOptions>.Instance.CorruptCooldown + MapCooldown, 5f, 120f);
    public override LoadableAsset<Sprite> Sprite => TouImpAssets.PoisonSprite;

    public override bool CanUse()
    {
        if (Role == null || Role.CorruptedConsoles.Count >= (int)OptionGroupSingleton<CorruptorOptions>.Instance.MaxActiveCorruptions)
        {
            return false;
        }

        return base.CanUse();
    }

    private int _targetIndex = -1;

    public override Console? GetTarget()
    {
        if (!ShipStatus.Instance)
        {
            return null;
        }

        var corrupted = CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>()
            .SelectMany(x => x.CorruptedConsoles)
            .ToHashSet();

        var position = PlayerControl.LocalPlayer.GetTruePosition();
        Console? best = null;
        _targetIndex = -1;
        var bestDistance = float.MaxValue;

        var consoles = ShipStatus.Instance.AllConsoles;
        for (var i = 0; i < consoles.Length; i++)
        {
            var console = consoles[i];
            if (console == null || !console || corrupted.Contains(i))
            {
                continue;
            }

            var distance = Vector2.Distance(position, console.transform.position);
            if (distance > console.UsableDistance || distance >= bestDistance)
            {
                continue;
            }

            if (!CorruptorRole.ConsoleHasAttachedTask(console))
            {
                continue;
            }

            best = console;
            _targetIndex = i;
            bestDistance = distance;
        }

        return best;
    }

    public override void SetOutline(bool active)
    {
        if (Target == null || !Target.Image)
        {
            return;
        }

        var material = Target.Image.material;
        material.SetFloat("_Outline", active ? 1f : 0f);
        material.SetColor("_OutlineColor", TownOfUsColors.Corruptor);
    }

    protected override void OnClick()
    {
        if (Target == null || _targetIndex < 0)
        {
            return;
        }

        CorruptorRole.RpcCorruptConsole(PlayerControl.LocalPlayer, _targetIndex);
    }
}
