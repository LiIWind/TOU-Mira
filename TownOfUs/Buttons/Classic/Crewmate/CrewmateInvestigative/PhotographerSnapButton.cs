using MiraAPI.GameOptions;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Utilities.Appearances;
using UnityEngine;
using Object = UnityEngine.Object;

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

            subjects.Add(new PhotoSubject(player.PlayerId, player.cosmetics.ColorId,
                player.cosmetics.nameText.text, pos, false));
        }

        if (options.IncludeDeadBodies)
        {
            // Task 7 follow-up: skip Decoy fake bodies via DeadBodyUtils.IsFake once it exists.
            foreach (var body in Object.FindObjectsOfType<DeadBody>())
            {
                Vector2 pos = body.TruePosition;
                if (!IsInView(localPos, pos, viewDistance))
                {
                    continue;
                }

                var info = GameData.Instance.GetPlayerById(body.ParentId);
                if (info == null)
                {
                    continue;
                }

                var owner = info.Object;
                var colorId = owner != null && owner.cosmetics != null ? owner.cosmetics.ColorId : info.DefaultOutfit.ColorId;
                var name = owner != null && owner.cosmetics != null && owner.cosmetics.nameText != null
                    ? owner.cosmetics.nameText.text
                    : info.PlayerName;
                subjects.Add(new PhotoSubject(body.ParentId, colorId, name, pos, true));
            }
        }

        return new PhotographerPhoto(GetRoom(local.transform.position), Time.time, subjects);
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
