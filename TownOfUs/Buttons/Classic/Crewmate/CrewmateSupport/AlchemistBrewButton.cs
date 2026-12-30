using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>
/// Brews the selected potion and uses it at once. Only Death needs a target (the nearest living player),
/// so this is a plain role button that finds that player itself.
/// </summary>
public sealed class AlchemistBrewButton : TownOfUsRoleButton<AlchemistRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistBrew", "Brew");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Alchemist;

    public override float Cooldown =>
        Math.Clamp(OptionGroupSingleton<AlchemistOptions>.Instance.BrewCooldown + MapCooldown, 0.001f, 120f);

    public override LoadableAsset<Sprite> Sprite => LilWindAssets.AlchemistBrewButton;

    private static AlchemistIngredients CostOf(AlchemistPotion potion) =>
        OptionGroupSingleton<AlchemistOptions>.Instance.CostOf(potion);

    private PlayerControl? _deathTarget;
    private string _shownName = string.Empty;

    public void RefreshName()
    {
        if (Role == null)
        {
            return;
        }

        var potion = Role.Selected;
        var cost = CostOf(potion);
        var parts = new List<string>();
        if (cost.Catalyst > 0)
        {
            parts.Add($"{cost.Catalyst}K");
        }

        if (cost.Decay > 0)
        {
            parts.Add($"{cost.Decay}F");
        }

        if (cost.Essence > 0)
        {
            parts.Add($"{cost.Essence}E");
        }

        if (parts.Count == 0)
        {
            parts.Add("0");
        }

        var name = $"{AlchemistRole.PotionName(potion)} ({string.Join(" ", parts)})";
        if (name != _shownName)
        {
            _shownName = name;
            OverrideName(name);
            OverrideSprite(potion == AlchemistPotion.Shield ? LilWindAssets.AlchemistShieldButton : Sprite);
        }
    }

    private static PlayerControl? FindDeathTarget(float distance)
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, distance);
    }

    private void SetDeathOutline(PlayerControl? target)
    {
        if (_deathTarget == target)
        {
            return;
        }

        if (_deathTarget)
        {
            _deathTarget!.cosmetics.SetOutline(false, new Il2CppSystem.Nullable<Color>(TownOfUsColors.Alchemist));
        }

        _deathTarget = target;
        if (_deathTarget)
        {
            _deathTarget!.cosmetics.SetOutline(true, new Il2CppSystem.Nullable<Color>(TownOfUsColors.Alchemist));
        }
    }

    public override bool CanUse()
    {
        if (!base.CanUse() || Role == null || PlayerControl.LocalPlayer.inVent)
        {
            SetDeathOutline(null);
            return false;
        }

        RefreshName();
        var death = Role.Selected == AlchemistPotion.Death;
        SetDeathOutline(death ? FindDeathTarget(PlayerControl.LocalPlayer.Data.Role.GetAbilityDistance()) : null);

        if (!AlchemistRecipes.CanAfford(Role.Ingredients, CostOf(Role.Selected))) return false;

        var local = PlayerControl.LocalPlayer;
        return Role.Selected switch
        {
            AlchemistPotion.Shield => !local.GetModifierComponent().HasModifier<AlchemistShieldModifier>(checkInactive: true),
            // A timer that has just expired is still queued for removal until the next FixedUpdate.
            AlchemistPotion.Sight => local.TryGetModifier<AlchemistSightModifier>(out var sight)
                ? sight.TimerActive
                : !local.GetModifierComponent().HasModifier<AlchemistSightModifier>(checkInactive: true),
            AlchemistPotion.Warp => AlchemistRole.CanWarp(local),
            AlchemistPotion.Death => _deathTarget != null,
            _ => false
        };
    }

    public override void ClickHandler()
    {
        if (!CanClick() || Role == null)
        {
            return;
        }

        // Warp with nobody to swap with does not cost anything.
        if (Role.Selected == AlchemistPotion.Warp && WarpCandidates().Count == 0)
        {
            Helpers.CreateAndShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistNoWarpTarget"),
                Color.white, new Vector3(0f, 1f, -20f), spr: LilWindAssets.AlchemistIcon.LoadAsset());
            return;
        }

        base.ClickHandler();
    }

    private static List<PlayerControl> WarpCandidates()
    {
        var local = PlayerControl.LocalPlayer;
        return PlayerControl.AllPlayerControls.ToArray()
            .Where(x => x != local && AlchemistRole.CanWarp(x)).ToList();
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        var potion = Role.Selected;
        if (!AlchemistRecipes.CanAfford(Role.Ingredients, CostOf(potion)))
        {
            return;
        }

        switch (potion)
        {
            case AlchemistPotion.Shield:
                Role.Ingredients = AlchemistRecipes.Pay(Role.Ingredients, CostOf(potion));
                TouAudio.PlaySound(LilWindAssets.AlchemistBrewSound);
                AlchemistRole.RpcShield(local);
                break;
            case AlchemistPotion.Sight:
                if (local.TryGetModifier<AlchemistSightModifier>(out var sight))
                {
                    sight.ResetTimer();
                    sight.ResumeTimer();
                }
                else if (local.AddModifier<AlchemistSightModifier>() == null)
                {
                    return;
                }

                Role.Ingredients = AlchemistRecipes.Pay(Role.Ingredients, CostOf(potion));
                TouAudio.PlaySound(LilWindAssets.AlchemistBrewSound);
                break;
            case AlchemistPotion.Warp:
                var candidates = WarpCandidates();
                if (candidates.Count == 0)
                {
                    return;
                }

                Role.Ingredients = AlchemistRecipes.Pay(Role.Ingredients, CostOf(potion));
                TouAudio.PlaySound(LilWindAssets.AlchemistBrewSound);
                var target = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                AlchemistRole.RpcWarp(local, target, local.transform.position, target.transform.position);
                break;
            case AlchemistPotion.Death:
                var victim = _deathTarget;
                if (victim == null || !victim || victim.HasDied())
                {
                    return;
                }

                Role.Ingredients = AlchemistRecipes.Pay(Role.Ingredients, CostOf(potion));
                TouAudio.PlaySound(LilWindAssets.AlchemistBrewSound);
                local.RpcCustomMurder(victim, MeetingCheck.OutsideMeeting);
                SetDeathOutline(null);
                break;
        }
    }
}
