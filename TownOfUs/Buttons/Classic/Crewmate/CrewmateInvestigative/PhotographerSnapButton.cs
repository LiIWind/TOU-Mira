using MiraAPI.GameOptions;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Utilities.Appearances;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

public sealed class PhotographerSnapButton : TownOfUsRoleButton<PhotographerRole>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerSnap", "Snap");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Photographer;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<PhotographerOptions>.Instance.SnapCooldown + MapCooldown, 5f, 120f);
    public override int MaxUses => (int)OptionGroupSingleton<PhotographerOptions>.Instance.PhotosPerRound;
    public override LoadableAsset<Sprite> Sprite => TouAssets.CameraSprite;

    protected override void OnClick()
    {
        var role = PlayerControl.LocalPlayer.GetRole<PhotographerRole>();
        if (role == null || !ShipStatus.Instance)
        {
            return;
        }

        role.AddPhoto(TakePhoto());
        TouAudio.PlaySound(TouAudio.TrapperPlaceSound);
    }

    private static PhotographerPhoto TakePhoto()
    {
        var local = PlayerControl.LocalPlayer;
        var options = OptionGroupSingleton<PhotographerOptions>.Instance;
        Vector2 localPos = local.GetTruePosition();
        var viewDistance = local.lightSource != null ? local.lightSource.viewDistance : ShipStatus.Instance.MaxLightRadius;
        var subjects = new List<PhotoSubject>();

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.AmOwner || player.Data == null || player.Data.IsDead || player.Data.Disconnected ||
                !player.IsVisibleToOthers() || player.cosmetics.currentBodySprite.BodySprite.color.a <= 0.5f)
            {
                continue;
            }

            Vector2 pos = player.GetTruePosition();
            if (!IsInView(localPos, pos, viewDistance))
            {
                continue;
            }

            // Comms camouflage and mushroom mixup are applied straight to the outfit (no appearance modifier), so
            // GetAppearance() cannot see them: check the current outfit type too. Under camouflage the cosmetics
            // colour id is still the real colour (only the material is grey), so record grey/unknown instead.
            var appearance = player.GetAppearance();
            var camouflaged = appearance.AppearanceType == TownOfUsAppearances.Camouflage ||
                              player.GetAppearanceType() == TownOfUsAppearances.Camouflage;
            var nameHidden = camouflaged || player.CurrentOutfitType == PlayerOutfitType.MushroomMixup ||
                             !player.cosmetics.nameText.gameObject.activeInHierarchy ||
                             string.IsNullOrWhiteSpace(appearance.PlayerName);
            var name = nameHidden
                ? MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerUnknownName")
                : appearance.PlayerName;
            // cosmetics.ColorId is the colour actually applied to the body (morph, mimic, herbalist/hypnotist, mixup).
            subjects.Add(new PhotoSubject(player.PlayerId, camouflaged ? -1 : player.cosmetics.ColorId, name, pos, false,
                camouflaged ? Color.grey : null));
        }

        if (options.IncludeDeadBodies)
        {
            // Includes the Decoy's fake bodies on purpose: a photo shows them exactly like real ones.
            foreach (var body in UnityEngine.Object.FindObjectsOfType<DeadBody>())
            {
                Vector2 pos = body.TruePosition;
                if (!IsInView(localPos, pos, viewDistance))
                {
                    continue;
                }

                // The body's look is set on its own renderer (Rotting etc. recolour it), so read it from there and
                // never from the owner's live cosmetics. The look impostors see on a fake body (transparency, outline) is not
                // part of the body colour, so it never shows on a photo.
                var tint = body.bodyRenderers != null && body.bodyRenderers.Length > 0 && body.bodyRenderers[0] != null
                    ? body.bodyRenderers[0].material.GetColor(PlayerMaterial.BodyColor)
                    : Color.grey;
                var colorId = FindColorId(tint);
                var name = colorId >= 0
                    ? TranslationController.Instance.GetString(Palette.ColorNames[colorId])
                    : MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerUnknownName");
                subjects.Add(new PhotoSubject(body.ParentId, colorId, name, pos, true, colorId >= 0 ? null : tint));
            }
        }

        return new PhotographerPhoto(GetRoom(local.transform.position), Time.time, subjects);
    }

    private static int FindColorId(Color tint)
    {
        var colors = Palette.PlayerColors;
        for (var i = 0; i < colors.Length; i++)
        {
            if (Mathf.Abs(colors[i].r - tint.r) + Mathf.Abs(colors[i].g - tint.g) + Mathf.Abs(colors[i].b - tint.b) < 0.03f)
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsInView(Vector2 from, Vector2 to, float viewDistance)
    {
        return Vector2.Distance(from, to) <= viewDistance &&
               !PhysicsHelpers.AnythingBetween(from, to, Constants.ShipAndObjectsMask, false);
    }

    private static SystemTypes? GetRoom(Vector3 position)
    {
        var rooms = ShipStatus.Instance.FastRooms;
        if (rooms == null)
        {
            return null;
        }

        foreach (var room in rooms.Values)
        {
            if (room != null && room.roomArea != null && room.roomArea.OverlapPoint(position))
            {
                return room.RoomId;
            }
        }

        return null;
    }
}
